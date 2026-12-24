using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.BudjetMaster.DataProtection.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация ключа защиты данных: таблица <c>data_protection_keys</c>
/// и колонки в стиле lower_snake_case.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public sealed class DataProtectionKeyConfiguration : IEntityTypeConfiguration<DataProtectionKey>
{
    private const string TABLE_NAME = "data_protection_keys";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="DataProtectionKeyConfiguration"/>.
    /// </summary>
    public DataProtectionKeyConfiguration()
    {
    }

    /// <summary>
    /// Настраивает таблицу и колонки ключа защиты данных.
    /// </summary>
    /// <param name="builder">Построитель конфигурации сущности.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="builder"/> равен <see langword="null"/>.</exception>
    public void Configure(EntityTypeBuilder<DataProtectionKey> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable(TABLE_NAME);

        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.FriendlyName).HasColumnName("friendly_name");
        builder.Property(e => e.Xml).HasColumnName("xml");
    }
}
