using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="PriceTable"/>.
/// </summary>
public sealed class PriceTableConfiguration : IEntityTypeConfiguration<PriceTable>
{
    /// <summary>
    /// Configura la mappatura dell'entità PriceTable sulla tabella "price_tables".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<PriceTable> builder)
    {
        builder.ToTable("price_tables");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Mode)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(t => t.PricePerSquareMeter)
            .HasPrecision(18, 2);

        builder.Property(t => t.MinimumSquareMeters)
            .HasPrecision(18, 4);

        builder.HasOne<OpeningType>()
            .WithMany()
            .HasForeignKey(t => t.OpeningTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProfileSystem>()
            .WithMany()
            .HasForeignKey(t => t.SystemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => new { t.PriceListId, t.OpeningTypeId, t.SystemId })
            .IsUnique();

        builder.HasMany(t => t.Cells)
            .WithOne()
            .HasForeignKey(c => c.PriceTableId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(t => t.Cells)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(t => t.Version)
            .IsConcurrencyToken();
    }
}
