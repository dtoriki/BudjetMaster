using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Blocking;
using Janus.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;

namespace Janus.Api.Auth.Authorization;

/*
 * Блокировка и роль проверяются по базе, а не по токену: токен действует до часа, и всё это время
 * заблокированный пользователь или бывший администратор сохранял бы прежний доступ.
 */
internal sealed class ActiveUserHandler : AuthorizationHandler<ActiveUserRequirement>
{
    private readonly UserManager<IdentityUserEntity> _userManager;

    public ActiveUserHandler(UserManager<IdentityUserEntity> userManager)
    {
        ArgumentNullException.ThrowIfNull(userManager);

        _userManager = userManager;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ActiveUserRequirement requirement)
    {
        // Субъект токена Client Credentials — идентификатор клиента, а не пользователя.
        if (!context.User.HasScope(JanusScopes.AUTH_API) || context.User.GetUserId() is not { } userId)
        {
            return;
        }

        IdentityUserEntity? user = await _userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
        if (user is null || user.IsBlocked)
        {
            return;
        }

        if (requirement.Role is not null && !await _userManager.IsInRoleAsync(user, requirement.Role).ConfigureAwait(false))
        {
            return;
        }

        context.Succeed(requirement);
    }
}
