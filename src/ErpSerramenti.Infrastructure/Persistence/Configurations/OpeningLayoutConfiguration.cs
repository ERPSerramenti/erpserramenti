using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="OpeningLayout"/>.
/// </summary>
public sealed class OpeningLayoutConfiguration : IEntityTypeConfiguration<OpeningLayout>
{
    /// <summary>
    /// Configura la mappatura dell'entità OpeningLayout sulla tabella "opening_layouts".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<OpeningLayout> builder)
    {
        builder.ToTable("opening_layouts");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(l => new { l.OpeningTypeId, l.Code })
            .IsUnique();

        builder.Property(l => l.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(l => l.MainSashSide)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(l => l.WithHandle)
            .IsRequired();
    }
}
