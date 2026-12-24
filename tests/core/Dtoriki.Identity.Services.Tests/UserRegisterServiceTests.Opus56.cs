/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс UserRegisterService.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Регистрация с ролями, в том числе повторяющимися в разном регистре.
 * 2. Отсутствие пользователя в базе, если роль создать не удалось.
 * 3. Мягкое удаление пользователя.
 */

using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dtoriki.Identity.Services.Tests;

public partial class UserRegisterServiceTests : IDisposable
{
    private readonly IdentityServicesFixture _fixture = new();

    public void Dispose()
    {
        _fixture.Dispose();
    }

    /*
     * Этот тест проверяет, что зарегистрированный пользователь получает запрошенные роли.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("Administrator")]
    [InlineData("Administrator", "Reader")]
    public async Task RegisterAsync_AssignsRoles_WhenRolesAreRequested(params string[] roles)
    {
        // Arrange & Act
        await RegisterAsync(roles);

        // Assert
        Assert.Equal(roles, await GetRolesAsync());
    }

    /*
     * Этот тест проверяет, что роль, повторённая в другом регистре, не мешает регистрации.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RegisterAsync_Succeeds_WhenRoleIsRepeatedInDifferentCase()
    {
        // Arrange & Act
        OperationResult<UserRegisterSuccessObject> result = await RegisterAsync("Administrator", "administrator");

        // Assert
        Assert.True(result.IsSuccess);
    }

    /*
     * Этот тест проверяет, что пользователь не остаётся в базе, если имя роли недопустимо.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RegisterAsync_DoesNotLeaveUser_WhenRoleCannotBeCreated()
    {
        // Arrange
        await Record.ExceptionAsync(() => RegisterAsync("Administrator", " "));

        // Act
        await using TestIdentityContext context = _fixture.CreateContext();
        bool isUserPresent = await context.Users.AnyAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(isUserPresent);
    }

    /*
     * Этот тест проверяет, что удалённый пользователь остаётся в базе с признаком удаления.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task DeleteAsync_MarksUserAsDeleted_WhenUserExists()
    {
        // Arrange
        OperationResult<UserRegisterSuccessObject> registered = await RegisterAsync();
        Guid userId = registered.Value.User.Id;

        // Act
        await _fixture.ExecuteAsync((IUserRegisterService service) => service.DeleteAsync(userId, TestContext.Current.CancellationToken));

        // Assert
        await using TestIdentityContext context = _fixture.CreateContext();
        Assert.True(await context.Users.IgnoreQueryFilters().AnyAsync(user => user.Id == userId && user.IsDeleted, TestContext.Current.CancellationToken));
    }

    private Task<OperationResult<UserRegisterSuccessObject>> RegisterAsync(params string[] roles)
    {
        return _fixture.ExecuteAsync((IUserRegisterService service) =>
            service.RegisterAsync("alice", "alice@example.test", IdentityServicesFixture.PASSWORD, roles, TestContext.Current.CancellationToken));
    }

    private Task<string[]> GetRolesAsync()
    {
        return _fixture.ExecuteAsync(async (UserManager<IdentityUserEntity> manager) =>
        {
            IdentityUserEntity? user = await manager.FindByNameAsync("alice");
            IList<string> roles = await manager.GetRolesAsync(user!);

            return roles.Order().ToArray();
        });
    }
}
