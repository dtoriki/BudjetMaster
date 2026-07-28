using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.OpenIddict.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.OpenIddict.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация авторизации OpenIddict: таблица <c>openiddict_authorizations</c>
/// и колонки в стиле lower_snake_case.
/// </summary>
/// <remarks>
/// Внешний ключ на приложение объявлен в модели OpenIddict как теневое свойство: у сущности
/// есть навигация <c>Application</c>, но нет CLR-свойства <c>ApplicationId</c>. Поэтому колонка
/// переименовывается через строковую перегрузку <c>Property</c>.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class OpenIddictAuthorizationEntityConfiguration : EntityBaseConfiguration<OpenIddictAuthorizationEntity>
{
    private const string APPLICATION_ID_SHADOW_PROPERTY = "ApplicationId";

    /// <summary>
    /// Инициализирует новый экземпляр конфигурации авторизации OpenIddict.
    /// </summary>
    public OpenIddictAuthorizationEntityConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<OpenIddictAuthorizationEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable(OpenIddictSchemaNames.AUTHORIZATIONS_TABLE);

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(OpenIddictAuthorizationEntity._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(OpenIddictAuthorizationEntity._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.ConcurrencyToken).HasColumnName("concurrency_token");
        builder.Property(e => e.CreationDate).HasColumnName("creation_date_utc");
        builder.Property(e => e.Properties).HasColumnName("properties");
        builder.Property(e => e.Scopes).HasColumnName("scopes");
        builder.Property(e => e.Status).HasColumnName("status");
        builder.Property(e => e.Subject).HasColumnName("subject");
        builder.Property(e => e.Type).HasColumnName("type");

        builder.Property<Guid?>(APPLICATION_ID_SHADOW_PROPERTY).HasColumnName("application_id");
    }
}
