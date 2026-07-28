using Dtoriki.Data.Core.Entities;
using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.FluentConfigurations;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dtoriki.Identity.Data.FluentConfigurations;

/// <summary>
/// Fluent-конфигурация сущности связи пользователь ↔ роль: таблица <c>identity_user_roles</c>,
/// суррогатный первичный ключ и частичный уникальный индекс по паре пользователь + роль среди неудалённых строк.
/// </summary>
/// <typeparam name="TUserRole">Тип сущности связи пользователь ↔ роль.</typeparam>
/// <typeparam name="TRelKey">Тип ключа связываемых сущностей (пользователя и роли).</typeparam>
/// <typeparam name="TUserRoleKey">Тип суррогатного ключа связи.</typeparam>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserRoleEntityConfiguration<TUserRole, TRelKey, TUserRoleKey>
    : SoftDeletableEntityConfiguration<TUserRole, TUserRoleKey>
    where TUserRoleKey : IEquatable<TUserRoleKey>
    where TRelKey : IEquatable<TRelKey>
    where TUserRole : IdentityUserRoleEntity<TRelKey, TUserRoleKey>, IEntity<TUserRoleKey>, ISoftDeletableEntity<TUserRoleKey>
{
    /// <summary>
    /// Инициализирует новый экземпляр конфигурации сущности связи пользователь ↔ роль.
    /// </summary>
    public IdentityUserRoleEntityConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<TUserRole> builder)
    {
        base.Configure(builder);

        builder.ToTable("identity_user_roles");

        builder
            .Property(e => e.CreatedAtUtc)
            .HasField(nameof(IdentityUserRoleEntity<,>._createdAtUtcInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.LastUpdatedAtUtc)
            .HasField(nameof(IdentityUserRoleEntity<,>._lastUpdatedAtInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.DeletedAtUtc)
            .HasField(nameof(IdentityUserRoleEntity<,>._deletedAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.RecoveredAtUtc)
            .HasField(nameof(IdentityUserRoleEntity<,>._recoveredAtUtc))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.IsDeleted)
            .HasField(nameof(IdentityUserRoleEntity<,>._isDeletedInfrastructure))
            .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction);

        builder
            .Property(e => e.RoleId)
            .HasColumnName("role_id");

        builder
            .Property(e => e.UserId)
            .HasColumnName("user_id");
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<TUserRole> builder)
    {
        base.ConfigureIndexes(builder);

        builder
            .HasIndex(e => e.RoleId)
            .HasFilterWithNotDeleted();

        builder
            .HasIndex(e => e.UserId)
            .HasFilterWithNotDeleted();

        builder
            .HasIndex(e => new { e.UserId, e.RoleId })
            .IsUnique()
            .HasFilterWithNotDeleted();
    }
}
