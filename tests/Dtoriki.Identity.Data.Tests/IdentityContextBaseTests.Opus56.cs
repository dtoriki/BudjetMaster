/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс IdentityContextBase.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Удаление зависимой сущности не затрагивает пользователя.
 * 2. Удалённые записи остаются в базе с признаком удаления.
 * 3. Удаление пользователя каскадно помечает незагруженные зависимые сущности.
 * 4. Удалённая сущность перестаёт быть доступной через контекст.
 */

using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dtoriki.Identity.Data.Tests;

public partial class IdentityContextBaseTests : IDisposable
{
    private readonly SqliteIdentityDatabase _database = new();

    public void Dispose()
    {
        _database.Dispose();
    }

    /*
     * Этот тест проверяет, что удаление клейма не удаляет пользователя, которому он принадлежит.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(true, Label = "async")]
    [InlineData(false, Label = "sync")]
    public async Task SaveChanges_KeepsUser_WhenClaimIsRemoved(bool isAsync)
    {
        // Arrange
        Guid userId = await SeedUserWithClaimAsync();

        // Act
        await RemoveClaimAsync(isAsync);

        // Assert
        await using TestIdentityContext context = _database.CreateContext();
        Assert.True(await context.Users.AnyAsync(user => user.Id == userId, TestContext.Current.CancellationToken));
    }

    /*
     * Этот тест проверяет, что удалённый клейм остаётся в базе с признаком удаления.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(true, Label = "async")]
    [InlineData(false, Label = "sync")]
    public async Task SaveChanges_MarksClaimAsDeleted_WhenClaimIsRemoved(bool isAsync)
    {
        // Arrange
        await SeedUserWithClaimAsync();

        // Act
        await RemoveClaimAsync(isAsync);

        // Assert
        await using TestIdentityContext context = _database.CreateContext();
        Assert.True(await context.UserClaims.IgnoreQueryFilters().AnyAsync(claim => claim.IsDeleted, TestContext.Current.CancellationToken));
    }

    /*
     * Этот тест проверяет, что удалённый пользователь остаётся в базе с признаком удаления.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(true, Label = "async")]
    [InlineData(false, Label = "sync")]
    public async Task SaveChanges_MarksUserAsDeleted_WhenUserIsRemoved(bool isAsync)
    {
        // Arrange
        Guid userId = await SeedUserWithClaimAsync();

        // Act
        await RemoveUserAsync(userId, isAsync);

        // Assert
        await using TestIdentityContext context = _database.CreateContext();
        Assert.True(await context.Users.IgnoreQueryFilters().AnyAsync(user => user.Id == userId && user.IsDeleted, TestContext.Current.CancellationToken));
    }

    /*
     * Этот тест проверяет, что удаление пользователя помечает удалёнными его клеймы,
     * даже если они не были загружены в контекст.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(true, Label = "async")]
    [InlineData(false, Label = "sync")]
    public async Task SaveChanges_MarksClaimAsDeleted_WhenUserIsRemoved(bool isAsync)
    {
        // Arrange
        Guid userId = await SeedUserWithClaimAsync();

        // Act
        await RemoveUserAsync(userId, isAsync);

        // Assert
        await using TestIdentityContext context = _database.CreateContext();
        Assert.True(await context.UserClaims.IgnoreQueryFilters().AnyAsync(claim => claim.UserId == userId && claim.IsDeleted, TestContext.Current.CancellationToken));
    }

    /*
     * Этот тест проверяет, что удалённый пользователь не возвращается поиском по ключу
     * из того же контекста, в котором он был удалён.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(true, Label = "async")]
    [InlineData(false, Label = "sync")]
    public async Task SaveChanges_HidesUserFromSameContext_WhenUserIsRemoved(bool isAsync)
    {
        // Arrange
        Guid userId = await SeedUserWithClaimAsync();
        await using TestIdentityContext context = _database.CreateContext();
        context.Users.Remove(await context.Users.SingleAsync(user => user.Id == userId, TestContext.Current.CancellationToken));

        // Act
        await SaveAsync(context, isAsync);

        // Assert
        Assert.Null(await context.Users.FindAsync([userId], TestContext.Current.CancellationToken));
    }

    private async Task<Guid> SeedUserWithClaimAsync()
    {
        await using TestIdentityContext context = _database.CreateContext();
        IdentityUserEntity user = new("alice") { Email = "alice@example.test" };
        context.Users.Add(user);
        context.UserClaims.Add(new IdentityUserClaimEntity() { UserId = user.Id, ClaimType = "type", ClaimValue = "value" });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return user.Id;
    }

    private async Task RemoveClaimAsync(bool isAsync)
    {
        await using TestIdentityContext context = _database.CreateContext();
        // Пользователь загружается вместе с клеймом: так же работает UserManager.
        context.UserClaims.Remove(await context.UserClaims.Include(claim => claim.User).SingleAsync(TestContext.Current.CancellationToken));
        await SaveAsync(context, isAsync);
    }

    private async Task RemoveUserAsync(Guid userId, bool isAsync)
    {
        await using TestIdentityContext context = _database.CreateContext();
        context.Users.Remove(await context.Users.SingleAsync(user => user.Id == userId, TestContext.Current.CancellationToken));
        await SaveAsync(context, isAsync);
    }

    private static async Task SaveAsync(TestIdentityContext context, bool isAsync)
    {
        if (isAsync)
        {
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            return;
        }

        context.SaveChanges();
    }
}
