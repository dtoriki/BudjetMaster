using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Окно новой или существующей операции: расхода, дохода или перевода.
/// </summary>
/// <remarks>
/// Окно закрывается, только если данные сохранены. Причину отказа оно показывает под полями.
/// </remarks>
public partial class OperationDialog : LocalizedComponentBase<BudgetMudTexts>
{
    private static readonly (OperationKind Kind, string Key)[] _kinds =
    [
        (OperationKind.Expense, BudgetMudTexts.EXPENSE),
        (OperationKind.Income, BudgetMudTexts.INCOME),
        (OperationKind.Transfer, BudgetMudTexts.TRANSFER),
    ];

    private readonly string _formId = $"operation-{Guid.NewGuid():N}";

    private OperationKind _kind;
    private decimal? _amount;
    private Guid _accountId;
    private Guid? _targetAccountId;
    private string? _category;
    private string? _suggestedCategory;
    private string? _mcc;
    private DateTime? _date;
    private string? _title;
    private string? _failure;
    private bool _isChecked;

    // Кнопки на время сохранения не отключаются: отключённая потеряла бы фокус, и Esc перестал бы закрывать окно.
    private bool _isBusy;
    private bool _isDeleteAsked;

    private bool IsTransfer => _kind == OperationKind.Transfer;

