using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Web.Resources;
using Janus.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace Janus.Web.Pages;

/// <summary>
/// Страница нового счёта. Её же видит пользователь, у которого счетов ещё нет.
/// </summary>
public partial class NewAccount : LocalizedComponentBase<WebTexts>
{
    private bool? _isFirst;

    [Inject]
    private BudgetClient Client { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private TimeProvider TimeProvider { get; set; } = default!;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="NewAccount"/>.
    /// </summary>
    public NewAccount()
    {
    }

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        try
        {
            DateOnly today = DateOnly.FromDateTime(TimeProvider.GetLocalNow().DateTime);
            _isFirst = !await Client.GetAccountsAsync(today, CancellationToken.None).AnyAsync();
        }
        catch (AccessTokenNotAvailableException exception)
        {
            exception.Redirect();
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            // Об ошибке связи скажет сохранение, а форма одинакова для первого и следующих счетов.
            _isFirst = false;
        }
    }

    private async Task<string?> SaveAsync(SaveAccountRequest request)
    {
        try
        {
            return await Client.SaveAccountAsync(null, request);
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
