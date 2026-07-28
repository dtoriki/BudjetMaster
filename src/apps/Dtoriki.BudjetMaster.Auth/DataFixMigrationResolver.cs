using Dtoriki.BudjetMaster.Auth.Seed;
using Dtoriki.Hosting;

namespace Dtoriki.BudjetMaster.Auth;

/// <summary>
/// Выполняет подготовку данных после применения миграций схемы и до старта приложения.
/// </summary>
/// <remarks>
/// Регистрация клиентов и областей OpenIddict выполняется здесь, а не фоновой службой:
/// к моменту приёма первого запроса реестр клиентов уже должен быть актуален, иначе
/// первые обращения к эндпоинту авторизации получат отказ по неизвестному <c>client_id</c>.
/// </remarks>
internal sealed class DataFixMigrationResolver : IDataMigrationResolver
{
    /// <inheritdoc/>
    public Task MigrateDataAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        OpenIddictSeeder seeder = serviceProvider.GetRequiredService<OpenIddictSeeder>();

        return seeder.SeedAsync(serviceProvider, cancellationToken);
    }
}
