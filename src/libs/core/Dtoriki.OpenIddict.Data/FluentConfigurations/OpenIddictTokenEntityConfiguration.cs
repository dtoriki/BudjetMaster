using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.OpenIddict.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.OpenIddict.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация токена OpenIddict: таблица <c>openiddict_tokens</c>
/// и колонки в стиле lower_snake_case.
/// </summary>
/// <remarks>
/// Внешние ключи на приложение и авторизацию объявлены в модели OpenIddict как теневые свойства,
/// поэтому их колонки переименовываются через строковую перегрузку <c>Property</c>.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class OpenIddictTokenEntityConfiguration : EntityBaseConfiguration<OpenIddictTokenEntity>
{
    private const string APPLICATION_ID_SHADOW_PROPERTY = "ApplicationId";
    private const string AUTHORIZATION_ID_SHADOW_PROPERTY = "AuthorizationId";

    /// <summary>
    /// Инициализирует новый экземпляр конфигурации токена OpenIddict.
    /// </summary>
    public OpenIddictTokenEntityConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<OpenIddictTokenEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable(OpenIddictSchemaNames.TOKENS_TABLE);

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(OpenIddictTokenEntity._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(OpenIddictTokenEntity._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.ConcurrencyToken).HasColumnName("concurrency_token");
        builder.Property(e => e.CreationDate).HasColumnName("creation_date_utc");
        builder.Property(e => e.ExpirationDate).HasColumnName("expiration_date_utc");
        builder.Property(e => e.Payload).HasColumnName("payload");
        builder.Property(e => e.Properties).HasColumnName("properties");
        builder.Property(e => e.RedemptionDate).HasColumnName("redemption_date_utc");
        builder.Property(e => e.ReferenceId).HasColumnName("reference_id");
        builder.Property(e => e.Status).HasColumnName("status");
        builder.Property(e => e.Subject).HasColumnName("subject");
        builder.Property(e => e.Type).HasColumnName("type");

        builder.Property<Guid?>(APPLICATION_ID_SHADOW_PROPERTY).HasColumnName("application_id");
        builder.Property<Guid?>(AUTHORIZATION_ID_SHADOW_PROPERTY).HasColumnName("authorization_id");
    }
}
