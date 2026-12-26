using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Accounts;
using Janus.Api.Auth.Authorization;
using Janus.Api.Auth.Models;
using Janus.Api.Auth.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Janus.Api.Auth.Controllers;

/// <summary>
/// Возвращает и изменяет профиль пользователя, которому выдан токен.
/// </summary>
/// <exception cref="ArgumentNullException"/>
[Authorize]
[Route("api/profile")]
public sealed class ProfileController : AuthApiController
{
    private readonly IEmailConfirmationService _confirmationService;
    private readonly IStringLocalizer<ApiAuthTexts> _localizer;
    private readonly ILogger<ProfileController> _logger;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="ProfileController"/>.
    /// </summary>
    /// <param name="userManager">Менеджер пользователей ASP.NET Core Identity.</param>
    /// <param name="confirmationService">Служба подтверждения адреса электронной почты.</param>
    /// <param name="localizer">Словарь текстов.</param>
    /// <param name="logger">Логгер для записи неотправленных писем.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public ProfileController(
        UserManager<IdentityUserEntity> userManager,
        IEmailConfirmationService confirmationService,
        IStringLocalizer<ApiAuthTexts> localizer,
        ILogger<ProfileController> logger)
        : base(userManager)
    {
        ArgumentNullException.ThrowIfNull(confirmationService);
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(logger);

        _confirmationService = confirmationService;
        _localizer = localizer;
        _logger = logger;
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
    /// Изменяет адрес электронной почты текущего пользователя. Новый адрес считается неподтверждённым,
    /// и на него отправляется письмо со ссылкой. Прежние refresh-токены и письма перестают действовать.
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

        IdentityResult result = await UserManager.SetEmailAsync(user, request.Email).ConfigureAwait(false);
        if (result.Succeeded)
        {
            await SendConfirmationAsync(user.Id).ConfigureAwait(false);
        }

        return ToResponse(result);
    }

    /// <summary>
    /// Повторно отправляет письмо для подтверждения адреса текущего пользователя.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>202, если письмо поставлено в очередь, 204, если адрес уже подтверждён, 429, если исчерпан лимит писем, либо 503, если очередь недоступна.</returns>
    /// <exception cref="OperationCanceledException">Выбрасывается, если запрос прерван клиентом.</exception>
    [HttpPost("email-confirmation")]
    public async Task<IActionResult> SendEmailConfirmationAsync(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
        {
            return NotFound();
        }

        ConfirmationLetterStatus status = await _confirmationService.SendAsync(userId, cancellationToken).ConfigureAwait(false);

        return status switch
        {
            ConfirmationLetterStatus.Queued => Accepted(),
            ConfirmationLetterStatus.NotRequired => NoContent(),
            ConfirmationLetterStatus.LimitExceeded => Problem(
                _localizer[ApiAuthTexts.LETTER_LIMIT_EXCEEDED],
                statusCode: StatusCodes.Status429TooManyRequests),
            _ => Problem(_localizer[ApiAuthTexts.LETTER_UNAVAILABLE], statusCode: StatusCodes.Status503ServiceUnavailable),
        };
    }

    /// <summary>
    /// Меняет пароль текущего пользователя. Прежние refresh-токены перестают действовать.
    /// </summary>
    /// <param name="request">Текущий и новый пароли.</param>
    /// <returns>204 при успехе, 400 с причинами отказа, 404, если пользователь удалён, либо 423, если учётная запись временно заблокирована из-за неверных паролей.</returns>
    [HttpPut("password")]
    public async Task<IActionResult> ChangePasswordAsync(ChangePasswordRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        IdentityUserEntity? user = await FindCurrentUserAsync().ConfigureAwait(false);
        if (user is null)
        {
            return NotFound();
        }

        // Блокировка проверяется до пароля: иначе с украденным токеном можно было бы продолжать подбор.
        if (await UserManager.IsLockedOutAsync(user).ConfigureAwait(false))
        {
            return Problem(
                _localizer[ApiAuthTexts.PASSWORD_LOCKED_OUT],
                statusCode: StatusCodes.Status423Locked);
        }

        if (!await UserManager.CheckPasswordAsync(user, request.CurrentPassword).ConfigureAwait(false))
        {
            await UserManager.AccessFailedAsync(user).ConfigureAwait(false);

            return ToResponse(IdentityResult.Failed(UserManager.ErrorDescriber.PasswordMismatch()));
        }

        IdentityResult result = await UserManager
            .ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword)
            .ConfigureAwait(false);

        if (result.Succeeded)
        {
            await UserManager.ResetAccessFailedCountAsync(user).ConfigureAwait(false);
        }

        return ToResponse(result);
    }

    // Адрес уже изменён, поэтому сбой с письмом не превращает ответ в ошибку: письмо можно запросить ещё раз.
    private async Task SendConfirmationAsync(Guid userId)
    {
        try
        {
            await _confirmationService.SendAsync(userId, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Письмо для подтверждения адреса пользователя {UserId} не создано.", userId);
        }
    }

    private async Task<IdentityUserEntity?> FindCurrentUserAsync()
    {
        return User.GetUserId() is { } userId
            ? await UserManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false)
            : null;
    }
}
