using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="TradeProductImage"/>.
/// </summary>
public sealed class TradeProductImageConfiguration : IEntityTypeConfiguration<TradeProductImage>
{
    /// <summary>Configura la mappatura dell'entità TradeProductImage.</summary>
    public void Configure(EntityTypeBuilder<TradeProductImage> builder)
    {
        builder.ToTable("trade_product_images");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.FileName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(i => i.Content)
            .IsRequired();

        builder.Property(i => i.Thumbnail)
            .IsRequired();

        builder.HasIndex(i => new { i.TradeProductId, i.SortOrder });

        builder.HasOne<TradeProduct>()
            .WithMany()
            .HasForeignKey(i => i.TradeProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(i => i.Version)
            .IsConcurrencyToken();
    }
}
