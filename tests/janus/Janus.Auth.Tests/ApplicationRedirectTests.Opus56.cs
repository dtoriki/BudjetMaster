/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит интеграционные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется переход с сервера авторизации в приложение, настроенный в AppStartup.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Вход без адреса возврата заканчивается в приложении.
 * 2. Неверный адрес приложения в настройках останавливает запуск.
 */

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Janus.Auth.Tests;

public partial class ApplicationRedirectTests
{
    /*
     * Этот тест проверяет, что после входа без адреса возврата браузер попадает в приложение,
     * а не на несуществующую страницу сервера авторизации.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task SignIn_LeadsToApplication_WhenReturnUrlIsNotSet()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthServerFixture server = await AuthServerFixture.StartAsync(cancellationToken);
        string location = await server.SignInAsync("/", cancellationToken);

        // Act
        using HttpResponseMessage response = await server.GetAsync(location, cancellationToken);

        // Assert
        Assert.Equal(AuthServerFixture.CLIENT_ORIGIN, response.Headers.Location?.OriginalString);
    }

    /*
     * Этот тест проверяет, что настройка служб завершается ошибкой, если адрес приложения не задан
     * или не является адресом сайта.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(null)]
    [InlineData("/home")]
    [InlineData("javascript:alert(1)")]
    public async Task ConfigureServices_Throws_WhenApplicationUrlIsInvalid(string? applicationUrl)
    {
        // Arrange
        Dictionary<string, string?> settings = new()
        {
            ["AuthServer:Issuer"] = AuthServerFixture.ISSUER,
            ["AuthServer:ApplicationUrl"] = applicationUrl,
        };
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        AppStartup startup = new(configuration, Mock.Of<IWebHostEnvironment>());

        // Act
        Exception? exception = await Record.ExceptionAsync(() => Task.Run(
            () => startup.ConfigureServices(new ServiceCollection()),
            TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("ApplicationUrl", exception?.Message);
    }
}
