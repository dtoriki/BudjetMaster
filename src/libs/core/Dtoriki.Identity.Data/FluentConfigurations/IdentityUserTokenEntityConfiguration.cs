using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.Identity.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация сущности токена пользователя Identity: таблица <c>identity_user_tokens</c>,
/// суррогатный первичный ключ, внешний ключ на пользователя и частичный уникальный индекс
/// по тройке пользователь + провайдер + имя среди неудалённых строк.
/// </summary>
/// <typeparam name="TToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа пользователя.</typeparam>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserTokenEntityConfiguration<TToken, TUser, TUserClaim, TRole, TRoleClaim, TLogin, TKey>
    : SoftDeletableEntityConfiguration<TToken, TKey>
    where TKey : IEquatable<TKey>
    where TToken : IdentityUserTokenEntity<TToken, TUser, TUserClaim, TRole, TRoleClaim, TLogin, TKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TLogin, TToken, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TLogin, TToken, TKey>
    where TLogin : IdentityUserLoginEntity<TLogin, TUser, TUserClaim, TRole, TRoleClaim, TToken, TKey>
{
    /// <summary>
    /// Инициализирует новый экземпляр конфигурации сущности токена пользователя.
    /// </summary>
    public IdentityUserTokenEntityConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<TToken> builder)
    {
        base.Configure(builder);

        builder.ToTable("identity_user_tokens");

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(IdentityUserTokenEntity<,,,,,,>._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(IdentityUserTokenEntity<,,,,,,>._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.DeletedAtUtc)
            .HasField(nameof(IdentityUserTokenEntity<,,,,,,>._deletedAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.RecoveredAtUtc)
            .HasField(nameof(IdentityUserTokenEntity<,,,,,,>._recoveredAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.IsDeleted)
            .HasField(nameof(IdentityUserTokenEntity<,,,,,,>._isDeletedInfrastructure))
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
            .Property(e => e.Name)
            .HasColumnName("name")
            .HasMaxLength(256)
            .IsRequired();

        builder
            .Property(e => e.Value)
            .HasColumnName("value")
            .HasMaxLength(2048);

        builder
            .HasOne(e => e.User)
            .WithMany(user => user.Tokens)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<TToken> builder)
    {
        base.ConfigureIndexes(builder);

        builder
            .HasIndex(e => e.UserId)
            .HasFilterWithNotDeleted();

        builder
            .HasIndex(e => new { e.UserId, e.LoginProvider, e.Name })
            .IsUnique()
            .HasFilterWithNotDeleted();
    }
}
