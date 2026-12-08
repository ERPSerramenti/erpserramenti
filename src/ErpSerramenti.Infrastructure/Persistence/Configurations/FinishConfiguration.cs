using ErpSerramenti.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="Finish"/>.
/// </summary>
public sealed class FinishConfiguration : IEntityTypeConfiguration<Finish>
{
    /// <summary>
    /// Configura la mappatura dell'entità Finish sulla tabella "finishes".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<Finish> builder)
    {
        builder.ToTable("finishes");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(f => f.Code)
            .IsUnique();

        builder.Property(f => f.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(f => f.ColorReference)
            .HasMaxLength(50);

        builder.Property(f => f.Type)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(f => f.Side)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(f => f.CostUnit)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(f => f.CostAmount)
            .HasPrecision(18, 4);

        builder.Property(f => f.SalesSurchargePercent)
            .HasPrecision(9, 4);

        builder.Property(f => f.Version)
            .IsConcurrencyToken();
    }
}
