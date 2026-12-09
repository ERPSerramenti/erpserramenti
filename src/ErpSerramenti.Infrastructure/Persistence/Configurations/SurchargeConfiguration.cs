using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="Surcharge"/>.
/// </summary>
public sealed class SurchargeConfiguration : IEntityTypeConfiguration<Surcharge>
{
    /// <summary>
    /// Configura la mappatura dell'entità Surcharge sulla tabella "surcharges".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<Surcharge> builder)
    {
        builder.ToTable("surcharges");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Kind)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(s => s.Mode)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(s => s.Amount)
            .HasPrecision(18, 4);

        builder.HasIndex(s => new { s.PriceListId, s.Kind, s.ItemId })
            .IsUnique();

        builder.Property(s => s.Version)
            .IsConcurrencyToken();
    }
}