    private bool IsMccInvalid => !IsTransfer && !string.IsNullOrEmpty(_mcc) && !MccCode.IsValid(_mcc);

    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт счета пользователя, хотя бы один.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<AccountDetails> Accounts { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт категории пользователя. В поле категории можно вписать и ту, которой здесь нет.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<CategoryDetails> Categories { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт справочник MCC. В поле можно ввести и код, которого здесь нет.
    /// </summary>
    [Parameter]
    public IReadOnlyList<MccDetails> Mccs { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт изменяемую операцию либо <see langword="null"/> для новой.
    /// </summary>
    [Parameter]
    public OperationDetails? Operation { get; set; }

    /// <summary>
    /// Возвращает или задаёт сегодняшний день пользователя.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public DateOnly Today { get; set; }

    /// <summary>
    /// Возвращает или задаёт поиск категории по виду операции и коду MCC. Он возвращает название либо <see langword="null"/>, если подходящей нет.
    /// Если поиск не задан, код не влияет на категорию.
    /// </summary>
    [Parameter]
    public Func<OperationKind, string, Task<string?>>? OnFindCategory { get; set; }

    /// <summary>
    /// Возвращает или задаёт сохранение операции. Оно возвращает причину отказа либо <see langword="null"/> при успехе.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public Func<SaveOperationRequest, Task<string?>> OnSave { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт удаление операции. Оно возвращает причину отказа либо <see langword="null"/> при успехе.
    /// Если удаление не задано, кнопки удаления нет.
    /// </summary>
    [Parameter]
    public Func<Task<string?>>? OnDelete { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="OperationDialog"/>.
    /// </summary>
    public OperationDialog()
    {
    }

    /// <inheritdoc/>
    protected override void OnInitialized()
    {
        _kind = Operation?.Kind ?? OperationKind.Expense;
        _amount = Operation?.Amount;
        _accountId = Operation?.AccountId ?? Accounts[0].Id;
        _targetAccountId = Operation?.TargetAccountId;
        _category = Operation?.Category;
        _mcc = Operation?.Mcc;
        _date = (Operation?.Date ?? Today).ToDateTime(TimeOnly.MinValue);
        _title = Operation?.Title;
    }

    private async Task SelectKindAsync(OperationKind kind)
    {
        if (_kind == kind)
        {
            return;
        }

        _kind = kind;
        _failure = null;
        _category = null;
        _targetAccountId = IsTransfer ? FindOtherAccount() : null;

        await SuggestCategoryAsync();
    }

    private async Task SelectMccAsync(string? mcc)
    {
        _mcc = mcc?.Trim();

        await SuggestCategoryAsync();
    }

    // Подставляет категорию по коду, но выбранную пользователем не меняет.
    private async Task SuggestCategoryAsync()
    {
        if (OnFindCategory is null || IsTransfer || !MccCode.IsValid(_mcc) || !CanSuggestCategory())
        {
            return;
        }

        (OperationKind kind, string mcc) = (_kind, _mcc!);
        string? category = await OnFindCategory(kind, mcc);

        // Пока ответ шёл, пользователь мог изменить код, вид операции или выбрать категорию сам.
        if (kind == _kind && mcc == _mcc && CanSuggestCategory())
        {
            _category = category;
            _suggestedCategory = category;
        }
    }

    private bool CanSuggestCategory()
    {
        return string.IsNullOrWhiteSpace(_category) || _category == _suggestedCategory;
    }

    // Вписанное название стоит первым: Enter выбирает его, а не похожую категорию.
    private Task<IEnumerable<string>> FindCategoriesAsync(string? text, CancellationToken cancellationToken)
    {
        IEnumerable<string> names = GetCategoryNames();

        if (!string.IsNullOrWhiteSpace(text))
        {
            names = names
                .Where(name => name.Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase))
                .OrderByDescending(name => IsSameCategory(name, text));
        }

        return Task.FromResult(IsNewCategory(text) ? names.Prepend(text!.Trim()) : names);
    }

    private Task<IEnumerable<string>> FindMccsAsync(string? text, CancellationToken cancellationToken)
    {
        return Task.FromResult(MccNames.Find(Mccs, text));
    }

    private bool IsNewCategory(string? name)
    {
        return !IsTransfer && !string.IsNullOrWhiteSpace(name) && !GetCategoryNames().Any(known => IsSameCategory(known, name));
    }

    private IEnumerable<string> GetCategoryNames()
    {
        return Categories.Where(category => category.Kind == _kind).Select(category => category.Name);
    }

    private void SelectAccount(Guid accountId)
    {
        _accountId = accountId;

        if (_targetAccountId == accountId)
        {
            _targetAccountId = FindOtherAccount();
        }
    }

    private Guid? FindOtherAccount()
    {
        return Accounts.FirstOrDefault(account => account.Id != _accountId)?.Id;
    }

    private async Task SaveAsync()
    {
        _isChecked = true;
        _failure = IsTransfer && _targetAccountId is null ? Localizer[BudgetMudTexts.TRANSFER_NEEDS_ACCOUNTS].Value : null;

        if (_isBusy || _amount is null or <= 0 || _date is null || IsMccInvalid || _failure is not null)
        {
            return;
        }

        SaveOperationRequest request = new()
        {
            Kind = _kind,
            Amount = _amount.Value,
            Date = DateOnly.FromDateTime(_date.Value),
            AccountId = _accountId,
            TargetAccountId = _targetAccountId,
            Category = IsTransfer || string.IsNullOrWhiteSpace(_category) ? null : _category.Trim(),
            Mcc = IsTransfer || string.IsNullOrEmpty(_mcc) ? null : _mcc,
            Title = string.IsNullOrWhiteSpace(_title) ? null : _title.Trim(),
        };

        await CompleteAsync(() => OnSave(request));
    }

    private async Task DeleteAsync()
    {
        if (_isBusy)
        {
            return;
        }

        // Первое нажатие только спрашивает: удалённую операцию не вернуть.
        if (!_isDeleteAsked)
        {
            _isDeleteAsked = true;

            return;
        }

        await CompleteAsync(OnDelete!);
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

    private static bool IsSameCategory(string name, string other)
    {
        return string.Equals(name, other.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private string? GetError(bool isInvalid, string key)
    {
        return _isChecked && isInvalid ? Localizer[key].Value : null;
    }

    private string GetAccountName(Guid id)
    {
        return Accounts.FirstOrDefault(account => account.Id == id)?.Name ?? string.Empty;
    }
}
