using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="PriceList"/>.
/// </summary>
public sealed class PriceListConfiguration : IEntityTypeConfiguration<PriceList>
{
    /// <summary>
    /// Configura la mappatura dell'entità PriceList sulla tabella "price_lists".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<PriceList> builder)
    {
        builder.ToTable("price_lists");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(p => p.Code)
            .IsUnique();

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.ValidFrom)
            .IsRequired();

        builder.Property(p => p.Notes)
            .HasMaxLength(500);

        builder.Property(p => p.IsActive)
            .IsRequired();

        builder.HasMany(p => p.Tables)
            .WithOne()
            .HasForeignKey(t => t.PriceListId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Tables)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.Surcharges)
            .WithOne()
            .HasForeignKey(s => s.PriceListId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Surcharges)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.ProductPrices)
            .WithOne()
            .HasForeignKey(pp => pp.PriceListId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.ProductPrices)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(p => p.Version)
            .IsConcurrencyToken();
    }
}
