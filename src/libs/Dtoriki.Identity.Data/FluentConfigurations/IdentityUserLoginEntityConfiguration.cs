using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.Identity.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация сущности внешнего логина Identity: таблица <c>identity_user_logins</c>,
/// суррогатный первичный ключ, внешний ключ на пользователя и частичный уникальный индекс
/// по паре провайдер + ключ провайдера среди неудалённых строк.
/// </summary>
/// <typeparam name="TLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа пользователя.</typeparam>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserLoginEntityConfiguration<TLogin, TUser, TUserClaim, TRole, TRoleClaim, TToken, TKey>
    : SoftDeletableEntityConfiguration<TLogin, TKey>
    where TKey : IEquatable<TKey>
    where TLogin : IdentityUserLoginEntity<TLogin, TUser, TUserClaim, TRole, TRoleClaim, TToken, TKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TLogin, TToken, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TLogin, TToken, TKey>
    where TToken : IdentityUserTokenEntity<TToken, TUser, TUserClaim, TRole, TRoleClaim, TLogin, TKey>
{
    /// <summary>
    /// Инициализирует новый экземпляр конфигурации сущности внешнего логина.
    /// </summary>
    public IdentityUserLoginEntityConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<TLogin> builder)
    {
        base.Configure(builder);

        builder.ToTable("identity_user_logins");

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(IdentityUserLoginEntity<,,,,,,>._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(IdentityUserLoginEntity<,,,,,,>._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.DeletedAtUtc)
            .HasField(nameof(IdentityUserLoginEntity<,,,,,,>._deletedAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.RecoveredAtUtc)
            .HasField(nameof(IdentityUserLoginEntity<,,,,,,>._recoveredAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.IsDeleted)
            .HasField(nameof(IdentityUserLoginEntity<,,,,,,>._isDeletedInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder
            .Property(e => e.LoginProvider)
            .HasColumnName("login_provider")
            .HasMaxLength(128)
            .IsRequired();

        builder
            .Property(e => e.ProviderKey)
            .HasColumnName("provider_key")
            .HasMaxLength(256)
            .IsRequired();

        builder
            .Property(e => e.ProviderDisplayName)
            .HasColumnName("provider_display_name")
            .HasMaxLength(256);

        builder
            .HasOne(e => e.User)
            .WithMany(user => user.Logins)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<TLogin> builder)
    {
        base.ConfigureIndexes(builder);

        builder
            .HasIndex(e => e.UserId)
            .HasFilterWithNotDeleted();

        builder
            .HasIndex(e => new { e.LoginProvider, e.ProviderKey })
            .IsUnique()
            .HasFilterWithNotDeleted();
    }
}
