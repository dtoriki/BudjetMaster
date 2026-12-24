using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.Identity.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация сущности пользователя Identity: таблица <c>identity_users</c>,
/// колонки в стиле lower_snake_case, связи с ролями, клеймами, логинами и токенами,
/// частичные уникальные индексы по нормализованным имени и адресу электронной почты.
/// </summary>
/// <typeparam name="TUserSelf">Тип сущности пользователя.</typeparam>
/// <typeparam name="TUserRole">Тип сущности связи пользователь ↔ роль.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа пользователя.</typeparam>
/// <typeparam name="TUserRoleKey">Тип суррогатного ключа связи пользователь ↔ роль.</typeparam>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserEntityConfiguration<TUserSelf, TUserRole, TUserClaim, TRole, TRoleClaim, TLogin, TToken, TKey, TUserRoleKey>
    : SoftDeletableEntityConfiguration<TUserSelf, TKey>
    where TKey : IEquatable<TKey>
    where TUserRoleKey : IEquatable<TUserRoleKey>
    where TUserSelf : IdentityUserEntity<TUserSelf, TUserClaim, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUserSelf, TUserClaim, TLogin, TToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUserSelf, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TLogin : IdentityUserLoginEntity<TLogin, TUserSelf, TUserClaim, TRole, TRoleClaim, TToken, TKey>
    where TToken : IdentityUserTokenEntity<TToken, TUserSelf, TUserClaim, TRole, TRoleClaim, TLogin, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUserSelf, TUserClaim, TLogin, TToken, TKey>
    where TUserRole : IdentityUserRoleEntity<TKey, TUserRoleKey>
{
    private readonly IdentityUserRoleEntityConfiguration<TUserRole, TKey, TUserRoleKey> _userRoleRelationBuilder;

    /// <summary>
    /// Инициализирует новый экземпляр конфигурации сущности пользователя.
    /// </summary>
    /// <param name="userRoleRelationBuilder">Конфигурация сущности связи пользователь ↔ роль.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="userRoleRelationBuilder"/> равен <see langword="null"/>.</exception>
    public IdentityUserEntityConfiguration(IdentityUserRoleEntityConfiguration<TUserRole, TKey, TUserRoleKey> userRoleRelationBuilder) : base()
    {
        ArgumentNullException.ThrowIfNull(userRoleRelationBuilder);

        _userRoleRelationBuilder = userRoleRelationBuilder;
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<TUserSelf> builder)
    {
        base.Configure(builder);

        builder.ToTable("identity_users");

        // Аудитные временные метки переносятся через инфраструктурные поля, минуя доменные сеттеры.
        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(IdentityUserEntity<,,,,,,>._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(IdentityUserEntity<,,,,,,>._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.DeletedAtUtc)
            .HasField(nameof(IdentityUserEntity<,,,,,,>._deletedAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.RecoveredAtUtc)
            .HasField(nameof(IdentityUserEntity<,,,,,,>._recoveredAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.IsDeleted)
            .HasField(nameof(IdentityUserEntity<,,,,,,>._isDeletedInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.UserName)
            .HasColumnName("user_name")
            .HasMaxLength(256);

        builder
            .Property(e => e.NormalizedUserName)
            .HasColumnName("normalized_user_name")
            .HasMaxLength(256);

        builder
            .Property(e => e.Email)
            .HasColumnName("email")
            .HasMaxLength(256);

        builder
            .Property(e => e.NormalizedEmail)
            .HasColumnName("normalized_email")
            .HasMaxLength(256);

        builder
            .Property(e => e.EmailConfirmed)
            .HasColumnName("email_confirmed");

        builder
            .Property(e => e.PasswordHash)
            .HasColumnName("password_hash");

        builder
            .Property(e => e.SecurityStamp)
            .HasColumnName("security_stamp");

        builder
            .Property(e => e.ConcurrencyStamp)
            .HasColumnName("concurrency_stamp")
            .IsConcurrencyToken();

        builder
            .Property(e => e.PhoneNumber)
            .HasColumnName("phone_number")
            .HasMaxLength(32);

        builder
            .Property(e => e.PhoneNumberConfirmed)
            .HasColumnName("phone_number_confirmed");

        builder
            .Property(e => e.TwoFactorEnabled)
            .HasColumnName("two_factor_enabled");

        builder
            .Property(e => e.LockoutEnd)
            .HasColumnName("lockout_end_utc");

        builder
            .Property(e => e.LockoutEnabled)
            .HasColumnName("lockout_enabled");

        builder
            .Property(e => e.AccessFailedCount)
            .HasColumnName("access_failed_count");

        builder
            .HasMany(user => user.Roles)
            .WithMany(role => role.Users)
            .UsingEntity<TUserRole>(
                rel => rel.HasOne<TRole>().WithMany().HasForeignKey(userRole => userRole.RoleId).OnDelete(DeleteBehavior.Cascade),
                rel => rel.HasOne<TUserSelf>().WithMany().HasForeignKey(userRole => userRole.UserId).OnDelete(DeleteBehavior.Cascade),
                _userRoleRelationBuilder.Configure);

        builder
            .HasMany(user => user.Claims)
            .WithOne(claim => claim.User)
            .HasForeignKey(claim => claim.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder
            .HasMany(user => user.Tokens)
            .WithOne(token => token.User)
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder
            .HasMany(user => user.Logins)
            .WithOne(login => login.User)
            .HasForeignKey(login => login.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<TUserSelf> builder)
    {
        base.ConfigureIndexes(builder);

        builder
            .HasIndex(e => e.NormalizedUserName)
            .IsUnique()
            .HasFilterWithNotDeleted("normalized_user_name IS NOT NULL");

        builder
            .HasIndex(e => e.NormalizedEmail)
            .IsUnique()
            .HasFilterWithNotDeleted("normalized_email IS NOT NULL");
    }
}
