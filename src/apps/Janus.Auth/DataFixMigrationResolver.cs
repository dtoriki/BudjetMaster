using Dtoriki.Hosting;
using Janus.Auth.Seed;

namespace Janus.Auth;

/// <summary>
/// Выполняет подготовку данных после применения миграций схемы и до старта приложения.
/// </summary>
/// <remarks>
/// Регистрация клиентов и областей OpenIddict выполняется здесь, а не фоновой службой:
/// к моменту приёма первого запроса реестр клиентов уже должен быть актуален, иначе
/// первые обращения к эндпоинту авторизации получат отказ по неизвестному <c>client_id</c>.
/// Первый администратор тоже создаётся до приёма запросов, пока его имя нельзя занять через форму регистрации.
/// </remarks>
internal sealed class DataFixMigrationResolver : IDataMigrationResolver
{
    /// <inheritdoc/>
    public async Task MigrateDataAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        await serviceProvider
            .GetRequiredService<OpenIddictSeeder>()
            .SeedAsync(serviceProvider, cancellationToken)
            .ConfigureAwait(false);

        await serviceProvider
            .GetRequiredService<AdministratorSeeder>()
            .SeedAsync(serviceProvider, cancellationToken)
            .ConfigureAwait(false);
    }
}
