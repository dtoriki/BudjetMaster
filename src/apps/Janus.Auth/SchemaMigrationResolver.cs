using Dtoriki.Hosting;
using Janus.DataProtection.Data;
using Janus.Identity.Data;
using Janus.Mail.Data;
using Microsoft.EntityFrameworkCore;

namespace Janus.Auth;

/// <summary>
/// Применяет миграции схемы базы данных сервера авторизации перед стартом приложения.
/// </summary>
/// <remarks>
/// Контексты работают с одной базой, но с разными схемами и независимой историей миграций.
/// Ключи защиты данных нужны уже при старте хоста, поэтому их схема создаётся до его запуска.
/// </remarks>
internal sealed class SchemaMigrationResolver : ISchemaMigrationResolver
{
    /// <inheritdoc/>
    public async Task MigrateSchemaAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        JanusIdentityContext identityContext = serviceProvider.GetRequiredService<JanusIdentityContext>();

        await identityContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);

        JanusDataProtectionContext dataProtectionContext = serviceProvider.GetRequiredService<JanusDataProtectionContext>();

        await dataProtectionContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);

        JanusMailContext mailContext = serviceProvider.GetRequiredService<JanusMailContext>();

        await mailContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
    }
}
