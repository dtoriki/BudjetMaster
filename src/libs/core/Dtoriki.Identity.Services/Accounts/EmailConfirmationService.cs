using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Blocking;
using Dtoriki.Identity.Services.Resources;
using Dtoriki.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dtoriki.Identity.Services.Accounts;

/*
 * Каждая операция выполняется в своей области служб: в Blazor Server контекст данных привязан
 * к соединению, и параллельные операции над ним недопустимы.
 */
internal sealed class EmailConfirmationService : IEmailConfirmationService
{
    private const string LETTER_KIND = "confirmation";

    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IMailQueue _mailQueue;
    private readonly IMailLayout _mailLayout;
    private readonly AccountLetterLimiter _limiter;
    private readonly AccountMailOptions _options;
    private readonly IStringLocalizer<IdentityTexts> _localizer;
    private readonly ILogger<EmailConfirmationService> _logger;

    public EmailConfirmationService(
        IServiceScopeFactory serviceScopeFactory,
        IMailQueue mailQueue,
        IMailLayout mailLayout,
        AccountLetterLimiter limiter,
        IOptions<AccountMailOptions> options,
        IStringLocalizer<IdentityTexts> localizer,
        ILogger<EmailConfirmationService> logger)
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

    public async Task<ConfirmationLetterStatus> SendAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();
        UserManager<IdentityUserEntity> userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUserEntity>>();

        IdentityUserEntity? user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
        if (user is null || user.IsBlocked || user.EmailConfirmed || string.IsNullOrWhiteSpace(user.Email))
        {
            return ConfirmationLetterStatus.NotRequired;
        }

        if (!_limiter.TryAcquire(user.Id, LETTER_KIND))
        {
            return ConfirmationLetterStatus.LimitExceeded;
        }

        string token = await userManager.GenerateEmailConfirmationTokenAsync(user).ConfigureAwait(false);

        try
        {
            MailLetter letter = AccountLetterFactory.CreateConfirmation(user, token, _options, _mailLayout, _localizer);
            await _mailQueue.EnqueueAsync(letter, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(exception, "Письмо для подтверждения адреса пользователя {UserId} не принято в очередь.", userId);

            return ConfirmationLetterStatus.Unavailable;
        }

        return ConfirmationLetterStatus.Queued;
    }

    public async Task<bool> ConfirmAsync(Guid userId, string code, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(code);
        cancellationToken.ThrowIfCancellationRequested();

        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();
        UserManager<IdentityUserEntity> userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUserEntity>>();

        IdentityUserEntity? user = await userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
        if (user is null || user.IsBlocked || AccountLetterFactory.DecodeToken(code) is not { } token)
        {
            return false;
        }

        IdentityResult result = await userManager.ConfirmEmailAsync(user, token).ConfigureAwait(false);

        return result.Succeeded;
    }
}
