using Microsoft.AspNetCore.Authorization;

namespace Janus.Api.Auth.Authorization;

// Требует области auth-api, действующей учётной записи и, если роль указана, наличия этой роли.
internal sealed class ActiveUserRequirement : IAuthorizationRequirement
{
    public string? Role { get; }

    public ActiveUserRequirement(string? role = null)
    {
        Role = role;
    }
}
