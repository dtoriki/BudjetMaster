using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.OpenIddict.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.OpenIddict.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация области OpenIddict: таблица <c>openiddict_scopes</c>
/// и колонки в стиле lower_snake_case.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class OpenIddictScopeEntityConfiguration : EntityBaseConfiguration<OpenIddictScopeEntity>
{
    /// <summary>
    /// Инициализирует новый экземпляр конфигурации области OpenIddict.
    /// </summary>
    public OpenIddictScopeEntityConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<OpenIddictScopeEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable(OpenIddictSchemaNames.SCOPES_TABLE);

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(OpenIddictScopeEntity._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(OpenIddictScopeEntity._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.ConcurrencyToken).HasColumnName("concurrency_token");
        builder.Property(e => e.Description).HasColumnName("description");
        builder.Property(e => e.Descriptions).HasColumnName("descriptions");
        builder.Property(e => e.DisplayName).HasColumnName("display_name");
        builder.Property(e => e.DisplayNames).HasColumnName("display_names");
        builder.Property(e => e.Name).HasColumnName("name");
        builder.Property(e => e.Properties).HasColumnName("properties");
        builder.Property(e => e.Resources).HasColumnName("resources");
    }
}
