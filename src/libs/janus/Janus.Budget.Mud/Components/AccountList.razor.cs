using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Список счетов с остатками и кнопка нового счёта.
/// </summary>
public partial class AccountList : LocalizedComponentBase<BudgetMudTexts>
{
    /// <summary>
    /// Возвращает или задаёт счета.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<AccountDetails> Accounts { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт обработчик нажатия на счёт.
    /// </summary>
    [Parameter]
    public EventCallback<AccountDetails> OnSelect { get; set; }

    /// <summary>
    /// Возвращает или задаёт обработчик нажатия на кнопку нового счёта.
    /// </summary>
    [Parameter]
    public EventCallback OnCreate { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AccountList"/>.
    /// </summary>
    public AccountList()
    {
    }
}
