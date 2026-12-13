using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="TradeProduct"/>.
/// </summary>
public sealed class TradeProductConfiguration : IEntityTypeConfiguration<TradeProduct>
{
    /// <summary>Configura la mappatura dell'entità TradeProduct.</summary>
    public void Configure(EntityTypeBuilder<TradeProduct> builder)
    {
        builder.ToTable("trade_products");

        builder.HasKey(tp => tp.Id);

        builder.Property(tp => tp.Code)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(tp => tp.Code)
            .IsUnique();

        builder.Property(tp => tp.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(tp => tp.Unit)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(tp => tp.PurchaseCost)
            .HasPrecision(18, 4);

        builder.Property(tp => tp.SalePrice)
            .HasPrecision(18, 4);

        builder.Property(tp => tp.Notes)
            .HasMaxLength(500);

        builder.Property(tp => tp.IsActive)
            .IsRequired();

        builder.Property(tp => tp.Version)
            .IsConcurrencyToken();
    }
}
