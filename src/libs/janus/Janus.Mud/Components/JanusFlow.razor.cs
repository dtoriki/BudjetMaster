using Dtoriki.Blazor.Localization;
using Janus.Mud.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Janus.Mud.Components;

/// <summary>
/// Анимированный рисунок: доходы стекаются к кругу Janus, расходы расходятся из него.
/// </summary>
/// <remarks>
/// Рисунок занимает весь ближайший позиционированный контейнер, а при ширине окна до 900 px —
/// полосу высотой 250 px вверху. Движение останавливается, пока вкладка скрыта. Если в системе
/// включено уменьшение движения, рисунок неподвижен. Цвета задаёт <see cref="JanusThemeProvider"/>.
/// Ошибка рисунка записывается в журнал и не мешает работе страницы.
/// </remarks>
public partial class JanusFlow : LocalizedComponentBase<JanusMudTexts>, IAsyncDisposable
{
    private const string MODULE_PATH = "./_content/Janus.Mud/janus-flow.js";

    private ElementReference _canvas;
    private IJSObjectReference? _module;
    private IJSObjectReference? _animation;
    private bool _isDisposed;

    /// <summary>
    /// Возвращает или задаёт среду выполнения JavaScript.
    /// </summary>
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт журнал.
    /// </summary>
    [Inject]
    private ILogger<JanusFlow> Logger { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт дополнительные CSS-классы.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Останавливает анимацию и освобождает модуль JavaScript.
    /// </summary>
    /// <returns>Задача освобождения ресурсов.</returns>
    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        _isDisposed = true;

        await ReleaseAsync();
    }

    /// <inheritdoc/>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            _module = await JsRuntime.InvokeAsync<IJSObjectReference>("import", MODULE_PATH);

            if (!_isDisposed)
            {
                _animation = await _module.InvokeAsync<IJSObjectReference>("start", _canvas);
            }

            // Пока модуль загружался и рисунок запускался, страницу могли покинуть.
            if (_isDisposed)
            {
                await ReleaseAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            // Страницу закрыли раньше, чем запустился рисунок.
        }
        catch (JSException exception)
        {
            Logger.LogWarning(exception, "Не удалось запустить рисунок Janus.");
        }
    }

    private async Task ReleaseAsync()
    {
        try
        {
            if (_animation is not null)
            {
                await _animation.InvokeVoidAsync("dispose");
                await _animation.DisposeAsync();
            }

            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            // Страница уже закрыта, и анимация остановилась вместе с ней.
        }
    }
}
