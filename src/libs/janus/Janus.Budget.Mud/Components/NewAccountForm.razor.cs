using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Экран нового счёта с рисунком: круг оживает, когда счёт создан.
/// </summary>
public partial class NewAccountForm : LocalizedComponentBase<BudgetMudTexts>
{
    private sealed record FirstAccountDrawing(bool IsCreated);

    private static readonly string[] _nameKeys = [BudgetMudTexts.NAME_CARD, BudgetMudTexts.NAME_CASH];

    private string? _name;
    private decimal? _balance;
    private string? _failure;
    private bool _isBalanceTouched;
    private bool _isChecked;
    private bool _isBusy;
    private bool _isCreated;

    private string? NameError => _isChecked && string.IsNullOrWhiteSpace(_name) ? Localizer[BudgetMudTexts.NAME_ERROR].Value : null;

    // Нетронутое поле означает ноль, а введённый с ошибкой текст — нет.
    private bool IsBalanceInvalid => _isBalanceTouched && _balance is null;

    private string? BalanceError => _isChecked && IsBalanceInvalid ? Localizer[BudgetMudTexts.BALANCE_ERROR].Value : null;

    /// <summary>
    /// Возвращает или задаёт признак первого счёта: у пользователя ещё нет других.
    /// </summary>
    [Parameter]
    public bool IsFirst { get; set; }

    /// <summary>
    /// Возвращает или задаёт сохранение счёта. Оно возвращает причину отказа либо <see langword="null"/> при успехе.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public Func<SaveAccountRequest, Task<string?>> OnSave { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт обработчик ухода с экрана: после создания счёта или при отказе от него.
    /// </summary>
    [Parameter]
    public EventCallback OnComplete { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="NewAccountForm"/>.
    /// </summary>
    public NewAccountForm()
    {
    }

    private async Task SaveAsync()
    {
        _isChecked = true;

        if (_isBusy || string.IsNullOrWhiteSpace(_name) || IsBalanceInvalid)
        {
            return;
        }

        _isBusy = true;

        try
        {
            _failure = await OnSave(new SaveAccountRequest() { Name = _name.Trim(), OpeningBalance = _balance ?? 0 });
        }
        finally
        {
            _isBusy = false;
        }

        _isCreated = _failure is null;
    }

    private void Restart()
    {
        _name = null;
        _balance = null;
        _isBalanceTouched = false;
        _isChecked = false;
        _isCreated = false;
    }
}
