using Janus.Budget.Mud;
using Microsoft.JSInterop;

namespace Janus.Web.Services;

// Хранит выбранный вид главной страницы в браузере, как тему и язык.
internal sealed class HomeViewStorage
{
    private const string STORAGE_KEY = "janus-home-view";

    private readonly IJSRuntime _jsRuntime;

    public HomeViewStorage(IJSRuntime jsRuntime)
    {
        ArgumentNullException.ThrowIfNull(jsRuntime);

        _jsRuntime = jsRuntime;
    }

    public async Task<HomeView> ReadAsync()
    {
        try
        {
            string? value = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", STORAGE_KEY);

            return Enum.TryParse(value, ignoreCase: true, out HomeView view) && Enum.IsDefined(view) ? view : HomeView.Flow;
        }
        catch (JSException)
        {
            // Браузер запрещает данные сайтов: выбор действует до закрытия страницы.
            return HomeView.Flow;
        }
    }

    public async Task SaveAsync(HomeView view)
    {
        try
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", STORAGE_KEY, view.ToString().ToLowerInvariant());
        }
        catch (JSException)
        {
            // Браузер запрещает данные сайтов: выбор действует до закрытия страницы.
        }
    }
}
