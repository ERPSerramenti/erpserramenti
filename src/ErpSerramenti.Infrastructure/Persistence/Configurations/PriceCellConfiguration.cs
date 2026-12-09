using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="PriceCell"/>.
/// </summary>
public sealed class PriceCellConfiguration : IEntityTypeConfiguration<PriceCell>
{
    /// <summary>
    /// Configura la mappatura dell'entità PriceCell sulla tabella "price_cells".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<PriceCell> builder)
    {
        builder.ToTable("price_cells");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.WidthMm)
            .IsRequired();

        builder.Property(c => c.HeightMm)
            .IsRequired();

        builder.Property(c => c.Price)
            .HasPrecision(18, 2);

        builder.HasIndex(c => new { c.PriceTableId, c.WidthMm, c.HeightMm })
            .IsUnique();

        builder.Property(c => c.Version)
            .IsConcurrencyToken();
    }
}
