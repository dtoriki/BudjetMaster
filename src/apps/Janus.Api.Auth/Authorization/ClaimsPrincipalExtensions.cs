using System.Security.Claims;
using OpenIddict.Abstractions;

namespace Janus.Api.Auth.Authorization;

internal static class ClaimsPrincipalExtensions
{
    extension(ClaimsPrincipal principal)
    {
        public Guid? GetUserId()
        {
            return Guid.TryParse(principal.GetClaim(OpenIddictConstants.Claims.Subject), out Guid userId) ? userId : null;
        }
    }
}
