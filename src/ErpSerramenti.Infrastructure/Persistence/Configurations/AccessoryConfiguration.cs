using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="Accessory"/>.
/// </summary>
public sealed class AccessoryConfiguration : IEntityTypeConfiguration<Accessory>
{
    /// <summary>
    /// Configura la mappatura dell'entità Accessory sulla tabella "accessories".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<Accessory> builder)
    {
        builder.ToTable("accessories");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(a => a.Code)
            .IsUnique();

        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.Category)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.QuantityMode)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.FixedQuantity)
            .HasPrecision(18, 4);

        builder.Property(a => a.CostAmount)
            .HasPrecision(18, 4);

        builder.Property(a => a.CostUnit)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.WidthSource)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.HeightSource)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.WidthCorrectionMm)
            .HasPrecision(10, 2);

        builder.Property(a => a.HeightCorrectionMm)
            .HasPrecision(10, 2);

        builder.Property(a => a.DepthMm)
            .HasPrecision(10, 2);

        builder.Property(a => a.IsActive)
            .IsRequired();

        builder.HasOne<Article>()
            .WithMany()
            .HasForeignKey(a => a.ArticleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.Version)
            .IsConcurrencyToken();
    }
}
