using ErpSerramenti.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="CostSettings"/>.
/// </summary>
public sealed class CostSettingsConfiguration : IEntityTypeConfiguration<CostSettings>
{
    /// <summary>
    /// Configura la mappatura dell'entità sulla tabella "cost_settings".
    /// </summary>
    /// <param name="builder">Il builder della mappatura.</param>
    public void Configure(EntityTypeBuilder<CostSettings> builder)
    {
        builder.ToTable("cost_settings");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.LaborHourlyRate)
            .HasPrecision(18, 4);

        builder.Property(e => e.LaborMinutesPerPiece)
            .HasPrecision(18, 4);

        builder.Property(e => e.LaborMinutesPerSash)
            .HasPrecision(18, 4);

        builder.Property(e => e.LaborMinutesPerSquareMeter)
            .HasPrecision(18, 4);

        builder.Property(e => e.OverheadPercent)
            .HasPrecision(18, 4);

        builder.Property(e => e.MarkupPercent)
            .HasPrecision(18, 4);

        builder.Property(e => e.Version)
            .IsConcurrencyToken();
    }
}
