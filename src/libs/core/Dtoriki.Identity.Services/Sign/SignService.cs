using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Проверяет учётные данные пользователя и выдаёт одноразовый токен входа.
/// </summary>
/// <remarks>
/// Проверка выполняется в отдельной области служб. В Blazor Server контекст данных привязан
/// к SignalR-соединению, и параллельные операции над одним контекстом приводят к ошибке
/// «The reader is closed». Изолированная область даёт собственные экземпляры менеджеров
/// с независимым контекстом.
/// <para>
/// Служба намеренно не выдаёт аутентификационную куку: заголовки ответа в момент работы
/// компонента уже отправлены. Кука выдаётся страницей, обменивающей токен.
/// </para>
/// </remarks>
/// <exception cref="ArgumentNullException"/>
public sealed class SignService : ISignService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ISignInTokenCache _tokenCache;
    private readonly IStringLocalizer<IdentityTexts> _localizer;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="SignService"/>.
    /// </summary>
    /// <param name="serviceScopeFactory">Фабрика областей служб DI-контейнера.</param>
    /// <param name="tokenCache">Хранилище одноразовых токенов входа.</param>
    /// <param name="localizer">Словарь текстов.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public SignService(
        IServiceScopeFactory serviceScopeFactory,
        ISignInTokenCache tokenCache,
        IStringLocalizer<IdentityTexts> localizer)
    {
        ArgumentNullException.ThrowIfNull(serviceScopeFactory);
        ArgumentNullException.ThrowIfNull(tokenCache);
        ArgumentNullException.ThrowIfNull(localizer);

        _serviceScopeFactory = serviceScopeFactory;
        _tokenCache = tokenCache;
        _localizer = localizer;
    }

    /// <inheritdoc/>
    public async Task<SignInOperationResult<Guid>> ValidateCredentialsAsync(
        string userName,
        string password,
        bool rememberMe,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await ValidateCredentialsInternalAsync(userName, password, rememberMe, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return SignInOperationResult<Guid>.Fail(SignInStatus.Cancelled, () => _localizer[IdentityTexts.SIGN_IN_CANCELLED]);
        }
    }

    /// <inheritdoc/>
    public async Task<(SignInOperationResult<Guid> Result, string? Token)> IssueSignInTokenAsync(
        string userName,
        string password,
        bool rememberMe,
        CancellationToken cancellationToken = default)
    {
        SignInOperationResult<Guid> result = await ValidateCredentialsAsync(userName, password, rememberMe, cancellationToken)
            .ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            return (result, null);
        }

        string token = _tokenCache.Store(result.UserId.ToString(), rememberMe);

        return (result, token);
    }

    private async Task<(SignInOperationResult<Guid>? Failure, IdentityUserEntity? User)> FindAndValidateUserAsync(
        UserManager<IdentityUserEntity> userManager,
        SignInManager<IdentityUserEntity> signInManager,
        string userName,
        string password,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            return (SignInOperationResult<Guid>.Fail(SignInStatus.InvalidCredentials, () => _localizer[IdentityTexts.SIGN_IN_EMPTY_CREDENTIALS]), null);
        }

        IdentityUserEntity? user = await userManager.FindByNameAsync(userName).ConfigureAwait(false)
            ?? await userManager.FindByEmailAsync(userName).ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();

        /*
         * Один текст для неизвестного имени, неверного пароля и блокировки: по разнице сообщений можно было бы
         * подбирать существующие учётные записи. Точная причина остаётся в статусе — для журнала и метрик.
         */
        if (user is null)
        {
            return (SignInOperationResult<Guid>.Fail(SignInStatus.NotFound, () => _localizer[IdentityTexts.SIGN_IN_REJECTED]), null);
        }

        // Блокировка проверяется до пароля: иначе по ответу можно было бы продолжать подбор.
        if (await userManager.IsLockedOutAsync(user).ConfigureAwait(false))
        {
            return (SignInOperationResult<Guid>.Fail(SignInStatus.LockedOut, () => _localizer[IdentityTexts.SIGN_IN_REJECTED]), null);
        }

        bool isPasswordValid = await userManager.CheckPasswordAsync(user, password).ConfigureAwait(false);
        if (!isPasswordValid)
        {
            // Отмена здесь не проверяется: неудачная попытка должна быть учтена в любом случае.
            await userManager.AccessFailedAsync(user).ConfigureAwait(false);

            SignInStatus status = await userManager.IsLockedOutAsync(user).ConfigureAwait(false)
                ? SignInStatus.LockedOut
                : SignInStatus.InvalidCredentials;

            return (SignInOperationResult<Guid>.Fail(status, () => _localizer[IdentityTexts.SIGN_IN_REJECTED]), null);
        }

        cancellationToken.ThrowIfCancellationRequested();

        bool canSignIn = await signInManager.CanSignInAsync(user).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        if (!canSignIn)
        {
            return (SignInOperationResult<Guid>.Fail(SignInStatus.CannotSignIn, () => _localizer[IdentityTexts.SIGN_IN_FORBIDDEN]), null);
        }

        // Ввод второго фактора пока не реализован, поэтому вход отклоняется, а не выполняется по одному паролю.
        if (await userManager.GetTwoFactorEnabledAsync(user).ConfigureAwait(false))
        {
            return (SignInOperationResult<Guid>.Fail(SignInStatus.RequiresTwoFactor, () => _localizer[IdentityTexts.SIGN_IN_TWO_FACTOR_REQUIRED]), null);
        }

        await userManager.ResetAccessFailedCountAsync(user).ConfigureAwait(false);

        return (null, user);
    }

    private async Task<SignInOperationResult<Guid>> ValidateCredentialsInternalAsync(
        string userName,
        string password,
        bool rememberMe,
        CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();

        UserManager<IdentityUserEntity> userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUserEntity>>();
        SignInManager<IdentityUserEntity> signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<IdentityUserEntity>>();

        (SignInOperationResult<Guid>? failure, IdentityUserEntity? user) = await FindAndValidateUserAsync(
            userManager,
            signInManager,
            userName,
            password,
            cancellationToken).ConfigureAwait(false);

        if (failure is not null)
        {
            return failure;
        }

        return SignInOperationResult<Guid>.Success(user!.Id, user.UserName ?? string.Empty, rememberMe);
    }
}
