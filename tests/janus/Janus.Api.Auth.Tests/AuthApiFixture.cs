using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Janus.Identity.Data;
using Dtoriki.Mail;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Validation;

namespace Janus.Api.Auth.Tests;

/*
 * Поднимает API с настоящим AppStartup в памяти. Заменены только внешние зависимости: PostgreSQL — на SQLite,
 * документ обнаружения сервера авторизации — на готовый набор с ключом, которым подписаны токены тестов.
 */
internal sealed class AuthApiFixture : IAsyncDisposable
{
    public const string ISSUER = "https://auth.test/";
    public const string AUDIENCE = "test-auth-api";
    public const string ADMINISTRATOR_NAME = "root";
    public const string USER_NAME = "tester";
    public const string PASSWORD = "CorrectHorseBattery1!";

    private readonly SqliteConnection _connection;
    private readonly IHost _host;
    private readonly HttpClient _client;
    private readonly RsaSecurityKey _signingKey;

    public Guid AdministratorId { get; private set; }

    public Guid UserId { get; private set; }

    public CapturingMailQueue MailQueue { get; }

    private AuthApiFixture(SqliteConnection connection, IHost host, RsaSecurityKey signingKey, CapturingMailQueue mailQueue)
    {
        MailQueue = mailQueue;
        _connection = connection;
        _host = host;
        _signingKey = signingKey;
        _client = host.GetTestServer().CreateClient();
        _client.BaseAddress = new Uri("https://api.test");
    }

    public static async Task<AuthApiFixture> StartAsync(CancellationToken cancellationToken)
    {
        SqliteConnection connection = new("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        RsaSecurityKey signingKey = new(RSA.Create(2048)) { KeyId = "test-key" };
        CapturingMailQueue mailQueue = new();
        IHost host = await StartHostAsync(connection, signingKey, mailQueue, cancellationToken);
        AuthApiFixture fixture = new(connection, host, signingKey, mailQueue);

        await fixture.ExecuteAsync(async provider =>
        {
            await provider.GetRequiredService<JanusIdentityContext>().Database.EnsureCreatedAsync(cancellationToken);
            fixture.AdministratorId = await RegisterAsync(provider, ADMINISTRATOR_NAME, [JanusRoles.ADMINISTRATOR], cancellationToken);
            fixture.UserId = await RegisterAsync(provider, USER_NAME, [], cancellationToken);

            return true;
        });

        return fixture;
    }

    // Выпускает access-токен того же вида, что и сервер авторизации.
    public string CreateToken(string subject, string scope = JanusScopes.AUTH_API, string audience = AUDIENCE)
    {
        SecurityTokenDescriptor descriptor = new()
        {
            Issuer = ISSUER,
            Audience = audience,
            Expires = DateTime.UtcNow.AddMinutes(5),
            TokenType = OpenIddictConstants.JsonWebTokenTypes.AccessToken,
            SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.RsaSha256),
            Subject = new ClaimsIdentity(
            [
                new Claim(OpenIddictConstants.Claims.Subject, subject),
                new Claim(OpenIddictConstants.Claims.Scope, scope),
            ]),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    public Task<HttpResponseMessage> SendAsAdministratorAsync(
        HttpMethod method,
        string uri,
        CancellationToken cancellationToken,
        string? acceptLanguage = null)
    {
        return SendAsync(method, uri, CreateToken(AdministratorId.ToString()), cancellationToken, acceptLanguage: acceptLanguage);
    }

    public Task<HttpResponseMessage> SendAsUserAsync(HttpMethod method, string uri, CancellationToken cancellationToken, object? body = null)
    {
        return SendAsync(method, uri, CreateToken(UserId.ToString()), cancellationToken, body);
    }

    public Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string uri,
        string? token,
        CancellationToken cancellationToken,
        object? body = null,
        string? acceptLanguage = null)
    {
        HttpRequestMessage request = new(method, uri);
        if (acceptLanguage is not null)
        {
            request.Headers.Add("Accept-Language", acceptLanguage);
        }

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return _client.SendAsync(request, cancellationToken);
    }

    public Task<IList<string>> GetUserRolesAsync()
    {
        return ExecuteAsync(async provider =>
        {
            UserManager<IdentityUserEntity> manager = provider.GetRequiredService<UserManager<IdentityUserEntity>>();

            return await manager.GetRolesAsync((await manager.FindByNameAsync(USER_NAME))!);
        });
    }

    public async Task<TResult> ExecuteAsync<TResult>(Func<IServiceProvider, Task<TResult>> action)
    {
        await using AsyncServiceScope scope = _host.Services.CreateAsyncScope();

        return await action(scope.ServiceProvider);
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _host.StopAsync();
        _host.Dispose();
        await _connection.DisposeAsync();
        _signingKey.Rsa.Dispose();
    }

    private static async Task<IHost> StartHostAsync(
        SqliteConnection connection,
        RsaSecurityKey signingKey,
        CapturingMailQueue mailQueue,
        CancellationToken cancellationToken)
    {
        Dictionary<string, string?> settings = new()
        {
            ["JanusDb:Host"] = "unused",
            ["JanusDb:Database"] = "unused",
            ["JanusDb:UserName"] = "unused",
            ["JanusDb:Password"] = "unused",
            ["AuthApi:Issuer"] = ISSUER,
            ["AuthApi:Audience"] = AUDIENCE,
        };

        OpenIddictConfiguration configuration = new() { Issuer = new Uri(ISSUER) };
        configuration.SigningKeys.Add(signingKey);

        IHost host = new HostBuilder()
            .UseEnvironment(Environments.Development)
            .ConfigureAppConfiguration(builder => builder.AddInMemoryCollection(settings))
            .ConfigureWebHost(builder => builder
                .UseTestServer()
                .UseStartup<AppStartup>()
                .ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<JanusIdentityContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<JanusIdentityContext>>();
                    services.AddDbContext<JanusIdentityContext>(options => options.UseSqlite(connection));
                    services.AddSingleton<IMailQueue>(mailQueue);
                    services.AddSingleton<IDataProtectionProvider, EphemeralDataProtectionProvider>();
                    services.Configure<OpenIddictValidationOptions>(options => options.Configuration = configuration);
                }))
            .Build();

        await host.StartAsync(cancellationToken);

        return host;
    }

    private static async Task<Guid> RegisterAsync(IServiceProvider provider, string userName, string[] roles, CancellationToken cancellationToken)
    {
        OperationResult<UserRegisterSuccessObject> result = await provider
            .GetRequiredService<IUserRegisterService>()
            .RegisterAsync(userName, $"{userName}@example.test", PASSWORD, roles, cancellationToken);

        return result.Value.User.Id;
    }
}
