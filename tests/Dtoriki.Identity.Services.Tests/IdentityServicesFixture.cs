using Dtoriki.Identity.Data.DependencyInjection;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dtoriki.Identity.Services.Tests;

/*
 * Собирает настоящие службы Identity поверх временной базы SQLite: проверяемые ошибки возникают
 * на стыке служб, хранилища и модели данных, поэтому подмена менеджеров их бы скрыла.
 */
internal sealed class IdentityServicesFixture : IDisposable
{
    public const string PASSWORD = "CorrectHorseBattery1!";
    public const int MAX_FAILED_ATTEMPTS = 3;

    private readonly SqliteIdentityDatabase _database = new();
    private readonly ServiceProvider _serviceProvider;

    public IdentityServicesFixture()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddIdentityContext<TestIdentityContext>(builder => builder.UseSqlite(_database.Connection));
        services
            .AddIdentity<IdentityUserEntity, IdentityRoleEntity>(options => options.Lockout.MaxFailedAccessAttempts = MAX_FAILED_ATTEMPTS)
            .AddIdentityContextStores<TestIdentityContext>()
            .AddDefaultTokenProviders();
        services.AddIdentityRegisterServices();
        services.AddSign();

        _serviceProvider = services.BuildServiceProvider();
    }

    public TestIdentityContext CreateContext()
    {
        return _database.CreateContext();
    }

    // Каждое действие выполняется в собственной области служб, как отдельный запрос.
    public async Task<TResult> ExecuteAsync<TService, TResult>(Func<TService, Task<TResult>> action)
        where TService : notnull
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public void Dispose()
    {
        _serviceProvider.Dispose();
        _database.Dispose();
    }
}
