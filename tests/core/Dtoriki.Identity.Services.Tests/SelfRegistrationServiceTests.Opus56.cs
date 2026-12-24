/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс SelfRegistrationService.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Новый пользователь не получает ролей, а выданный токен входа принадлежит ему.
 * 2. Лимит попыток действует на один адрес и не мешает другим.
 * 3. Адреса одной сети IPv6 и разные записи одного адреса IPv4 считаются вместе.
 * 4. Отказ из-за занятого имени или адреса почты не раскрывает, что именно занято.
 */

using System.Net;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Dtoriki.Identity.Services.Sign;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Services.Tests;

public partial class SelfRegistrationServiceTests : IDisposable
{
    private const string ADDRESS = "203.0.113.7";

    private readonly IdentityServicesFixture _fixture = new();

    public void Dispose()
    {
        _fixture.Dispose();
    }

    /*
     * Этот тест проверяет, что самостоятельно зарегистрированный пользователь не получает ролей.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RegisterAsync_AssignsNoRoles()
    {
        // Arrange
        await RegisterAsync("alice", ADDRESS);

        // Act
        IList<string> roles = await _fixture.ExecuteAsync(async (UserManager<IdentityUserEntity> manager) =>
            await manager.GetRolesAsync((await manager.FindByNameAsync("alice"))!));

        // Assert
        Assert.Empty(roles);
    }

    /*
     * Этот тест проверяет, что токен входа выдан именно зарегистрированному пользователю.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RegisterAsync_ReturnsTokenOfRegisteredUser()
    {
        // Arrange
        OperationResult<string> result = await RegisterAsync("alice", ADDRESS);
        IdentityUserEntity? user = await _fixture.ExecuteAsync((UserManager<IdentityUserEntity> manager) => manager.FindByNameAsync("alice"));

        // Act
        string userId = await _fixture.ExecuteAsync((ISignInTokenCache cache) =>
        {
            cache.TryConsume(result.Value, out string id, out _);

            return Task.FromResult(id);
        });

        // Assert
        Assert.Equal(user!.Id.ToString(), userId);
    }

    /*
     * Этот тест проверяет, что после исчерпания лимита регистрация с того же адреса отклоняется, а с другого проходит.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(ADDRESS, false)]
    [InlineData("::ffff:203.0.113.7", false)]
    [InlineData("203.0.113.8", true)]
    [InlineData(null, true)]
    public async Task RegisterAsync_LimitsAttemptsPerAddress(string? address, bool expected)
    {
        // Arrange
        for (int index = 0; index < IdentityServicesFixture.REGISTRATION_LIMIT; index++)
        {
            await RegisterAsync($"user{index}", ADDRESS);
        }

        // Act
        OperationResult<string> result = await RegisterAsync("alice", address);

        // Assert
        Assert.Equal(expected, result.IsSuccess);
    }

    /*
     * Этот тест проверяет, что попытки считаются на сеть IPv6 /64 и на адрес IPv4.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("2001:db8:1:2:aaaa::1", "2001:db8:1:2::")]
    [InlineData("2001:db8:1:3::1", "2001:db8:1:3::")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData(null, "unknown")]
    public void GetPartitionKey_ReturnsNetwork(string? address, string expected)
    {
        // Arrange
        IPAddress? ipAddress = address is null ? null : IPAddress.Parse(address);

        // Act
        string key = SelfRegistrationService.GetPartitionKey(ipAddress);

        // Assert
        Assert.Equal(expected, key);
    }

    /*
     * Этот тест проверяет, что текст отказа одинаков для занятого имени, занятого адреса и обоих сразу.
     * Проверка адреса до сохранения в тестовой настройке выключена, поэтому повтор адреса отклоняет
     * уникальный индекс базы, как при параллельной регистрации.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("alice", "other@example.test")]
    [InlineData("other", "alice@example.test")]
    [InlineData("alice", "alice@example.test")]
    public async Task RegisterAsync_ReturnsSameReason_WhenNameOrEmailIsTaken(string userName, string email)
    {
        // Arrange
        await RegisterAsync("alice", ADDRESS);

        // Act
        OperationResult<string> result = await RegisterAsync(userName, ADDRESS, email);

        // Assert
        Assert.Equal(["Имя пользователя или адрес электронной почты уже используются."], result.Reasons);
    }

    private Task<OperationResult<string>> RegisterAsync(string userName, string? address, string? email = null)
    {
        return _fixture.ExecuteAsync((ISelfRegistrationService service) => service.RegisterAsync(
            userName,
            email ?? $"{userName}@example.test",
            IdentityServicesFixture.PASSWORD,
            address is null ? null : IPAddress.Parse(address),
            TestContext.Current.CancellationToken));
    }
}
