using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Окно новой или существующей категории: название и удаление.
/// </summary>
/// <remarks>
/// Окно закрывается, только если данные сохранены. Причину отказа оно показывает под полем.
/// </remarks>
public partial class CategoryDialog : LocalizedComponentBase<BudgetMudTexts>
{
    private readonly string _formId = $"category-{Guid.NewGuid():N}";

    private string? _name;
    private string? _failure;
    private bool _isChecked;

    // Кнопки на время сохранения не отключаются: отключённая потеряла бы фокус, и Esc перестал бы закрывать окно.
    private bool _isBusy;
    private bool _isDeleteAsked;

    private string? NameError => _isChecked && string.IsNullOrWhiteSpace(_name) ? Localizer[BudgetMudTexts.CATEGORY_NAME_ERROR].Value : null;

    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт изменяемую категорию либо <see langword="null"/> для новой.
    /// </summary>
    [Parameter]
    public CategoryDetails? Category { get; set; }

    /// <summary>
    /// Возвращает или задаёт вид операций, для которых предназначена категория.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public OperationKind Kind { get; set; }

    /// <summary>
    /// Возвращает или задаёт сохранение категории. Оно возвращает причину отказа либо <see langword="null"/> при успехе.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public Func<SaveCategoryRequest, Task<string?>> OnSave { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт удаление категории. Оно возвращает причину отказа либо <see langword="null"/> при успехе.
    /// Если удаление не задано, кнопки удаления нет.
    /// </summary>
    [Parameter]
    public Func<Task<string?>>? OnDelete { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="CategoryDialog"/>.
    /// </summary>
    public CategoryDialog()
    {
    }

    /// <inheritdoc/>
    protected override void OnInitialized()
    {
        _name = Category?.Name;
    }

    private async Task SaveAsync()
    {
        _isChecked = true;

        if (_isBusy || string.IsNullOrWhiteSpace(_name))
        {
            return;
        }

        SaveCategoryRequest request = new() { Kind = Kind, Name = _name.Trim() };

        await CompleteAsync(() => OnSave(request));
    }

    private async Task DeleteAsync()
    {
        if (_isBusy)
        {
            return;
        }

        // Первое нажатие только спрашивает: удалённую категорию не вернуть.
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
}
