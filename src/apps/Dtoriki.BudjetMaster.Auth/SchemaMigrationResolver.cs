using Dtoriki.BudjetMaster.Identity.Data;
using Dtoriki.Hosting;
using Microsoft.EntityFrameworkCore;

namespace Dtoriki.BudjetMaster.Auth;

/// <summary>
/// Применяет миграции схемы базы данных сервера авторизации перед стартом приложения.
/// </summary>
/// <remarks>
/// Контекст один, но резолвер вынесен в отдельный тип осознанно: при добавлении второй базы
/// точка расширения уже есть, и порядок применения миграций остаётся явным.
/// </remarks>
internal sealed class SchemaMigrationResolver : ISchemaMigrationResolver
{
    /// <inheritdoc/>
    public async Task MigrateSchemaAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        BudjetMasterIdentityContext identityContext = serviceProvider.GetRequiredService<BudjetMasterIdentityContext>();

        await identityContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
    }
}
