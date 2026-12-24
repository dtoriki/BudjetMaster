using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.Identity.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация сущности пользовательского клейма Identity: таблица <c>identity_user_claims</c>,
/// внешний ключ на пользователя и частичные индексы среди неудалённых строк.
/// </summary>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа пользователя.</typeparam>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserClaimEntityConfiguration<TUserClaim, TUser, TRole, TRoleClaim, TLogin, TToken, TKey>
    : SoftDeletableEntityConfiguration<TUserClaim, int>
    where TKey : IEquatable<TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TLogin, TToken, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TLogin, TToken, TKey>
    where TLogin : IdentityUserLoginEntity<TLogin, TUser, TUserClaim, TRole, TRoleClaim, TToken, TKey>
    where TToken : IdentityUserTokenEntity<TToken, TUser, TUserClaim, TRole, TRoleClaim, TLogin, TKey>
{
    /// <summary>
    /// Инициализирует новый экземпляр конфигурации сущности пользовательского клейма.
    /// </summary>
    public IdentityUserClaimEntityConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<TUserClaim> builder)
    {
        base.Configure(builder);

        builder.ToTable("identity_user_claims");

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(IdentityUserClaimEntity<,,,,,,>._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(IdentityUserClaimEntity<,,,,,,>._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.DeletedAtUtc)
            .HasField(nameof(IdentityUserClaimEntity<,,,,,,>._deletedAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.RecoveredAtUtc)
            .HasField(nameof(IdentityUserClaimEntity<,,,,,,>._recoveredAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.IsDeleted)
            .HasField(nameof(IdentityUserClaimEntity<,,,,,,>._isDeletedInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.UserId)
            .HasColumnName("user_id")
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
            .HasOne(e => e.User)
            .WithMany(user => user.Claims)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<TUserClaim> builder)
    {
        base.ConfigureIndexes(builder);

        builder
            .HasIndex(e => e.UserId)
            .HasFilterWithNotDeleted();

        builder
            .HasIndex(e => new { e.UserId, e.ClaimType })
            .HasFilterWithNotDeleted();
    }
}
