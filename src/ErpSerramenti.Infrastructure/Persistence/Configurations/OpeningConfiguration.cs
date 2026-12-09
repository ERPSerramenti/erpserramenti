using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="Opening"/>.
/// </summary>
public sealed class OpeningConfiguration : IEntityTypeConfiguration<Opening>
{
    /// <summary>
    /// Configura la mappatura dell'entità Opening sulla tabella "openings".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<Opening> builder)
    {
        builder.ToTable("openings");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(o => o.Code)
            .IsUnique();

        builder.Property(o => o.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.Category)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(o => o.Movement)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(o => o.HandleSide)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(o => o.HingeSide)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(o => o.IsActive)
            .IsRequired();

        builder.Property(o => o.Version)
            .IsConcurrencyToken();
    }
}
