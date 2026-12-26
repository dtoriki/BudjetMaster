using System.Net;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Blocking;
using Dtoriki.Identity.Services.Errors;
using Dtoriki.Identity.Services.Resources;
using Dtoriki.Identity.Services.Results;
using Dtoriki.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dtoriki.Identity.Services.Accounts;

internal sealed class PasswordRecoveryService : IPasswordRecoveryService
{
    private const string LETTER_KIND = "password-reset";

    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IMailQueue _mailQueue;
    private readonly IMailLayout _mailLayout;
    private readonly AccountLetterLimiter _limiter;
    private readonly AccountMailOptions _options;
    private readonly IStringLocalizer<IdentityTexts> _localizer;
    private readonly ILogger<PasswordRecoveryService> _logger;

    public PasswordRecoveryService(
        IServiceScopeFactory serviceScopeFactory,
        IMailQueue mailQueue,
        IMailLayout mailLayout,
        AccountLetterLimiter limiter,
        IOptions<AccountMailOptions> options,
        IStringLocalizer<IdentityTexts> localizer,
        ILogger<PasswordRecoveryService> logger)
    {
        ArgumentNullException.ThrowIfNull(serviceScopeFactory);
        ArgumentNullException.ThrowIfNull(mailQueue);
        ArgumentNullException.ThrowIfNull(mailLayout);
        ArgumentNullException.ThrowIfNull(limiter);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(logger);

        _serviceScopeFactory = serviceScopeFactory;
        _mailQueue = mailQueue;
        _mailLayout = mailLayout;
        _limiter = limiter;
        _options = options.Value;
        _localizer = localizer;
        _logger = logger;
    }

    /*
     * Вызывающий не узнаёт, отправлено ли письмо: иначе по ответу можно было бы проверять,
     * какие адреса зарегистрированы. Подробности остаются в журнале.
     */
    public async Task<bool> RequestAsync(string email, IPAddress? clientAddress, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_limiter.TryAcquire(clientAddress))
        {
            return false;
        }

        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();
        UserManager<IdentityUserEntity> userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUserEntity>>();

        IdentityUserEntity? user = await userManager.FindByEmailAsync(email.Trim()).ConfigureAwait(false);
        if (user is null)
        {
            return true;
        }

        if (!user.EmailConfirmed || user.IsBlocked)
        {
            _logger.LogInformation("Восстановление пароля пользователя {UserId} отклонено: адрес не подтверждён или запись заблокирована.", user.Id);

            return true;
        }

        if (!_limiter.TryAcquire(user.Id, LETTER_KIND))
        {
            _logger.LogWarning("Исчерпан лимит писем для восстановления пароля пользователя {UserId}.", user.Id);

            return true;
        }

        string token = await userManager.GeneratePasswordResetTokenAsync(user).ConfigureAwait(false);

        // Сбой остаётся в журнале: ошибка в ответе показала бы, что адрес зарегистрирован.
        try
        {
            MailLetter letter = AccountLetterFactory.CreatePasswordReset(user, token, _options, _mailLayout, _localizer);
            await _mailQueue.EnqueueAsync(letter, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(exception, "Письмо для восстановления пароля пользователя {UserId} не принято в очередь.", user.Id);
        }

        return true;
    }

    public async Task<OperationResult<string>> ResetAsync(
        Guid userId,
        string code,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(newPassword);
        cancellationToken.ThrowIfCancellationRequested();

        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();
        UserManager<IdentityUserEntity> userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUserEntity>>();

        IdentityUserEntity? user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
        if (user is null || !user.EmailConfirmed || user.IsBlocked || AccountLetterFactory.DecodeToken(code) is not { } token)
        {
            return OperationResult<string>.Failure(() => [_localizer[IdentityTexts.LINK_INVALID]]);
        }

        IdentityResult result = await userManager.ResetPasswordAsync(user, token, newPassword).ConfigureAwait(false);
        if (!result.Succeeded)
        {
            return OperationResult<string>.Failure(() => result.Errors
                .Select(error => error.Code == nameof(IdentityErrorDescriber.InvalidToken)
                    ? _localizer[IdentityTexts.LINK_INVALID]
                    : LocalizedIdentityError.GetText(error))
                .Distinct()
                .ToArray());
        }

        // Временная блокировка за неверные пароли снимается: иначе и новый пароль не подошёл бы до её окончания.
        IdentityResult unblockResult = await userManager.UnblockAsync(user).ConfigureAwait(false);
        if (!unblockResult.Succeeded)
        {
            _logger.LogWarning("После смены пароля не снята временная блокировка пользователя {UserId}.", user.Id);
        }

        _logger.LogInformation("Пользователь {UserId} задал новый пароль по ссылке из письма.", user.Id);

        return OperationResult<string>.Success(user.UserName ?? string.Empty);
    }
}
