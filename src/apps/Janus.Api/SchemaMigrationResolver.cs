using Dtoriki.Hosting;
using Janus.Budget.Data;
using Microsoft.EntityFrameworkCore;

namespace Janus.Api;

/// <summary>
/// Применяет миграции схемы бюджета перед стартом приложения.
/// </summary>
internal sealed class SchemaMigrationResolver : ISchemaMigrationResolver
{
    /// <inheritdoc/>
    public async Task MigrateSchemaAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        JanusBudgetContext context = serviceProvider.GetRequiredService<JanusBudgetContext>();

        await context.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
    }
}
