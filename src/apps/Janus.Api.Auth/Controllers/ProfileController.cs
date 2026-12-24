using Dtoriki.Identity.Data.Entities;
using Janus.Api.Auth.Authorization;
using Janus.Api.Auth.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Janus.Api.Auth.Controllers;

/// <summary>
/// Возвращает и изменяет профиль пользователя, которому выдан токен.
/// </summary>
/// <exception cref="ArgumentNullException"/>
[Authorize]
[Route("api/profile")]
public sealed class ProfileController : AuthApiController
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="ProfileController"/>.
    /// </summary>
    /// <param name="userManager">Менеджер пользователей ASP.NET Core Identity.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="userManager"/> равен <see langword="null"/>.</exception>
    public ProfileController(UserManager<IdentityUserEntity> userManager) : base(userManager)
    {
    }

    /// <summary>
    /// Возвращает профиль текущего пользователя.
    /// </summary>
    /// <returns>Сведения о пользователе либо 404, если он удалён.</returns>
    [HttpGet]
    public async Task<ActionResult<UserDetails>> GetAsync()
    {
        IdentityUserEntity? user = await FindCurrentUserAsync().ConfigureAwait(false);
        if (user is null)
        {
            return NotFound();
        }

        return await CreateDetailsAsync(user).ConfigureAwait(false);
    }

    /// <summary>
    /// Изменяет адрес электронной почты текущего пользователя. Новый адрес считается неподтверждённым.
    /// </summary>
    /// <param name="request">Новые данные профиля.</param>
    /// <returns>204 при успехе, 400 с причинами отказа либо 404, если пользователь удалён.</returns>
    [HttpPut]
    public async Task<IActionResult> UpdateAsync(UpdateProfileRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        IdentityUserEntity? user = await FindCurrentUserAsync().ConfigureAwait(false);
        if (user is null)
        {
            return NotFound();
        }

        if (string.Equals(user.Email, request.Email, StringComparison.Ordinal))
        {
            return NoContent();
        }

        return ToResponse(await UserManager.SetEmailAsync(user, request.Email).ConfigureAwait(false));
    }

    private async Task<IdentityUserEntity?> FindCurrentUserAsync()
    {
        return User.GetUserId() is { } userId
            ? await UserManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false)
            : null;
    }
}
