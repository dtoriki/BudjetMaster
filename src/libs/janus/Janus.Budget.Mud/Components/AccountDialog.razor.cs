using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Окно счёта: название, начальный остаток и удаление.
/// </summary>
/// <remarks>
/// Окно закрывается, только если данные сохранены. Причину отказа оно показывает под полями.
/// </remarks>
public partial class AccountDialog : LocalizedComponentBase<BudgetMudTexts>
{
    private readonly string _formId = $"account-{Guid.NewGuid():N}";

    private string? _name;
    private decimal? _openingBalance;
    private string? _failure;
    private bool _isChecked;

    // Кнопки на время сохранения не отключаются: отключённая потеряла бы фокус, и Esc перестал бы закрывать окно.
    private bool _isBusy;
    private bool _isDeleteAsked;

    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт счёт.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public AccountDetails Account { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт сохранение счёта. Оно возвращает причину отказа либо <see langword="null"/> при успехе.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public Func<SaveAccountRequest, Task<string?>> OnSave { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт удаление счёта. Оно возвращает причину отказа либо <see langword="null"/> при успехе.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public Func<Task<string?>> OnDelete { get; set; } = default!;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AccountDialog"/>.
    /// </summary>
    public AccountDialog()
    {
    }

    /// <inheritdoc/>
    protected override void OnInitialized()
    {
        _name = Account.Name;
        _openingBalance = Account.OpeningBalance;
    }

    private async Task SaveAsync()
    {
        _isChecked = true;

        if (_isBusy || string.IsNullOrWhiteSpace(_name) || _openingBalance is null)
        {
            return;
        }

        SaveAccountRequest request = new() { Name = _name.Trim(), OpeningBalance = _openingBalance.Value };

        await CompleteAsync(() => OnSave(request));
    }

    private async Task DeleteAsync()
    {
        if (_isBusy)
        {
            return;
        }

        // Первое нажатие только спрашивает: удалённый счёт не вернуть.
        if (!_isDeleteAsked)
        {
            _isDeleteAsked = true;

            return;
        }

        await CompleteAsync(OnDelete);
    }

    private async Task CompleteAsync(Func<Task<string?>> action)
    {
        _isBusy = true;

        try
        {
            _failure = await action();
        }
        finally
        {
            _isBusy = false;
        }

        if (_failure is null)
        {
            Dialog.Close();
        }
    }

    private string? GetError(bool isInvalid, string key)
    {
        return _isChecked && isInvalid ? Localizer[key].Value : null;
    }
}
