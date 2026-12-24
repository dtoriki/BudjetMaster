using Dtoriki.Identity.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Обменивает одноразовый токен входа на аутентификационную куку.
/// </summary>
/// <remarks>
/// Тип используется страницей выдачи куки, которая обрабатывает обычный HTTP-запрос,
/// а не запрос внутри SignalR-соединения, и потому может писать заголовки ответа.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="OperationCanceledException"/>
public sealed class SignInTokenProcessor : ISignInTokenProcessor
{
    private readonly UserManager<IdentityUserEntity> _userManager;
    private readonly SignInManager<IdentityUserEntity> _signInManager;
    private readonly ISignInTokenCache _tokenCache;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="SignInTokenProcessor"/>.
    /// </summary>
    /// <param name="userManager">Менеджер пользователей ASP.NET Core Identity.</param>
    /// <param name="signInManager">Менеджер входа ASP.NET Core Identity.</param>
    /// <param name="tokenCache">Хранилище одноразовых токенов входа.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public SignInTokenProcessor(
        UserManager<IdentityUserEntity> userManager,
        SignInManager<IdentityUserEntity> signInManager,
        ISignInTokenCache tokenCache)
    {
        ArgumentNullException.ThrowIfNull(userManager);
        ArgumentNullException.ThrowIfNull(signInManager);
        ArgumentNullException.ThrowIfNull(tokenCache);

        _userManager = userManager;
        _signInManager = signInManager;
        _tokenCache = tokenCache;
    }

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    public async Task<SignInTokenProcessResult> ProcessAsync(string token, CancellationToken cancellationToken = default)
    {
        if (!_tokenCache.TryConsume(token, out string userId, out bool isPersistent))
        {
            return new SignInTokenProcessResult(SignInTokenProcessStatus.TokenExpired);
        }

        cancellationToken.ThrowIfCancellationRequested();

        IdentityUserEntity? user = await _userManager.FindByIdAsync(userId).ConfigureAwait(false);
        if (user is null)
        {
            return new SignInTokenProcessResult(SignInTokenProcessStatus.UserNotFound);
        }

        cancellationToken.ThrowIfCancellationRequested();

        await _signInManager.SignInAsync(user, isPersistent).ConfigureAwait(false);

        return new SignInTokenProcessResult(SignInTokenProcessStatus.Success);
    }
}
