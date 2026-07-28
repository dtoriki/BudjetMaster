using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.Identity.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация сущности роли Identity: таблица <c>identity_roles</c>,
/// колонки в стиле lower_snake_case, связь многие-ко-многим с пользователями,
/// частичный уникальный индекс по нормализованному имени роли.
/// </summary>
/// <typeparam name="TRoleSelf">Тип сущности роли.</typeparam>
/// <typeparam name="TUserRole">Тип сущности связи пользователь ↔ роль.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа роли.</typeparam>
/// <typeparam name="TUserRoleKey">Тип суррогатного ключа связи пользователь ↔ роль.</typeparam>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityRoleEntityConfiguration<TRoleSelf, TUserRole, TRoleClaim, TUser, TUserClaim, TLogin, TToken, TKey, TUserRoleKey>
    : SoftDeletableEntityConfiguration<TRoleSelf, TKey>
    where TKey : IEquatable<TKey>
    where TUserRoleKey : IEquatable<TUserRoleKey>
    where TRoleSelf : IdentityRoleEntity<TRoleSelf, TRoleClaim, TUser, TUserClaim, TLogin, TToken, TKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRoleSelf, TRoleClaim, TLogin, TToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRoleSelf, TRoleClaim, TLogin, TToken, TKey>
    where TLogin : IdentityUserLoginEntity<TLogin, TUser, TUserClaim, TRoleSelf, TRoleClaim, TToken, TKey>
    where TToken : IdentityUserTokenEntity<TToken, TUser, TUserClaim, TRoleSelf, TRoleClaim, TLogin, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRoleSelf, TUser, TUserClaim, TLogin, TToken, TKey>
    where TUserRole : IdentityUserRoleEntity<TKey, TUserRoleKey>
{
    private readonly IdentityUserRoleEntityConfiguration<TUserRole, TKey, TUserRoleKey> _userRoleRelationBuilder;

    /// <summary>
    /// Инициализирует новый экземпляр конфигурации сущности роли.
    /// </summary>
    /// <param name="userRoleRelationBuilder">Конфигурация сущности связи пользователь ↔ роль.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="userRoleRelationBuilder"/> равен <see langword="null"/>.</exception>
    public IdentityRoleEntityConfiguration(IdentityUserRoleEntityConfiguration<TUserRole, TKey, TUserRoleKey> userRoleRelationBuilder) : base()
    {
        ArgumentNullException.ThrowIfNull(userRoleRelationBuilder);

        _userRoleRelationBuilder = userRoleRelationBuilder;
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<TRoleSelf> builder)
    {
        base.Configure(builder);

        builder.ToTable("identity_roles");

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(IdentityRoleEntity<,,,,,,>._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(IdentityRoleEntity<,,,,,,>._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.DeletedAtUtc)
            .HasField(nameof(IdentityRoleEntity<,,,,,,>._deletedAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.RecoveredAtUtc)
            .HasField(nameof(IdentityRoleEntity<,,,,,,>._recoveredAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.IsDeleted)
            .HasField(nameof(IdentityRoleEntity<,,,,,,>._isDeletedInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.Name)
            .HasColumnName("name")
            .HasMaxLength(256);

        builder
            .Property(e => e.NormalizedName)
            .HasColumnName("normalized_name")
            .HasMaxLength(256);

        builder
            .Property(e => e.ConcurrencyStamp)
            .HasColumnName("concurrency_stamp")
            .IsConcurrencyToken();

        builder
            .HasMany(role => role.Claims)
            .WithOne(claim => claim.Role)
            .HasForeignKey(claim => claim.RoleId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder
            .HasMany(role => role.Users)
            .WithMany(user => user.Roles)
            .UsingEntity<TUserRole>(
                rel => rel.HasOne<TUser>().WithMany().HasForeignKey(userRole => userRole.UserId).OnDelete(DeleteBehavior.Cascade),
                rel => rel.HasOne<TRoleSelf>().WithMany().HasForeignKey(userRole => userRole.RoleId).OnDelete(DeleteBehavior.Cascade),
                _userRoleRelationBuilder.Configure);
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<TRoleSelf> builder)
    {
        base.ConfigureIndexes(builder);

        builder
            .HasIndex(e => e.NormalizedName)
            .IsUnique()
            .HasFilterWithNotDeleted("normalized_name IS NOT NULL");
    }
}
