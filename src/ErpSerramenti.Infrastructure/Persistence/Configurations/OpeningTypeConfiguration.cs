using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="OpeningType"/>.
/// </summary>
public sealed class OpeningTypeConfiguration : IEntityTypeConfiguration<OpeningType>
{
    /// <summary>
    /// Configura la mappatura dell'entità OpeningType sulla tabella "opening_types".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<OpeningType> builder)
    {
        builder.ToTable("opening_types");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(o => o.Code)
            .IsUnique();

        builder.Property(o => o.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.Kind)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(o => o.SashCount)
            .IsRequired();

        builder.Property(o => o.MinWidthMm);

        builder.Property(o => o.MaxWidthMm);

        builder.Property(o => o.MinHeightMm);

        builder.Property(o => o.MaxHeightMm);

        builder.Property(o => o.IsActive)
            .IsRequired();

        builder.HasMany(o => o.Layouts)
            .WithOne()
            .HasForeignKey(l => l.OpeningTypeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.Layouts)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(o => o.Version)
            .IsConcurrencyToken();
    }
}
