using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.OpenIddict.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.OpenIddict.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация клиентского приложения OpenIddict: таблица <c>openiddict_applications</c>
/// и колонки в стиле lower_snake_case.
/// </summary>
/// <remarks>
/// Конфигурация только переименовывает таблицу и колонки. Ключи, связи, индексы, ограничения длины
/// и маркер параллелизма задаёт сам OpenIddict в методе <c>UseOpenIddict</c>, поэтому дублировать
/// их здесь не нужно: повторная настройка расходилась бы с моделью хранилища при обновлении пакета.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class OpenIddictApplicationEntityConfiguration : EntityBaseConfiguration<OpenIddictApplicationEntity>
{
    /// <summary>
    /// Инициализирует новый экземпляр конфигурации клиентского приложения OpenIddict.
    /// </summary>
    public OpenIddictApplicationEntityConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<OpenIddictApplicationEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable(OpenIddictSchemaNames.APPLICATIONS_TABLE);

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(OpenIddictApplicationEntity._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(OpenIddictApplicationEntity._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.ApplicationType).HasColumnName("application_type");
        builder.Property(e => e.ClientId).HasColumnName("client_id");
        builder.Property(e => e.ClientSecret).HasColumnName("client_secret");
        builder.Property(e => e.ClientType).HasColumnName("client_type");
        builder.Property(e => e.ConcurrencyToken).HasColumnName("concurrency_token");
        builder.Property(e => e.ConsentType).HasColumnName("consent_type");
        builder.Property(e => e.DisplayName).HasColumnName("display_name");
        builder.Property(e => e.DisplayNames).HasColumnName("display_names");
        builder.Property(e => e.JsonWebKeySet).HasColumnName("json_web_key_set");
        builder.Property(e => e.Permissions).HasColumnName("permissions");
        builder.Property(e => e.PostLogoutRedirectUris).HasColumnName("post_logout_redirect_uris");
        builder.Property(e => e.Properties).HasColumnName("properties");
        builder.Property(e => e.RedirectUris).HasColumnName("redirect_uris");
        builder.Property(e => e.Requirements).HasColumnName("requirements");
        builder.Property(e => e.Settings).HasColumnName("settings");
    }
}
