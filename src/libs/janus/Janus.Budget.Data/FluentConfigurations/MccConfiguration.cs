using Janus.Budget.Contracts;
using Janus.Budget.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Janus.Budget.Data.FluentConfigurations;

/// <summary>
/// Конфигурация таблицы справочника MCC и его записи.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public sealed class MccConfiguration : IEntityTypeConfiguration<MccEntity>
{
    private const string TABLE_NAME = "mccs";
    private const int NAME_MAX_LENGTH = 80;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="MccConfiguration"/>.
    /// </summary>
    public MccConfiguration()
    {
    }

    /// <summary>
    /// Задаёт таблицу, столбцы и записи справочника.
    /// </summary>
    /// <param name="builder">Построитель сущности.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="builder"/> равен <see langword="null"/>.</exception>
    public void Configure(EntityTypeBuilder<MccEntity> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable(TABLE_NAME);
        builder.HasKey(mcc => mcc.Code);
        builder.Property(mcc => mcc.Code).HasColumnName("code").HasMaxLength(MccCode.LENGTH);
        builder.Property(mcc => mcc.Name).HasColumnName("name").HasMaxLength(NAME_MAX_LENGTH);
        builder.Property(mcc => mcc.EnglishName).HasColumnName("english_name").HasMaxLength(NAME_MAX_LENGTH);
        builder.HasData(MccDirectory.Create());
    }
}
