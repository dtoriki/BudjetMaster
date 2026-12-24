using Dtoriki.Identity.Services.Sign;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dtoriki.Mud.Authentication.Pages.Account;

/// <summary>
/// Страница обмена одноразового токена входа на аутентификационную куку.
/// </summary>
/// <remarks>
/// Страница обрабатывает обычный HTTP-запрос, а не запрос внутри SignalR-соединения,
/// поэтому может писать заголовки ответа и выдавать куку. Компонент формы входа
/// только проверяет учётные данные и перенаправляет браузер сюда.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
[AllowAnonymous]
public sealed class PerformLoginModel : PageModel
{
    private const string DEFAULT_RETURN_URL = "/";

    private readonly ISignInTokenProcessor _processor;
    private readonly IOptions<PerformLoginOptions> _options;
    private readonly ILogger<PerformLoginModel> _logger;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="PerformLoginModel"/>.
    /// </summary>
    /// <param name="processor">Обработчик одноразового токена входа.</param>
    /// <param name="options">Параметры страницы.</param>
    /// <param name="logger">Логгер для записи непредвиденных ошибок обработки токена.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public PerformLoginModel(
        ISignInTokenProcessor processor,
        IOptions<PerformLoginOptions> options,
        ILogger<PerformLoginModel> logger)
    {
        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _processor = processor;
        _options = options;
        _logger = logger;
    }

    /// <summary>
    /// Потребляет одноразовый токен, выдаёт аутентификационную куку и перенаправляет пользователя.
    /// </summary>
    /// <param name="token">Одноразовый токен входа.</param>
    /// <param name="returnUrl">Локальный адрес возврата после успешного входа.</param>
    /// <returns>Перенаправление на адрес возврата при успехе либо на страницу входа с кодом ошибки.</returns>
    /// <exception cref="OperationCanceledException">Выбрасывается, если запрос прерван клиентом.</exception>
    public async Task<IActionResult> OnGetAsync(string? token, string? returnUrl = DEFAULT_RETURN_URL)
    {
        string loginUrl = _options.Value.LoginUrl;

        SignInTokenProcessResult result;
        try
        {
            result = await _processor.ProcessAsync(token ?? string.Empty, HttpContext.RequestAborted).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Непредвиденная ошибка при обработке одноразового токена входа.");

            return LocalRedirect($"{loginUrl}?error=unknown");
        }

        /*
         * Защита от зацикливания: неудачная попытка могла оставить в returnUrl адрес этой же
         * страницы. Без проверки пользователь после успешного входа снова попал бы сюда
         * с уже потреблённым токеном и получил бы ошибку.
         */
        string safeReturnUrl = returnUrl is not null
            && !returnUrl.StartsWith(Routes.PERFORM_LOGIN, StringComparison.OrdinalIgnoreCase)
                ? returnUrl
                : DEFAULT_RETURN_URL;

        return result.Status switch
        {
            SignInTokenProcessStatus.Success => LocalRedirect(safeReturnUrl),
            SignInTokenProcessStatus.TokenExpired => LocalRedirect($"{loginUrl}?error=expired"),
            SignInTokenProcessStatus.UserNotFound => LocalRedirect($"{loginUrl}?error=not_found"),
            _ => LocalRedirect($"{loginUrl}?error=unknown"),
        };
    }
}
