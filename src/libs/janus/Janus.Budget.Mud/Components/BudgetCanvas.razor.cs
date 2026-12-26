using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Холст с одним из рисунков модуля <c>budget-canvas.js</c>. Занимает весь родительский блок.
/// </summary>
/// <remarks>
/// Без JavaScript холст остаётся пустым, а страница работает дальше: всё, что есть на рисунке, выведено и текстом.
/// </remarks>
public partial class BudgetCanvas : ComponentBase, IAsyncDisposable
{
    private const string MODULE_PATH = "./_content/Janus.Budget.Mud/budget-canvas.js";

    private ElementReference _canvas;
    private IJSObjectReference? _module;
    private IJSObjectReference? _drawing;
    private object? _shownData;
    private bool _isDisposed;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Inject]
    private ILogger<BudgetCanvas> Logger { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт имя функции модуля, которая запускает рисунок.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public string Drawing { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт данные рисунка. Рисунок обновляется, когда новые данные не равны прежним.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public object Data { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт описание для экранного диктора. Без описания рисунок считается украшением.
    /// </summary>
    [Parameter]
    public string? Description { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="BudgetCanvas"/>.
    /// </summary>
    public BudgetCanvas()
    {
    }

    /// <summary>
    /// Останавливает рисунок.
    /// </summary>
    /// <returns>Задача, завершающаяся после остановки.</returns>
    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        _isDisposed = true;

        await ReleaseAsync();
    }

    /// <inheritdoc/>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        try
        {
            if (firstRender)
            {
                _module = await JsRuntime.InvokeAsync<IJSObjectReference>("import", MODULE_PATH);

                if (!_isDisposed)
                {
                    _shownData = Data;
                    _drawing = await _module.InvokeAsync<IJSObjectReference>(Drawing, _canvas, Data);
                }

                // Пока модуль загружался и рисунок запускался, страницу могли покинуть.
                if (_isDisposed)
                {
                    await ReleaseAsync();
                }
            }

            // Пока рисунок запускался, данные могли смениться.
            if (_drawing is not null && !_isDisposed && !Equals(_shownData, Data))
            {
                _shownData = Data;
                await _drawing.InvokeVoidAsync("update", Data);
            }
        }
        catch (JSDisconnectedException)
        {
            // Страницу закрыли раньше, чем запустился рисунок.
        }
        catch (JSException exception)
        {
            Logger.LogWarning(exception, "Не удалось вывести рисунок {Drawing}.", Drawing);
        }
    }

    private async Task ReleaseAsync()
    {
        try
        {
            if (_drawing is not null)
            {
                await _drawing.InvokeVoidAsync("dispose");
                await _drawing.DisposeAsync();
            }

            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            // Страница уже закрыта, и рисунок остановился вместе с ней.
        }
    }
}
