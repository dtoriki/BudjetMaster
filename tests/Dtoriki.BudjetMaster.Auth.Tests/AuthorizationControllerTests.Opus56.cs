/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс AuthorizationController.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Метка безопасности Identity не попадает ни в один из выдаваемых токенов.
 * 2. Остальные клеймы по-прежнему попадают в access-токен.
 */

using System.Security.Claims;
using Dtoriki.BudjetMaster.Auth.Controllers;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;

namespace Dtoriki.BudjetMaster.Auth.Tests;

public partial class AuthorizationControllerTests
{
    /*
     * Этот тест проверяет, что для метки безопасности не возвращается ни одного назначения.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void GetDestinations_ReturnsEmpty_WhenClaimIsSecurityStamp()
    {
        // Arrange
        Claim claim = new(new ClaimsIdentityOptions().SecurityStampClaimType, "stamp");
        ClaimsPrincipal principal = new(new ClaimsIdentity());

        // Act
        IEnumerable<string> destinations = AuthorizationController.GetDestinations(claim, principal);

        // Assert
        Assert.Empty(destinations);
    }

    /*
     * Этот тест проверяет, что обычные клеймы попадают в access-токен.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(OpenIddictConstants.Claims.Subject)]
    [InlineData(OpenIddictConstants.Claims.Name)]
    [InlineData(OpenIddictConstants.Claims.Email)]
    [InlineData(OpenIddictConstants.Claims.Role)]
    public void GetDestinations_ContainsAccessToken_WhenClaimIsPublic(string claimType)
    {
        // Arrange
        Claim claim = new(claimType, "value");
        ClaimsPrincipal principal = new(new ClaimsIdentity());

        // Act
        IEnumerable<string> destinations = AuthorizationController.GetDestinations(claim, principal);

        // Assert
        Assert.Contains(OpenIddictConstants.Destinations.AccessToken, destinations);
    }
}
