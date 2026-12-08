using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Parties;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="Glass"/>.
/// </summary>
public sealed class GlassConfiguration : IEntityTypeConfiguration<Glass>
{
    /// <summary>
    /// Configura la mappatura dell'entità Glass sulla tabella "glasses".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<Glass> builder)
    {
        builder.ToTable("glasses");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Code)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(g => g.Code)
            .IsUnique();

        builder.Property(g => g.Description)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(g => g.ThicknessMm)
            .HasPrecision(9, 2);

        builder.Property(g => g.Ug)
            .HasPrecision(9, 3);

        builder.Property(g => g.G)
            .HasPrecision(9, 3);

        builder.Property(g => g.Composition)
            .HasMaxLength(100);

        builder.HasOne<Party>()
            .WithMany()
            .HasForeignKey(g => g.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(g => g.Version)
            .IsConcurrencyToken();
    }
}
