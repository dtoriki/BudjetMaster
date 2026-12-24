using System.Net;
using System.Text.Json;
using Dtoriki.BudjetMaster.Auth.Seed;
using Dtoriki.BudjetMaster.Identity.Data;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Dtoriki.Identity.Services.Sign;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Dtoriki.BudjetMaster.Auth.Tests;

/*
 * Поднимает сервер авторизации с настоящим AppStartup в памяти: ошибки входа возникают на стыке
 * маршрутизации, cookie-аутентификации и OpenIddict, поэтому проверка контроллера в отрыве от них
 * ничего бы не показала. Заменены только внешние зависимости: PostgreSQL — на SQLite,
 * хранилище ключей Data Protection — на ключи в памяти.
 */
internal sealed class AuthServerFixture : IAsyncDisposable
{
    public const string CLIENT_ORIGIN = "https://client.test";
    public const string REDIRECT_URI = CLIENT_ORIGIN + "/authentication/login-callback";

    // Пара verifier/challenge из приложения B к RFC 7636.
    private const string CODE_VERIFIER = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
    private const string CODE_CHALLENGE = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM";
    private const string CLIENT_ID = "test-web";
    private const string USER_NAME = "tester";
    private const string PASSWORD = "CorrectHorseBattery1!";

    private static readonly Uri _baseAddress = new("https://auth.test");

    private readonly SqliteConnection _connection;
    private readonly IHost _host;
    private readonly HttpClient _client;
    private readonly CookieContainer _cookies = new();

    private AuthServerFixture(SqliteConnection connection, IHost host)
    {
        _connection = connection;
        _host = host;
        _client = host.GetTestServer().CreateClient();
        _client.BaseAddress = _baseAddress;
    }

    public static async Task<AuthServerFixture> StartAsync(CancellationToken cancellationToken)
    {
        SqliteConnection connection = new("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        IHost host = BuildHost(connection);
        await InitializeAsync(host, cancellationToken);

        return new AuthServerFixture(connection, host);
    }

    public static string BuildAuthorizeUri(string extraQuery = "")
    {
        return "/connect/authorize?response_type=code"
            + $"&client_id={CLIENT_ID}"
            + $"&redirect_uri={Uri.EscapeDataString(REDIRECT_URI)}"
            + $"&scope={Uri.EscapeDataString("openid profile budget-api")}"
            + "&state=state-1"
            + $"&code_challenge={CODE_CHALLENGE}&code_challenge_method=S256"
            + extraQuery;
    }

    // Отправляет запрос с куками, накопленными предыдущими ответами, и не следует перенаправлениям.
    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri uri = new(_baseAddress, request.RequestUri!);
        string cookieHeader = _cookies.GetCookieHeader(uri);
        if (cookieHeader.Length > 0)
        {
            request.Headers.Add("Cookie", cookieHeader);
        }

        HttpResponseMessage response = await _client.SendAsync(request, cancellationToken);

        if (response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookies))
        {
            foreach (string setCookie in setCookies)
            {
                _cookies.SetCookies(uri, setCookie);
            }
        }

        return response;
    }

    public Task<HttpResponseMessage> GetAsync(string uri, CancellationToken cancellationToken)
    {
        return SendAsync(new HttpRequestMessage(HttpMethod.Get, uri), cancellationToken);
    }

    /*
     * Повторяет действия формы входа: проверяет пароль, получает одноразовый токен
     * и открывает страницу, которая меняет его на куку. Возвращает адрес, куда отправлен браузер.
     */
    public async Task<string> SignInAsync(string returnUrl, CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = _host.Services.CreateAsyncScope();

        (_, string? token) = await scope.ServiceProvider
            .GetRequiredService<ISignService>()
            .IssueSignInTokenAsync(USER_NAME, PASSWORD, rememberMe: false, cancellationToken);

        using HttpResponseMessage response = await GetAsync(
            $"/account/perform-login?token={token}&returnUrl={Uri.EscapeDataString(returnUrl)}",
            cancellationToken);

        return response.Headers.Location!.OriginalString;
    }

    public async Task<JsonElement> ExchangeCodeAsync(string code, CancellationToken cancellationToken)
    {
        Dictionary<string, string> form = new()
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = CLIENT_ID,
            ["redirect_uri"] = REDIRECT_URI,
            ["code"] = code,
            ["code_verifier"] = CODE_VERIFIER,
        };

        using HttpResponseMessage response = await _client.PostAsync("/connect/token", new FormUrlEncodedContent(form), cancellationToken);

        return JsonElement.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _host.StopAsync();
        _host.Dispose();
        await _connection.DisposeAsync();
    }

    private static IHost BuildHost(SqliteConnection connection)
    {
        Dictionary<string, string?> settings = new()
        {
            ["BudjetMasterDb:Host"] = "unused",
            ["BudjetMasterDb:Database"] = "unused",
            ["BudjetMasterDb:UserName"] = "unused",
            ["BudjetMasterDb:Password"] = "unused",
            ["AuthServer:Clients:0:ClientId"] = CLIENT_ID,
            ["AuthServer:Clients:0:RedirectUris:0"] = REDIRECT_URI,
            ["AuthServer:Clients:0:Scopes:0"] = "budget-api",
        };

        return new HostBuilder()
            .UseEnvironment(Environments.Development)
            .ConfigureAppConfiguration(builder => builder.AddInMemoryCollection(settings))
            .ConfigureWebHost(builder => builder
                .UseTestServer()
                .UseStartup<AppStartup>()
                .ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<BudjetMasterIdentityContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<BudjetMasterIdentityContext>>();
                    services.AddDbContext<BudjetMasterIdentityContext>(options => options.UseSqlite(connection));
                    services.AddSingleton<IDataProtectionProvider, EphemeralDataProtectionProvider>();
                }))
            .Build();
    }

    private static async Task InitializeAsync(IHost host, CancellationToken cancellationToken)
    {
        await using (AsyncServiceScope scope = host.Services.CreateAsyncScope())
        {
            IServiceProvider provider = scope.ServiceProvider;

            await provider.GetRequiredService<BudjetMasterIdentityContext>().Database.EnsureCreatedAsync(cancellationToken);
            await provider.GetRequiredService<OpenIddictSeeder>().SeedAsync(provider, cancellationToken);

            OperationResult<UserRegisterSuccessObject> registration = await provider
                .GetRequiredService<IUserRegisterService>()
                .RegisterAsync(USER_NAME, "tester@example.test", PASSWORD, [], cancellationToken);

            if (!registration.IsSuccess)
            {
                throw new InvalidOperationException(string.Join("; ", registration.Reasons));
            }
        }

        await host.StartAsync(cancellationToken);
    }
}
