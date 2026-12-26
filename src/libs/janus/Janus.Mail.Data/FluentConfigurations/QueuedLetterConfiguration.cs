using Dtoriki.Data.Core.FluentConfigurations;
using Janus.Mail.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Janus.Mail.Data.FluentConfigurations;

/// <summary>
/// Задаёт таблицу, столбцы и индекс очереди писем.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class QueuedLetterConfiguration : EntityBaseImplConfiguration<QueuedLetterEntity, Guid>
{
    private const string TABLE_NAME = "queued_letters";
    private const string PENDING_FILTER = "status = 'Pending'";
    private const int STATUS_MAX_LENGTH = 16;

    /// <summary>
    /// Наибольшая длина причины неудачи.
    /// </summary>
    public const int ERROR_MAX_LENGTH = 256;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="QueuedLetterConfiguration"/>.
    /// </summary>
    public QueuedLetterConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="builder"/> равен <see langword="null"/>.</exception>
    public override void Configure(EntityTypeBuilder<QueuedLetterEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable(TABLE_NAME);

        builder.Property(letter => letter.Id).ValueGeneratedNever();
        builder.Property(letter => letter.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(STATUS_MAX_LENGTH);
        builder.Property(letter => letter.Payload).HasColumnName("payload");
        builder.Property(letter => letter.Attempts).HasColumnName("attempts");
        builder.Property(letter => letter.NextAttemptAtUtc).HasColumnName("next_attempt_at_utc");
        builder.Property(letter => letter.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Property(letter => letter.CompletedAtUtc).HasColumnName("completed_at_utc");
        builder.Property(letter => letter.LastError).HasColumnName("last_error").HasMaxLength(ERROR_MAX_LENGTH);
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<QueuedLetterEntity> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.HasKey(letter => letter.Id);

        // Очередь опрашивается постоянно, поэтому индекс содержит только письма, которые ещё ждут отправки.
        builder.HasIndex(letter => letter.NextAttemptAtUtc).HasFilter(PENDING_FILTER);
    }
}
