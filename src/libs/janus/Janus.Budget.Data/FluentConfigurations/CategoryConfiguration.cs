using Dtoriki.Data.Core.FluentConfigurations;
using Janus.Budget.Contracts;
using Janus.Budget.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Janus.Budget.Data.FluentConfigurations;

/// <summary>
/// Конфигурация таблицы категорий.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public sealed class CategoryConfiguration : EntityBaseImplConfiguration<CategoryEntity, Guid>
{
    private const string TABLE_NAME = "categories";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="CategoryConfiguration"/>.
    /// </summary>
    public CategoryConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<CategoryEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable(TABLE_NAME, table => table.HasCheckConstraint("CK_categories_kind", "kind in ('Income', 'Expense')"));

        builder.Property(category => category.Id).ValueGeneratedNever();
        builder.Property(category => category.UserId).HasColumnName("user_id");
        builder.Property(category => category.Kind)
            .HasColumnName("kind")
            .HasConversion<string>()
            .HasMaxLength(JanusBudgetContext.OPERATION_KIND_MAX_LENGTH);
        builder.Property(category => category.Name).HasColumnName("name").HasMaxLength(BudgetLimits.CATEGORY_NAME_MAX_LENGTH);
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<CategoryEntity> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.HasKey(category => category.Id);
        builder.HasIndex(category => new { category.UserId, category.Kind, category.Name }).IsUnique();
    }
}
