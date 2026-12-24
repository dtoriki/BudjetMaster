using Dtoriki.BudjetMaster.DataProtection.Data;
using Dtoriki.BudjetMaster.Identity.Data;
using Dtoriki.Hosting;
using Microsoft.EntityFrameworkCore;

namespace Dtoriki.BudjetMaster.Auth;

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

        BudjetMasterIdentityContext identityContext = serviceProvider.GetRequiredService<BudjetMasterIdentityContext>();

        await identityContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);

        BudjetMasterDataProtectionContext dataProtectionContext = serviceProvider.GetRequiredService<BudjetMasterDataProtectionContext>();

        await dataProtectionContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
    }
}
