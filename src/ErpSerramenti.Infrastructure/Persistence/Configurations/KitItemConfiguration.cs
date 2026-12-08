using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="KitItem"/>.
/// </summary>
public sealed class KitItemConfiguration : IEntityTypeConfiguration<KitItem>
{
    /// <summary>
    /// Configura la mappatura dell'entità KitItem sulla tabella "kit_items".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<KitItem> builder)
    {
        builder.ToTable("kit_items");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Quantity)
            .HasPrecision(18, 4);

        builder.HasOne<Article>()
            .WithMany()
            .HasForeignKey(i => i.ArticleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.OwnsOne(i => i.Range, r =>
        {
            r.Property(x => x.MinWidthMm).HasColumnName("min_width_mm");
            r.Property(x => x.MaxWidthMm).HasColumnName("max_width_mm");
            r.Property(x => x.MinHeightMm).HasColumnName("min_height_mm");
            r.Property(x => x.MaxHeightMm).HasColumnName("max_height_mm");
        });

        builder.Navigation(i => i.Range).IsRequired();
    }
}
