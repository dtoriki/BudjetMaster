using Janus.Api.Resources;
using Janus.Budget.Contracts;
using Janus.Budget.Data;
using Janus.Budget.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Janus.Api.Services;

/*
 * Изменяет счета, категории и операции одного пользователя. Чужая запись для него не существует.
 * Методы проверки возвращают ключ текста с причиной отказа или null.
 */
internal sealed class BudgetWriter
{
    private readonly JanusBudgetContext _context;

    public BudgetWriter(JanusBudgetContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
    }

    public static string? Validate(SaveAccountRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ApiTexts.ACCOUNT_NAME_REQUIRED;
        }

        return IsAmountValid(Math.Abs(request.OpeningBalance)) ? null : ApiTexts.AMOUNT_INVALID;
    }

    public static string? Validate(SaveCategoryRequest request)
    {
        if (request.Kind == OperationKind.Transfer)
        {
            return ApiTexts.CATEGORY_KIND_INVALID;
        }

        return string.IsNullOrWhiteSpace(request.Name) ? ApiTexts.CATEGORY_NAME_REQUIRED : null;
    }

    public async Task<string?> ValidateAsync(Guid userId, SaveOperationRequest request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0 || !IsAmountValid(request.Amount))
        {
            return ApiTexts.AMOUNT_INVALID;
        }

        if (request.Date == default)
        {
            return ApiTexts.DATE_REQUIRED;
        }

        bool isTransfer = request.Kind == OperationKind.Transfer;
        if (isTransfer != request.TargetAccountId.HasValue || request.TargetAccountId == request.AccountId)
        {
            return ApiTexts.TARGET_ACCOUNT_INVALID;
        }

        if (isTransfer && !string.IsNullOrWhiteSpace(request.Category))
        {
            return ApiTexts.CATEGORY_KIND_INVALID;
        }

        if (!string.IsNullOrWhiteSpace(request.Mcc) && (isTransfer || !MccCode.IsValid(request.Mcc)))
        {
            return ApiTexts.MCC_INVALID;
        }

        int accountCount = await _context.Accounts
            .CountAsync(
                account => account.UserId == userId && (account.Id == request.AccountId || account.Id == request.TargetAccountId),
                cancellationToken)
            .ConfigureAwait(false);

        return accountCount == (isTransfer ? 2 : 1) ? null : ApiTexts.ACCOUNT_NOT_FOUND;
    }

    public async Task<Guid> CreateAccountAsync(Guid userId, SaveAccountRequest request, CancellationToken cancellationToken)
    {
        AccountEntity account = new() { Id = Guid.CreateVersion7(), UserId = userId };
        Apply(account, request);
        _context.Accounts.Add(account);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return account.Id;
    }

    public async Task<bool> UpdateAccountAsync(Guid userId, Guid id, SaveAccountRequest request, CancellationToken cancellationToken)
    {
        AccountEntity? account = await FindAccountAsync(userId, id, cancellationToken).ConfigureAwait(false);
        if (account is null)
        {
            return false;
        }

        Apply(account, request);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return true;
    }

    public async Task<AccountDeletionStatus> DeleteAccountAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        AccountEntity? account = await FindAccountAsync(userId, id, cancellationToken).ConfigureAwait(false);
        if (account is null)
        {
            return AccountDeletionStatus.NotFound;
        }

        if (await HasOperationsAsync(id, cancellationToken).ConfigureAwait(false))
        {
            return AccountDeletionStatus.HasOperations;
        }

        _context.Accounts.Remove(account);

        try
        {
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException)
        {
            // Между проверкой и удалением могла появиться операция: её защищает внешний ключ.
            if (await HasOperationsAsync(id, cancellationToken).ConfigureAwait(false))
            {
                return AccountDeletionStatus.HasOperations;
            }

            throw;
        }

        return AccountDeletionStatus.Deleted;
    }

    // Возвращает null, если такое название уже есть.
    public async Task<Guid?> CreateCategoryAsync(Guid userId, SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        if (await FindCategoryAsync(userId, request.Kind, request.Name, cancellationToken).ConfigureAwait(false) is not null)
        {
            return null;
        }

        CategoryEntity category = AddCategory(userId, request.Kind, request.Name);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return category.Id;
    }

    public async Task<CategorySaveStatus> UpdateCategoryAsync(Guid userId, Guid id, SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        CategoryEntity? category = await FindCategoryAsync(userId, id, cancellationToken).ConfigureAwait(false);
        if (category is null || category.Kind != request.Kind)
        {
            return CategorySaveStatus.NotFound;
        }

        CategoryEntity? namesake = await FindCategoryAsync(userId, request.Kind, request.Name, cancellationToken).ConfigureAwait(false);
        if (namesake is not null && namesake.Id != id)
        {
            return CategorySaveStatus.NameTaken;
        }

        category.Name = request.Name.Trim();
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return CategorySaveStatus.Saved;
    }

    public async Task<bool> DeleteCategoryAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        CategoryEntity? category = await FindCategoryAsync(userId, id, cancellationToken).ConfigureAwait(false);
        if (category is null)
        {
            return false;
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return true;
    }

    public async Task<Guid> CreateOperationAsync(Guid userId, SaveOperationRequest request, CancellationToken cancellationToken)
    {
        OperationEntity operation = new() { Id = Guid.CreateVersion7(), UserId = userId };
        Apply(operation, request);
        operation.CategoryId = await GetCategoryIdAsync(userId, request, cancellationToken).ConfigureAwait(false);
        _context.Operations.Add(operation);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return operation.Id;
    }

    public async Task<bool> UpdateOperationAsync(Guid userId, Guid id, SaveOperationRequest request, CancellationToken cancellationToken)
    {
        OperationEntity? operation = await FindOperationAsync(userId, id, cancellationToken).ConfigureAwait(false);
        if (operation is null)
        {
            return false;
        }

        Apply(operation, request);
        operation.CategoryId = await GetCategoryIdAsync(userId, request, cancellationToken).ConfigureAwait(false);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return true;
    }

    public async Task<bool> DeleteOperationAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        OperationEntity? operation = await FindOperationAsync(userId, id, cancellationToken).ConfigureAwait(false);
        if (operation is null)
        {
            return false;
        }

        _context.Operations.Remove(operation);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return true;
    }

    private Task<AccountEntity?> FindAccountAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        return _context.Accounts.FirstOrDefaultAsync(account => account.Id == id && account.UserId == userId, cancellationToken);
    }

    private Task<CategoryEntity?> FindCategoryAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        return _context.Categories.FirstOrDefaultAsync(category => category.Id == id && category.UserId == userId, cancellationToken);
    }

    /*
     * «Кафе» и «кафе» — одна категория. Названия сравниваются здесь, а не в запросе:
     * правила регистра для кириллицы зависят от настроек базы.
     */
    private async Task<CategoryEntity?> FindCategoryAsync(Guid userId, OperationKind kind, string name, CancellationToken cancellationToken)
    {
        return await _context.Categories
            .Where(category => category.UserId == userId && category.Kind == kind)
            .AsAsyncEnumerable()
            .FirstOrDefaultAsync(category => string.Equals(category.Name, name.Trim(), StringComparison.OrdinalIgnoreCase), cancellationToken)
            .ConfigureAwait(false);
    }

    // Новая категория сохраняется вместе с операцией, для которой её вписали.
    private async Task<Guid?> GetCategoryIdAsync(Guid userId, SaveOperationRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Category))
        {
            return null;
        }

        CategoryEntity category = await FindCategoryAsync(userId, request.Kind, request.Category, cancellationToken).ConfigureAwait(false)
            ?? AddCategory(userId, request.Kind, request.Category);

        return category.Id;
    }

    private CategoryEntity AddCategory(Guid userId, OperationKind kind, string name)
    {
        CategoryEntity category = new() { Id = Guid.CreateVersion7(), UserId = userId, Kind = kind, Name = name.Trim() };
        _context.Categories.Add(category);

        return category;
    }

    private Task<OperationEntity?> FindOperationAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        return _context.Operations.FirstOrDefaultAsync(operation => operation.Id == id && operation.UserId == userId, cancellationToken);
    }

    private Task<bool> HasOperationsAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return _context.Operations.AnyAsync(
            operation => operation.AccountId == accountId || operation.TargetAccountId == accountId,
            cancellationToken);
    }

    // Лишние знаки база округлила бы молча, и остаток разошёлся бы с тем, что ввёл пользователь.
    private static bool IsAmountValid(decimal amount)
    {
        return amount <= BudgetLimits.AMOUNT_MAX && decimal.Round(amount, BudgetLimits.AMOUNT_SCALE) == amount;
    }

    private static void Apply(AccountEntity account, SaveAccountRequest request)
    {
        account.Name = request.Name.Trim();
        account.OpeningBalance = request.OpeningBalance;
    }

    private static void Apply(OperationEntity operation, SaveOperationRequest request)
    {
        operation.Kind = request.Kind;
        operation.Date = request.Date;
        operation.Amount = request.Amount;
        operation.AccountId = request.AccountId;
        operation.TargetAccountId = request.TargetAccountId;
        operation.Mcc = string.IsNullOrWhiteSpace(request.Mcc) ? null : request.Mcc;
        operation.Title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim();
    }
}
