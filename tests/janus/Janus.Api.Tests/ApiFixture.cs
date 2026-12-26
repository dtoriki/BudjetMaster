using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Janus.Budget.Contracts;
using Janus.Budget.Data;
using Janus.Identity.Data;
using Microsoft.AspNetCore.Hosting;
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

namespace Janus.Api.Tests;

/*
 * Поднимает API с настоящим AppStartup в памяти. Заменены только внешние зависимости: PostgreSQL — на SQLite,
 * документ обнаружения сервера авторизации — на готовый набор с ключом, которым подписаны токены тестов.
 */
internal sealed class ApiFixture : IAsyncDisposable
{
    public const string ISSUER = "https://auth.test/";
    public const string AUDIENCE = "test-api";

    private readonly SqliteConnection _connection;
    private readonly IHost _host;
    private readonly HttpClient _client;
    private readonly RsaSecurityKey _signingKey;

    public Guid UserId { get; } = Guid.NewGuid();

    private ApiFixture(SqliteConnection connection, IHost host, RsaSecurityKey signingKey)
    {
        _connection = connection;
        _host = host;
        _signingKey = signingKey;
        _client = host.GetTestServer().CreateClient();
        _client.BaseAddress = new Uri("https://api.test");
    }

    public static async Task<ApiFixture> StartAsync(CancellationToken cancellationToken)
    {
        SqliteConnection connection = new("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        RsaSecurityKey signingKey = new(RSA.Create(2048)) { KeyId = "test-key" };
        IHost host = await StartHostAsync(connection, signingKey, cancellationToken);
        ApiFixture fixture = new(connection, host, signingKey);

        await fixture.ExecuteAsync(async provider =>
        {
            await provider.GetRequiredService<JanusBudgetContext>().Database.EnsureCreatedAsync(cancellationToken);

            return true;
        });

        return fixture;
    }

    // Выпускает access-токен того же вида, что и сервер авторизации.
    public string CreateToken(string subject, string scope = JanusScopes.BUDGET_API, string audience = AUDIENCE)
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

    public async Task<Guid> CreateAccountAsync(string name, decimal openingBalance, CancellationToken cancellationToken, Guid? userId = null)
    {
        return await CreateAsync("/api/accounts", new SaveAccountRequest() { Name = name, OpeningBalance = openingBalance }, userId, cancellationToken);
    }

    public async Task<Guid> CreateCategoryAsync(OperationKind kind, string name, CancellationToken cancellationToken, Guid? userId = null)
    {
        return await CreateAsync("/api/categories", new SaveCategoryRequest() { Kind = kind, Name = name }, userId, cancellationToken);
    }

    public async Task<Guid> CreateOperationAsync(SaveOperationRequest request, CancellationToken cancellationToken, Guid? userId = null)
    {
        return await CreateAsync("/api/operations", request, userId, cancellationToken);
    }

    public async Task<TResult> GetAsync<TResult>(string uri, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsUserAsync(HttpMethod.Get, uri, cancellationToken);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<TResult>(cancellationToken))!;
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

    private async Task<Guid> CreateAsync(string uri, object body, Guid? userId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(
            HttpMethod.Post, uri, CreateToken((userId ?? UserId).ToString()), cancellationToken, body);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<Guid>(cancellationToken);
    }

    private static async Task<IHost> StartHostAsync(
        SqliteConnection connection,
        RsaSecurityKey signingKey,
        CancellationToken cancellationToken)
    {
        Dictionary<string, string?> settings = new()
        {
            ["JanusDb:Host"] = "unused",
            ["JanusDb:Database"] = "unused",
            ["JanusDb:UserName"] = "unused",
            ["JanusDb:Password"] = "unused",
            ["Api:Issuer"] = ISSUER,
            ["Api:Audience"] = AUDIENCE,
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
                    services.RemoveAll<DbContextOptions<JanusBudgetContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<JanusBudgetContext>>();
                    services.AddDbContext<JanusBudgetContext>(options => options.UseSqlite(connection));
                    services.Configure<OpenIddictValidationOptions>(options => options.Configuration = configuration);
                }))
            .Build();

        await host.StartAsync(cancellationToken);

        return host;
    }
}
