/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс IdentityUserStore.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Снятие роли и её повторное назначение.
 * 2. Сохранение и чтение токена пользователя.
 */

using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Register;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Services.Tests;

public partial class IdentityUserStoreTests : IAsyncLifetime
{
    private const string USER_NAME = "alice";
    private const string ROLE = "Reader";

    private readonly IdentityServicesFixture _fixture = new();

    public async ValueTask InitializeAsync()
    {
        await _fixture.ExecuteAsync((IUserRegisterService service) =>
            service.RegisterAsync(USER_NAME, "alice@example.test", IdentityServicesFixture.PASSWORD, [ROLE], TestContext.Current.CancellationToken));
    }

    public ValueTask DisposeAsync()
    {
        _fixture.Dispose();

        return ValueTask.CompletedTask;
    }

    /*
     * Этот тест проверяет, что снятая роль больше не числится за пользователем.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RemoveFromRoleAsync_RemovesRole_WhenUserHasRole()
    {
        // Arrange
        await ExecuteAsync((manager, user) => manager.RemoveFromRoleAsync(user, ROLE));

        // Act
        bool isInRole = await ExecuteAsync((manager, user) => manager.IsInRoleAsync(user, ROLE));

        // Assert
        Assert.False(isInRole);
    }

    /*
     * Этот тест проверяет, что снятую роль можно назначить снова.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task AddToRoleAsync_AssignsRole_WhenRoleWasRemovedBefore()
    {
        // Arrange
        await ExecuteAsync((manager, user) => manager.RemoveFromRoleAsync(user, ROLE));
        await ExecuteAsync((manager, user) => manager.AddToRoleAsync(user, ROLE));

        // Act
        bool isInRole = await ExecuteAsync((manager, user) => manager.IsInRoleAsync(user, ROLE));

        // Assert
        Assert.True(isInRole);
    }

    /*
     * Этот тест проверяет, что сохранённый токен пользователя читается обратно.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task GetAuthenticationTokenAsync_ReturnsToken_WhenTokenIsStored()
    {
        // Arrange
        await ExecuteAsync((manager, user) => manager.SetAuthenticationTokenAsync(user, "provider", "name", "value"));

        // Act
        string? token = await ExecuteAsync((manager, user) => manager.GetAuthenticationTokenAsync(user, "provider", "name"));

        // Assert
        Assert.Equal("value", token);
    }

    private Task<TResult> ExecuteAsync<TResult>(Func<UserManager<IdentityUserEntity>, IdentityUserEntity, Task<TResult>> action)
    {
        return _fixture.ExecuteAsync(async (UserManager<IdentityUserEntity> manager) =>
        {
            IdentityUserEntity? user = await manager.FindByNameAsync(USER_NAME);

            return await action(manager, user!);
        });
    }
}
