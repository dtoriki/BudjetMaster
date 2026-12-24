using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.Identity.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация сущности клейма роли Identity: таблица <c>identity_role_claims</c>,
/// внешний ключ на роль и частичные индексы среди неудалённых строк.
/// </summary>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа роли.</typeparam>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityRoleClaimEntityConfiguration<TRoleClaim, TRole, TUser, TUserClaim, TLogin, TToken, TKey>
    : SoftDeletableEntityConfiguration<TRoleClaim, int>
    where TKey : IEquatable<TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TLogin, TToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TLogin, TToken, TKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TLogin : IdentityUserLoginEntity<TLogin, TUser, TUserClaim, TRole, TRoleClaim, TToken, TKey>
    where TToken : IdentityUserTokenEntity<TToken, TUser, TUserClaim, TRole, TRoleClaim, TLogin, TKey>
{
    /// <summary>
    /// Инициализирует новый экземпляр конфигурации сущности клейма роли.
    /// </summary>
    public IdentityRoleClaimEntityConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<TRoleClaim> builder)
    {
        base.Configure(builder);

        builder.ToTable("identity_role_claims");

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(IdentityRoleClaimEntity<,,,,,,>._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(IdentityRoleClaimEntity<,,,,,,>._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.DeletedAtUtc)
            .HasField(nameof(IdentityRoleClaimEntity<,,,,,,>._deletedAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.RecoveredAtUtc)
            .HasField(nameof(IdentityRoleClaimEntity<,,,,,,>._recoveredAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.IsDeleted)
            .HasField(nameof(IdentityRoleClaimEntity<,,,,,,>._isDeletedInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.RoleId)
            .HasColumnName("role_id")
            .IsRequired();

        builder
            .Property(e => e.ClaimType)
            .HasColumnName("claim_type")
            .HasMaxLength(256);

        builder
            .Property(e => e.ClaimValue)
            .HasColumnName("claim_value")
            .HasMaxLength(2048);

        builder
            .HasOne(e => e.Role)
            .WithMany(role => role.Claims)
            .HasForeignKey(e => e.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<TRoleClaim> builder)
    {
        base.ConfigureIndexes(builder);

        builder
            .HasIndex(e => e.RoleId)
            .HasFilterWithNotDeleted();

        builder
            .HasIndex(e => new { e.RoleId, e.ClaimType })
            .HasFilterWithNotDeleted();
    }
}
