using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="HardwareRule"/>.
/// </summary>
public sealed class HardwareRuleConfiguration : IEntityTypeConfiguration<HardwareRule>
{
    /// <summary>
    /// Configura la mappatura dell'entità HardwareRule sulla tabella "hardware_rules".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<HardwareRule> builder)
    {
        builder.ToTable("hardware_rules");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Sequence)
            .IsRequired();

        builder.Property(r => r.Quantity)
            .HasPrecision(18, 4);

        builder.Property(r => r.SashIndex);

        builder.Property(r => r.Side)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasOne<Article>()
            .WithMany()
            .HasForeignKey(r => r.ArticleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Kit>()
            .WithMany()
            .HasForeignKey(r => r.KitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<OptionValue>()
            .WithMany()
            .HasForeignKey(r => r.OptionValueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.OwnsOne(r => r.Range, range =>
        {
            range.Property(x => x.MinWidthMm).HasColumnName("min_width_mm");
            range.Property(x => x.MaxWidthMm).HasColumnName("max_width_mm");
            range.Property(x => x.MinHeightMm).HasColumnName("min_height_mm");
            range.Property(x => x.MaxHeightMm).HasColumnName("max_height_mm");
        });

        builder.Navigation(r => r.Range).IsRequired();
    }
}
