using Janus.Api.Authorization;
using Janus.Api.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Janus.Api.Controllers;

/// <summary>
/// Базовый класс контроллеров бюджета: определяет пользователя по токену и составляет отказы на его языке.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
[ApiController]
[Authorize]
public abstract class BudgetController : ControllerBase
{
    private readonly IStringLocalizer<ApiTexts> _localizer;

    /// <summary>
    /// Возвращает идентификатор пользователя, которому выдан токен.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается, если запрос не прошёл проверку доступа.</exception>
    protected Guid UserId => User.GetUserId()
        ?? throw new InvalidOperationException("В токене нет идентификатора пользователя.");

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="BudgetController"/>.
    /// </summary>
    /// <param name="localizer">Словарь текстов.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="localizer"/> равен <see langword="null"/>.</exception>
    protected BudgetController(IStringLocalizer<ApiTexts> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        _localizer = localizer;
    }

    /// <summary>
    /// Составляет отказ с причиной на языке запроса.
    /// </summary>
    /// <param name="textKey">Ключ текста с причиной.</param>
    /// <param name="statusCode">Код ответа.</param>
    /// <returns>Ответ API.</returns>
    protected ObjectResult Refuse(string textKey, int statusCode = StatusCodes.Status400BadRequest)
    {
        return Problem(_localizer[textKey], statusCode: statusCode);
    }
}
