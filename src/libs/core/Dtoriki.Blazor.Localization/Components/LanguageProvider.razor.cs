using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace Dtoriki.Blazor.Localization.Components;

/// <summary>
/// Передаёт содержимому язык страницы и меняет его без перезагрузки.
/// </summary>
/// <remarks>
/// Язык выбирает нажатие на элемент с атрибутом <c>data-set-language</c>. Страница должна подключать скрипт
/// <c>_content/Dtoriki.Blazor.Localization/language.js</c>: он запоминает выбор в cookie и сообщает о нём компоненту.
/// Доступны языки из <see cref="RequestLocalizationOptions.SupportedUICultures"/>.
/// </remarks>
public partial class LanguageProvider : ComponentBase, IAsyncDisposable
{
    private DotNetObjectReference<LanguageProvider>? _selfReference;
    private IJSObjectReference? _subscription;

    /// <summary>
    /// Возвращает или задаёт среду выполнения JavaScript.
    /// </summary>
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт журнал.
    /// </summary>
    [Inject]
    private ILogger<LanguageProvider> Logger { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт язык, общий для всех событий страницы.
    /// </summary>
    [Inject]
    private CircuitCulture CircuitCulture { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт параметры, которые содержат доступные языки.
    /// </summary>
    [Inject]
    private IOptions<RequestLocalizationOptions> Options { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт содержимое, которому доступен язык.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Возвращает язык страницы.
    /// </summary>
    public CultureInfo Culture { get; private set; } = CultureInfo.InvariantCulture;

    /// <summary>
    /// Принимает из браузера выбранный язык. Недоступный язык пропускается.
    /// </summary>
    /// <param name="language">Имя культуры.</param>
    [JSInvokable]
    public void OnLanguageChanged(string language)
    {
        CultureInfo? culture = Options.Value.SupportedUICultures?
            .FirstOrDefault(supported => string.Equals(supported.Name, language, StringComparison.OrdinalIgnoreCase));

        if (culture is null || culture.Equals(Culture))
        {
            return;
        }

        CircuitCulture.Select(culture);
        Culture = culture;

        StateHasChanged();
    }

    /// <summary>
    /// Прекращает получать из браузера выбор языка.
    /// </summary>
    /// <returns>Задача освобождения ресурсов.</returns>
    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);

        try
        {
            if (_subscription is not null)
            {
                await _subscription.InvokeVoidAsync("dispose");
                await _subscription.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            // Страница уже закрыта, и подписка исчезла вместе с ней.
        }

        _selfReference?.Dispose();
    }

    /// <inheritdoc/>
    protected override void OnInitialized()
    {
        Culture = CircuitCulture.Selected ?? CultureInfo.CurrentUICulture;
    }

    /// <inheritdoc/>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        _selfReference = DotNetObjectReference.Create(this);

        try
        {
            _subscription = await JsRuntime.InvokeAsync<IJSObjectReference>("pageLanguage.subscribe", _selfReference);
        }
        catch (JSDisconnectedException)
        {
            // Страницу закрыли раньше, чем она подключилась.
        }
        catch (JSException exception)
        {
            Logger.LogWarning(exception, "Не удалось подписаться на выбор языка: проверьте подключение language.js.");
        }
    }
}
