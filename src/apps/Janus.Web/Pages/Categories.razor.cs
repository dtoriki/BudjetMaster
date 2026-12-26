using System.Text.Json;
using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Components;
using Janus.Web.Resources;
using Janus.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using MudBlazor;

namespace Janus.Web.Pages;

/// <summary>
/// Страница категорий: пользователь создаёт, переименовывает и удаляет их сам.
/// </summary>
public partial class Categories : LocalizedComponentBase<WebTexts>
{
    private static readonly DialogOptions _dialogOptions = new() { MaxWidth = MaxWidth.ExtraSmall, FullWidth = true, CloseOnEscapeKey = true };

    private static readonly (OperationKind Kind, string Key)[] _sections =
    [
        (OperationKind.Expense, WebTexts.EXPENSE_CATEGORIES),
        (OperationKind.Income, WebTexts.INCOME_CATEGORIES),
    ];

    private CategoryDetails[]? _categories;
    private bool _isFailed;

    [Inject]
    private BudgetClient Client { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="Categories"/>.
    /// </summary>
    public Categories()
    {
    }

    /// <inheritdoc/>
    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            _categories = await Client.GetCategoriesAsync(CancellationToken.None).ToArrayAsync();
            _isFailed = false;
        }
        catch (AccessTokenNotAvailableException exception)
        {
            exception.Redirect();
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException)
        {
            _isFailed = true;
        }
    }

    private async Task EditAsync(OperationKind kind, CategoryDetails? category)
    {
        DialogParameters<CategoryDialog> parameters = new()
        {
            { dialog => dialog.Kind, kind },
            { dialog => dialog.Category, category },
            { dialog => dialog.OnSave, request => ChangeAsync(() => Client.SaveCategoryAsync(category?.Id, request)) },
        };

        if (category is not null)
        {
            parameters.Add(dialog => dialog.OnDelete, () => ChangeAsync(() => Client.DeleteCategoryAsync(category.Id)));
        }

        await Dialogs.ShowAsync<CategoryDialog>(null, parameters, _dialogOptions);
    }

    // Возвращает причину отказа для окна, а после успешного изменения обновляет список под ним.
    private async Task<string?> ChangeAsync(Func<Task<string?>> change)
    {
        try
        {
            string? failure = await change();

            if (failure is null)
            {
                await LoadAsync();
                StateHasChanged();
            }

            return failure;
        }
        catch (AccessTokenNotAvailableException exception)
        {
            exception.Redirect();

            return Localizer[WebTexts.SAVE_FAILED];
        }
        catch (HttpRequestException)
        {
            return Localizer[WebTexts.SAVE_FAILED];
        }
    }
}
