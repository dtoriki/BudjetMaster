using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Janus.Mud.Components;

/// <summary>
/// Подключает тему Janus и хранит выбор между светлой, тёмной и системной темами.
/// </summary>
/// <remarks>
/// Выбор хранит браузер. Страница должна подключать в <c>head</c> скрипт
/// <c>_content/Janus.Mud/janus-theme.js</c>: он применяет сохранённую тему до первой отрисовки.
/// </remarks>
/// <exception cref="JSException"/>
public partial class JanusThemeProvider : ComponentBase, IAsyncDisposable
{
    private DotNetObjectReference<JanusThemeProvider>? _selfReference;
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
    private ILogger<JanusThemeProvider> Logger { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт содержимое, которому доступна тема.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Возвращает выбранный режим темы.
    /// </summary>
    public JanusThemeMode Mode { get; private set; } = JanusThemeMode.System;

    /// <summary>
    /// Возвращает признак действующей тёмной темы.
    /// </summary>
    public bool IsDark { get; private set; }

    /// <summary>
    /// Применяет режим темы и сохраняет его в браузере.
    /// </summary>
    /// <param name="mode">Режим темы.</param>
    /// <returns>Задача, завершающаяся после смены темы.</returns>
    /// <exception cref="JSException">Выбрасывается, если на странице нет скрипта <c>janus-theme.js</c>.</exception>
    public async Task SetModeAsync(JanusThemeMode mode)
    {
        try
        {
            await JsRuntime.InvokeVoidAsync("janusTheme.setMode", mode.ToString().ToLowerInvariant());
        }
        catch (JSDisconnectedException)
        {
            // Страница уже закрыта, менять тему негде.
        }
    }

    /// <summary>
    /// Принимает из браузера действующую тему.
    /// </summary>
    /// <param name="mode">Имя режима темы.</param>
    /// <param name="isDark">Признак тёмной темы.</param>
    [JSInvokable]
    public void OnThemeChanged(string mode, bool isDark)
    {
        Mode = Enum.TryParse(mode, ignoreCase: true, out JanusThemeMode parsed) ? parsed : JanusThemeMode.System;
        IsDark = isDark;

        StateHasChanged();
    }

    /// <summary>
    /// Прекращает получать из браузера изменения темы.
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
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        _selfReference = DotNetObjectReference.Create(this);

        try
        {
            _subscription = await JsRuntime.InvokeAsync<IJSObjectReference>("janusTheme.subscribe", _selfReference);
        }
        catch (JSDisconnectedException)
        {
            // Страницу закрыли раньше, чем она подключилась.
        }
        catch (JSException exception)
        {
            Logger.LogWarning(exception, "Не удалось получить тему страницы: проверьте подключение janus-theme.js.");
        }
    }
}
