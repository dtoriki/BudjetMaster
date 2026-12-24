using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Blocking;
using Janus.Api.Auth.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Janus.Api.Auth.Controllers;

/// <summary>
/// Базовый класс контроллеров API: собирает сведения о пользователе и преобразует ошибки Identity в ответы.
/// </summary>
/// <exception cref="ArgumentNullException"/>
[ApiController]
public abstract class AuthApiController : ControllerBase
{
    /// <summary>
    /// Возвращает менеджер пользователей ASP.NET Core Identity.
    /// </summary>
    protected UserManager<IdentityUserEntity> UserManager { get; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AuthApiController"/>.
    /// </summary>
    /// <param name="userManager">Менеджер пользователей ASP.NET Core Identity.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="userManager"/> равен <see langword="null"/>.</exception>
    protected AuthApiController(UserManager<IdentityUserEntity> userManager)
    {
        ArgumentNullException.ThrowIfNull(userManager);

        UserManager = userManager;
    }

    /// <summary>
    /// Собирает сведения о пользователе вместе с его ролями.
    /// </summary>
    /// <param name="user">Пользователь.</param>
    /// <returns>Сведения о пользователе.</returns>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="user"/> равен <see langword="null"/>.</exception>
    protected async Task<UserDetails> CreateDetailsAsync(IdentityUserEntity user)
    {
        ArgumentNullException.ThrowIfNull(user);

        IList<string> roles = await UserManager.GetRolesAsync(user).ConfigureAwait(false);

        return new UserDetails(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            user.EmailConfirmed,
            user.IsBlocked,
            user.CreatedAtUtc,
            roles.Order(StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// Преобразует результат операции Identity в ответ: 204 при успехе, 400 с причинами при отказе.
    /// </summary>
    /// <param name="result">Результат операции.</param>
    /// <returns>Ответ API.</returns>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="result"/> равен <see langword="null"/>.</exception>
    protected IActionResult ToResponse(IdentityResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Succeeded)
        {
            return NoContent();
        }

        foreach (IdentityError error in result.Errors)
        {
            ModelState.AddModelError(error.Code, error.Description);
        }

        return ValidationProblem();
    }
}
