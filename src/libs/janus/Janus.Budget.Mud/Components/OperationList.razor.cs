using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Список операций. Сначала показаны шесть, остальные открываются частями.
/// </summary>
public partial class OperationList : LocalizedComponentBase<BudgetMudTexts>
{
    private const int FIRST_COUNT = 6;
    private const int PAGE_SIZE = 20;

    private int _visibleCount = FIRST_COUNT;

    /// <summary>
    /// Возвращает или задаёт операции в порядке показа.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<OperationDetails> Operations { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт счета, чьи названия выводятся рядом с операциями.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<AccountDetails> Accounts { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт справочник MCC, чьи названия выводятся рядом с операциями.
    /// </summary>
    [Parameter]
    public IReadOnlyList<MccDetails> Mccs { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт сегодняшний день пользователя.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public DateOnly Today { get; set; }

    /// <summary>
    /// Возвращает или задаёт текст, который заменяет пустой список.
    /// </summary>
    [Parameter]
    public string? EmptyText { get; set; }

    /// <summary>
    /// Возвращает или задаёт обработчик нажатия на операцию.
    /// </summary>
    [Parameter]
    public EventCallback<OperationDetails> OnSelect { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="OperationList"/>.
    /// </summary>
    public OperationList()
    {
    }

    private string GetAccounts(OperationDetails operation)
    {
        string account = GetAccount(operation.AccountId);

        return operation.TargetAccountId is null ? account : $"{account} → {GetAccount(operation.TargetAccountId.Value)}";
    }

    private string GetAccount(Guid id)
    {
        return Accounts.FirstOrDefault(account => account.Id == id)?.Name ?? string.Empty;
    }

    private static string GetAmount(OperationDetails operation)
    {
        return operation.Kind switch
        {
            OperationKind.Income => MoneyText.FormatChange(operation.Amount),
            OperationKind.Expense => MoneyText.FormatChange(-operation.Amount),
            _ => MoneyText.Format(operation.Amount),
        };
    }
}
