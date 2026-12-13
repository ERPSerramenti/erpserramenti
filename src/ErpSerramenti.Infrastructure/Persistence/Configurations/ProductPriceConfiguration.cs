using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="ProductPrice"/>.
/// </summary>
public sealed class ProductPriceConfiguration : IEntityTypeConfiguration<ProductPrice>
{
    /// <summary>Configura la mappatura dell'entità ProductPrice.</summary>
    public void Configure(EntityTypeBuilder<ProductPrice> builder)
    {
        builder.ToTable("product_prices");

        builder.HasKey(pp => pp.Id);

        builder.Property(pp => pp.Price)
            .HasPrecision(18, 4);

        builder.HasIndex(pp => new { pp.PriceListId, pp.TradeProductId })
            .IsUnique();

        builder.HasOne<TradeProduct>()
            .WithMany()
            .HasForeignKey(pp => pp.TradeProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(pp => pp.Version)
            .IsConcurrencyToken();
    }
}
