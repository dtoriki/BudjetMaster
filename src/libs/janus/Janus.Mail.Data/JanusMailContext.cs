using Dtoriki.Data.Core.Context;
using Janus.Mail.Data.Entities;
using Janus.Mail.Data.FluentConfigurations;
using Microsoft.EntityFrameworkCore;

namespace Janus.Mail.Data;

/// <summary>
/// Контекст данных очереди писем Janus. Таблицы размещаются в схеме <see cref="SCHEMA_NAME"/>.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ObjectDisposedException"/>
/// <exception cref="DbUpdateException"/>
/// <exception cref="DbUpdateConcurrencyException"/>
/// <exception cref="OperationCanceledException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class JanusMailContext : EfContextBase
{
    /// <summary>
    /// Имя схемы базы данных, в которой размещаются очередь и история миграций контекста.
    /// </summary>
    public const string SCHEMA_NAME = "mail";

    /// <summary>
    /// Возвращает набор писем очереди.
    /// </summary>
    public DbSet<QueuedLetterEntity> Letters => Set<QueuedLetterEntity>();

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusMailContext"/>.
    /// </summary>
    /// <param name="options">Параметры конфигурации контекста.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="options"/> равен <see langword="null"/>.</exception>
    public JanusMailContext(DbContextOptions<JanusMailContext> options)
        : base(options)
    {
    }

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        _ = modelBuilder.HasDefaultSchema(SCHEMA_NAME);
        _ = modelBuilder.ApplyConfiguration(new QueuedLetterConfiguration());
    }
}
