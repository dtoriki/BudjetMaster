using Dtoriki.Data.Core.Context;
using Janus.DataProtection.Data.FluentConfigurations;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Janus.DataProtection.Data;

/// <summary>
/// Контекст данных, в котором хранится набор ключей ASP.NET Core Data Protection.
/// </summary>
/// <remarks>
/// Таблица ключей и история миграций размещаются в схеме <see cref="SCHEMA_NAME"/>.
/// Другие данные в этом контексте не хранятся.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ObjectDisposedException"/>
/// <exception cref="DbUpdateException"/>
/// <exception cref="DbUpdateConcurrencyException"/>
/// <exception cref="OperationCanceledException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class JanusDataProtectionContext : EfContextBase, IDataProtectionKeyContext
{
    /// <summary>
    /// Имя схемы базы данных, в которой размещаются таблица ключей и история миграций контекста.
    /// </summary>
    public const string SCHEMA_NAME = "data_protection";

    /// <inheritdoc/>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusDataProtectionContext"/>.
    /// </summary>
    /// <param name="options">Параметры конфигурации контекста.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="options"/> равен <see langword="null"/>.</exception>
    public JanusDataProtectionContext(DbContextOptions<JanusDataProtectionContext> options)
        : base(options)
    {
    }

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        _ = modelBuilder.HasDefaultSchema(SCHEMA_NAME);
        _ = modelBuilder.ApplyConfiguration(new DataProtectionKeyConfiguration());
    }
}
