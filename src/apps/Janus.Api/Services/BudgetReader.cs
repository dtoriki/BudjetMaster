using System.Runtime.CompilerServices;
using Janus.Budget.Contracts;
using Janus.Budget.Data;
using Janus.Budget.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Janus.Api.Services;

/*
 * Считает остатки и отчёты одного пользователя. Каждый запрос отбирает строки по владельцу.
 * Остаток на день — начальные остатки счетов и все операции по этот день включительно.
 * Наборы строк читаются из базы по мере выдачи, без промежуточного массива.
 */
internal sealed class BudgetReader
{
    private readonly JanusBudgetContext _context;

    public BudgetReader(JanusBudgetContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
    }

    public IAsyncEnumerable<AccountDetails> GetAccountsAsync(Guid userId, DateOnly on)
    {
        IQueryable<OperationEntity> operations = GetOperations(userId).Where(operation => operation.Date <= on);

        return GetAccounts(userId)
            .OrderBy(account => account.CreatedAtUtc)
            .ThenBy(account => account.Id)
            .Select(account => new AccountDetails(
                account.Id,
                account.Name,
                account.OpeningBalance,
                account.OpeningBalance
                    + operations
                        .Where(operation => operation.AccountId == account.Id)
                        .Sum(operation => operation.Kind == OperationKind.Income ? operation.Amount : -operation.Amount)
                    + operations
                        .Where(operation => operation.TargetAccountId == account.Id)
                        .Sum(operation => operation.Amount)))
            .AsAsyncEnumerable();
    }

    public IAsyncEnumerable<CategoryDetails> GetCategoriesAsync(Guid userId)
    {
        return _context.Categories
            .AsNoTracking()
            .Where(category => category.UserId == userId)
            .OrderBy(category => category.Name)
            .Select(category => new CategoryDetails(category.Id, category.Kind, category.Name))
            .AsAsyncEnumerable();
    }

    public IAsyncEnumerable<MccDetails> GetMccsAsync()
    {
        return _context.Mccs
            .AsNoTracking()
            .OrderBy(mcc => mcc.Code)
            .Select(mcc => new MccDetails(mcc.Code, mcc.Name, mcc.EnglishName))
            .AsAsyncEnumerable();
    }

    // Категория последней операции с этим кодом: так пользователь отметил такую точку в прошлый раз.
    public Task<CategoryDetails?> FindCategoryByMccAsync(Guid userId, OperationKind kind, string mcc, CancellationToken cancellationToken)
    {
        return GetOperations(userId)
            .Where(operation => operation.Kind == kind && operation.Mcc == mcc && operation.CategoryId != null)
            .OrderByDescending(operation => operation.Date)
            .ThenByDescending(operation => operation.CreatedAtUtc)
            .Select(operation => new CategoryDetails(operation.Category!.Id, operation.Category.Kind, operation.Category.Name))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public IAsyncEnumerable<OperationDetails> GetOperationsAsync(Guid userId, DateOnly from, DateOnly to, int limit, bool oldestFirst)
    {
        IQueryable<OperationEntity> operations = GetOperations(userId)
            .Where(operation => operation.Date >= from && operation.Date <= to);

        operations = oldestFirst
            ? operations.OrderBy(operation => operation.Date).ThenBy(operation => operation.CreatedAtUtc)
            : operations.OrderByDescending(operation => operation.Date).ThenByDescending(operation => operation.CreatedAtUtc);

        return operations
            .Take(limit)
            .Select(operation => new OperationDetails(
                operation.Id,
                operation.Kind,
                operation.Date,
                operation.Amount,
                operation.AccountId,
                operation.TargetAccountId,
                operation.Category!.Name,
                operation.Mcc,
                operation.Title))
            .AsAsyncEnumerable();
    }

    public async Task<FlowReport> GetFlowAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var totals = await GetOperations(userId)
            .Where(operation => operation.Date >= from && operation.Date <= to && operation.Kind != OperationKind.Transfer)
            .GroupBy(operation => new { operation.Kind, Category = (string?)operation.Category!.Name })
            .Select(group => new { group.Key.Kind, group.Key.Category, Amount = group.Sum(operation => operation.Amount) })
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);

        DateOnly? firstOperationOn = await GetOperations(userId)
            .MinAsync(operation => (DateOnly?)operation.Date, cancellationToken)
            .ConfigureAwait(false);

        CategoryTotal[] SelectTotals(OperationKind kind)
        {
            return totals
                .Where(total => total.Kind == kind)
                .Select(total => new CategoryTotal(total.Category, total.Amount))
                .OrderByDescending(total => total.Amount)
                .ToArray();
        }

        return new FlowReport(
            SelectTotals(OperationKind.Income),
            SelectTotals(OperationKind.Expense),
            await GetTotalBalanceAsync(userId, to, cancellationToken).ConfigureAwait(false),
            firstOperationOn);
    }

    public async IAsyncEnumerable<DailyBalance> GetDailyBalancesAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        decimal balance = await GetTotalBalanceAsync(userId, from, cancellationToken).ConfigureAwait(false);

        var changes = GetOperations(userId)
            .Where(operation => operation.Date > from && operation.Date <= to && operation.Kind != OperationKind.Transfer)
            .GroupBy(operation => operation.Date)
            .Select(group => new
            {
                Date = group.Key,
                Amount = group.Sum(operation => operation.Kind == OperationKind.Income ? operation.Amount : -operation.Amount),
            })
            .OrderBy(change => change.Date)
            .AsAsyncEnumerable();

        // Дни без операций в запрос не попадают, их остаток равен предыдущему.
        int day = from.DayNumber;
        await foreach (var change in changes.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            for (; day < change.Date.DayNumber; day++)
            {
                yield return new DailyBalance(DateOnly.FromDayNumber(day), balance);
            }

            balance += change.Amount;
        }

        for (; day <= to.DayNumber; day++)
        {
            yield return new DailyBalance(DateOnly.FromDayNumber(day), balance);
        }
    }

    private async Task<decimal> GetTotalBalanceAsync(Guid userId, DateOnly on, CancellationToken cancellationToken)
    {
        decimal opening = await GetAccounts(userId)
            .SumAsync(account => account.OpeningBalance, cancellationToken)
            .ConfigureAwait(false);

        decimal change = await GetOperations(userId)
            .Where(operation => operation.Date <= on && operation.Kind != OperationKind.Transfer)
            .SumAsync(operation => operation.Kind == OperationKind.Income ? operation.Amount : -operation.Amount, cancellationToken)
            .ConfigureAwait(false);

        return opening + change;
    }

    private IQueryable<AccountEntity> GetAccounts(Guid userId)
    {
        return _context.Accounts.AsNoTracking().Where(account => account.UserId == userId);
    }

    private IQueryable<OperationEntity> GetOperations(Guid userId)
    {
        return _context.Operations.AsNoTracking().Where(operation => operation.UserId == userId);
    }
}
