using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="TradeProductCategory"/>.
/// </summary>
public sealed class TradeProductCategoryConfiguration : IEntityTypeConfiguration<TradeProductCategory>
{
    /// <summary>Configura la mappatura dell'entità TradeProductCategory.</summary>
    public void Configure(EntityTypeBuilder<TradeProductCategory> builder)
    {
        builder.ToTable("trade_product_categories");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(60);

        builder.HasIndex(c => c.Name)
            .IsUnique();

        builder.Property(c => c.SortOrder)
            .IsRequired();

        builder.Property(c => c.ShowsDoorFields)
            .IsRequired();

        builder.Property(c => c.Version)
            .IsConcurrencyToken();
    }
}
