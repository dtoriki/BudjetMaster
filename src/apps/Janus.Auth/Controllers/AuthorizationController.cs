using System.Collections.Immutable;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Blocking;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Janus.Auth.Controllers;

/// <summary>
/// Обрабатывает эндпоинты OpenID Connect: авторизацию, выдачу токенов, сведения о пользователе и завершение сессии.
/// </summary>
/// <remarks>
/// Контроллер работает в режиме passthrough: OpenIddict проверяет протокольную часть запроса,
/// после чего управление передаётся действиям контроллера, которые формируют набор клеймов
/// и возвращают результат <see cref="Microsoft.AspNetCore.Identity.SignInResult"/> либо <see cref="ForbidResult"/>.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class AuthorizationController : Controller
{
    private const string REAUTHENTICATION_REQUEST_KEY = "ReauthenticationRequest";
    private const string SECURITY_STAMP_CLAIM_TYPE = "AspNet.Identity.SecurityStamp";

    private readonly IOpenIddictApplicationManager _applicationManager;
    private readonly IOpenIddictScopeManager _scopeManager;
    private readonly SignInManager<IdentityUserEntity> _signInManager;
    private readonly UserManager<IdentityUserEntity> _userManager;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AuthorizationController"/>.
    /// </summary>
    /// <param name="applicationManager">Менеджер клиентских приложений OpenIddict.</param>
    /// <param name="scopeManager">Менеджер областей OpenIddict.</param>
    /// <param name="signInManager">Менеджер входа ASP.NET Core Identity.</param>
    /// <param name="userManager">Менеджер пользователей ASP.NET Core Identity.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public AuthorizationController(
        IOpenIddictApplicationManager applicationManager,
        IOpenIddictScopeManager scopeManager,
        SignInManager<IdentityUserEntity> signInManager,
        UserManager<IdentityUserEntity> userManager)
    {
        ArgumentNullException.ThrowIfNull(applicationManager);
        ArgumentNullException.ThrowIfNull(scopeManager);
        ArgumentNullException.ThrowIfNull(signInManager);
        ArgumentNullException.ThrowIfNull(userManager);

        _applicationManager = applicationManager;
        _scopeManager = scopeManager;
        _signInManager = signInManager;
        _userManager = userManager;
    }

    /// <summary>
    /// Обрабатывает запрос авторизации (<c>/connect/authorize</c>) потока Authorization Code + PKCE.
    /// </summary>
    /// <returns>Перенаправление на форму входа, если пользователь не аутентифицирован, либо результат выдачи кода авторизации.</returns>
    /// <exception cref="InvalidOperationException">Выбрасывается, если запрос OpenID Connect не может быть извлечён из контекста.</exception>
    [HttpGet("~/connect/authorize")]
    [HttpPost("~/connect/authorize")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> AuthorizeAsync()
    {
        OpenIddictRequest request = GetOpenIddictRequest();

        AuthenticateResult authenticateResult = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme).ConfigureAwait(false);
        string currentRequestUri = BuildCurrentRequestUri();
        string requestFingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(currentRequestUri)));

        // Чтение удаляет отметку: повторный вход засчитывается один раз и только тому запросу, который его потребовал.
        bool isReauthenticated = TempData[REAUTHENTICATION_REQUEST_KEY] is string fingerprint && fingerprint == requestFingerprint;

        if (!authenticateResult.Succeeded || (!isReauthenticated && IsReauthenticationRequired(request, authenticateResult)))
        {
            if (request.HasPromptValue(PromptValues.None))
            {
                return ForbidInteractionRequired("Требуется интерактивная аутентификация пользователя.");
            }

            /*
             * После входа браузер вернётся с тем же prompt=login или max_age=0, и без отметки форма открывалась бы
             * бесконечно. Прежняя сессия завершается, чтобы к запросу нельзя было вернуться, не введя пароль.
             */
            if (authenticateResult.Succeeded)
            {
                await _signInManager.SignOutAsync().ConfigureAwait(false);
            }

            TempData[REAUTHENTICATION_REQUEST_KEY] = requestFingerprint;

            return Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = currentRequestUri,
                },
                IdentityConstants.ApplicationScheme);
        }

        IdentityUserEntity? user = await _userManager.GetUserAsync(authenticateResult.Principal).ConfigureAwait(false);
        if (user is null)
        {
            return ForbidServerError("Пользователь, связанный с текущей сессией, не найден.");
        }

        if (user.IsBlocked)
        {
            // Сессия завершается, чтобы на этом же браузере можно было войти под другой учётной записью.
            await _signInManager.SignOutAsync().ConfigureAwait(false);

            return ForbidAccessDenied("Учётная запись заблокирована.");
        }

        object? application = await _applicationManager.FindByClientIdAsync(request.ClientId ?? string.Empty).ConfigureAwait(false);
        if (application is null)
        {
            return ForbidInvalidClient("Клиентское приложение с указанным client_id не зарегистрировано.");
        }

        ClaimsPrincipal principal = await CreatePrincipalAsync(user, request.GetScopes()).ConfigureAwait(false);

        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// Обрабатывает запрос выдачи токенов (<c>/connect/token</c>) для потоков Authorization Code,
    /// Refresh Token и Client Credentials.
    /// </summary>
    /// <returns>Результат выдачи токенов либо отказ с описанием причины.</returns>
    /// <exception cref="InvalidOperationException">Выбрасывается, если запрос OpenID Connect не может быть извлечён из контекста либо тип гранта не поддерживается.</exception>
    [HttpPost("~/connect/token")]
    [IgnoreAntiforgeryToken]
    [Produces("application/json")]
    public async Task<IActionResult> ExchangeAsync()
    {
        OpenIddictRequest request = GetOpenIddictRequest();

        if (request.IsClientCredentialsGrantType())
        {
            return await ExchangeClientCredentialsAsync(request).ConfigureAwait(false);
        }

        if (request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType())
        {
            return await ExchangeUserGrantAsync(request).ConfigureAwait(false);
        }

        throw new InvalidOperationException($"Тип гранта '{request.GrantType}' не поддерживается сервером авторизации.");
    }

    /// <summary>
    /// Возвращает сведения о пользователе (<c>/connect/userinfo</c>) по предъявленному access-токену.
    /// </summary>
    /// <returns>Набор клеймов пользователя в формате JSON.</returns>
    [HttpGet("~/connect/userinfo")]
    [HttpPost("~/connect/userinfo")]
    [IgnoreAntiforgeryToken]
    [Produces("application/json")]
    public async Task<IActionResult> UserInfoAsync()
    {
        AuthenticateResult authenticateResult = await HttpContext
            .AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)
            .ConfigureAwait(false);

        string? subject = authenticateResult.Principal?.GetClaim(Claims.Subject);
        if (string.IsNullOrWhiteSpace(subject))
        {
            return ForbidInvalidToken("Предъявленный токен не содержит идентификатор субъекта.");
        }

        IdentityUserEntity? user = await _userManager.FindByIdAsync(subject).ConfigureAwait(false);
        if (user is null)
        {
            return ForbidInvalidToken("Пользователь, связанный с предъявленным токеном, не найден.");
        }

        Dictionary<string, object> claims = new(StringComparer.Ordinal)
        {
            [Claims.Subject] = await _userManager.GetUserIdAsync(user).ConfigureAwait(false),
        };

        ImmutableArray<string> scopes = authenticateResult.Principal!.GetScopes();

        if (scopes.Contains(Scopes.Profile))
        {
            claims[Claims.PreferredUsername] = await _userManager.GetUserNameAsync(user).ConfigureAwait(false) ?? string.Empty;
        }

        if (scopes.Contains(Scopes.Email) && !string.IsNullOrWhiteSpace(user.Email))
        {
            claims[Claims.Email] = user.Email;
            claims[Claims.EmailVerified] = user.EmailConfirmed;
        }

        if (scopes.Contains(Scopes.Roles))
        {
            claims[Claims.Role] = await _userManager.GetRolesAsync(user).ConfigureAwait(false);
        }

        return Ok(claims);
    }

    /// <summary>
    /// Завершает сессию пользователя (<c>/connect/logout</c>) и выполняет перенаправление на клиента.
    /// </summary>
    /// <returns>Результат завершения сессии OpenID Connect.</returns>
    [HttpGet("~/connect/logout")]
    [HttpPost("~/connect/logout")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> LogoutAsync()
    {
        await _signInManager.SignOutAsync().ConfigureAwait(false);

        return SignOut(
            new AuthenticationProperties
            {
                RedirectUri = "/",
            },
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    internal static IEnumerable<string> GetDestinations(Claim claim, ClaimsPrincipal principal)
    {
        // Метка безопасности — внутренняя деталь Identity: access-токен не зашифрован, поэтому наружу она не выдаётся.
        if (claim.Type == SECURITY_STAMP_CLAIM_TYPE)
        {
            yield break;
        }

        /*
         * Остальные клеймы попадают в access-токен всегда, а в identity-токен — только если клиент запросил
         * соответствующую область. Иначе identity-токен раздувается данными, которые клиенту не нужны.
         */
        yield return Destinations.AccessToken;

        switch (claim.Type)
        {
            case Claims.Name or Claims.PreferredUsername:
                if (principal.HasScope(Scopes.Profile))
                {
                    yield return Destinations.IdentityToken;
                }

                break;

            case Claims.Email:
                if (principal.HasScope(Scopes.Email))
                {
                    yield return Destinations.IdentityToken;
                }

                break;

            case Claims.Role:
                if (principal.HasScope(Scopes.Roles))
                {
                    yield return Destinations.IdentityToken;
                }

                break;
        }
    }

    private static bool IsReauthenticationRequired(OpenIddictRequest request, AuthenticateResult authenticateResult)
    {
        if (request.HasPromptValue(PromptValues.Login))
        {
            return true;
        }

        if (request.MaxAge is not { } maxAge)
        {
            return false;
        }

        DateTimeOffset? issuedUtc = authenticateResult.Properties?.IssuedUtc;

        return issuedUtc is null || DateTimeOffset.UtcNow - issuedUtc > TimeSpan.FromSeconds(maxAge);
    }

    private static ForbidResult BuildForbidResult(string error, string description)
    {
        AuthenticationProperties properties = new(
            new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description,
            });

        return new ForbidResult([OpenIddictServerAspNetCoreDefaults.AuthenticationScheme], properties);
    }

    private static ForbidResult ForbidAccessDenied(string description)
    {
        return BuildForbidResult(Errors.AccessDenied, description);
    }

    private static ForbidResult ForbidInvalidClient(string description)
    {
        return BuildForbidResult(Errors.InvalidClient, description);
    }

    private static ForbidResult ForbidInvalidGrant(string description)
    {
        return BuildForbidResult(Errors.InvalidGrant, description);
    }

    private static ForbidResult ForbidInvalidToken(string description)
    {
        return BuildForbidResult(Errors.InvalidToken, description);
    }

    private static ForbidResult ForbidInteractionRequired(string description)
    {
        return BuildForbidResult(Errors.LoginRequired, description);
    }

    private static ForbidResult ForbidServerError(string description)
    {
        return BuildForbidResult(Errors.ServerError, description);
    }

    private OpenIddictRequest GetOpenIddictRequest()
    {
        return HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("Не удалось извлечь запрос OpenID Connect из контекста HTTP.");
    }

    /*
     * Возвращает URI текущего запроса авторизации. Обработчик cookie сам подставит его
     * в параметр ReturnUrl страницы входа, поэтому добавлять путь входа здесь не нужно —
     * иначе получится вложенный returnUrl.
     */
    private string BuildCurrentRequestUri()
    {
        QueryString query = Request.HasFormContentType
            ? QueryString.Create(Request.Form)
            : QueryString.Create(Request.Query);

        return Request.PathBase + Request.Path + query;
    }

    private async Task<ClaimsPrincipal> CreatePrincipalAsync(IdentityUserEntity user, ImmutableArray<string> requestedScopes)
    {
        ClaimsPrincipal principal = await _signInManager.CreateUserPrincipalAsync(user).ConfigureAwait(false);

        // Пересечение запрошенных и зарегистрированных областей: клиент не может расширить набор произвольно.
        principal.SetScopes(requestedScopes);
        principal.SetResources(await _scopeManager.ListResourcesAsync(principal.GetScopes()).ToArrayAsync().ConfigureAwait(false));

        foreach (Claim claim in principal.Claims)
        {
            claim.SetDestinations(GetDestinations(claim, principal));
        }

        return principal;
    }

    private async Task<IActionResult> ExchangeClientCredentialsAsync(OpenIddictRequest request)
    {
        object? application = await _applicationManager.FindByClientIdAsync(request.ClientId ?? string.Empty).ConfigureAwait(false);
        if (application is null)
        {
            return ForbidInvalidClient("Клиентское приложение с указанным client_id не зарегистрировано.");
        }

        ClaimsIdentity identity = new(
            TokenValidationParameters.DefaultAuthenticationType,
            Claims.Name,
            Claims.Role);

        string clientId = await _applicationManager.GetClientIdAsync(application).ConfigureAwait(false) ?? string.Empty;
        string displayName = await _applicationManager.GetDisplayNameAsync(application).ConfigureAwait(false) ?? clientId;

        identity.SetClaim(Claims.Subject, clientId);
        identity.SetClaim(Claims.Name, displayName);

        ClaimsPrincipal principal = new(identity);
        principal.SetScopes(request.GetScopes());
        principal.SetResources(await _scopeManager.ListResourcesAsync(principal.GetScopes()).ToArrayAsync().ConfigureAwait(false));

        foreach (Claim claim in principal.Claims)
        {
            claim.SetDestinations(GetDestinations(claim, principal));
        }

        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private async Task<IActionResult> ExchangeUserGrantAsync(OpenIddictRequest _)
    {
        AuthenticateResult authenticateResult = await HttpContext
            .AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)
            .ConfigureAwait(false);

        if (!authenticateResult.Succeeded || authenticateResult.Principal is null)
        {
            return ForbidInvalidGrant("Предъявленный код авторизации или refresh-токен недействителен.");
        }

        string? subject = authenticateResult.Principal.GetClaim(Claims.Subject);
        if (string.IsNullOrWhiteSpace(subject))
        {
            return ForbidInvalidGrant("Предъявленный токен не содержит идентификатор субъекта.");
        }

        IdentityUserEntity? user = await _userManager.FindByIdAsync(subject).ConfigureAwait(false);
        if (user is null)
        {
            return ForbidInvalidGrant("Пользователь, связанный с предъявленным токеном, больше не существует.");
        }

        if (user.IsBlocked || !await _signInManager.CanSignInAsync(user).ConfigureAwait(false))
        {
            return ForbidInvalidGrant("Пользователю запрещён вход в систему.");
        }

        // Метка меняется вместе с паролем и адресом: без проверки прежние сессии обновляли бы токены и после восстановления доступа.
        if (await _signInManager.ValidateSecurityStampAsync(authenticateResult.Principal).ConfigureAwait(false) is null)
        {
            return ForbidInvalidGrant("Данные для входа изменились, требуется войти заново.");
        }

        ClaimsPrincipal principal = await CreatePrincipalAsync(user, authenticateResult.Principal.GetScopes()).ConfigureAwait(false);

        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}
