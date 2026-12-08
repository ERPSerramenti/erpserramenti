using ErpSerramenti.Domain.Parties;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="PaymentTerm"/>.
/// </summary>
public sealed class PaymentTermConfiguration : IEntityTypeConfiguration<PaymentTerm>
{
    /// <summary>
    /// Configura la mappatura dell'entità PaymentTerm sulla tabella "payment_terms".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<PaymentTerm> builder)
    {
        builder.ToTable("payment_terms");

        builder.HasKey(pt => pt.Id);

        builder.Property(pt => pt.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(pt => pt.Code)
            .IsUnique();

        builder.Property(pt => pt.Description)
            .HasMaxLength(200);

        builder.Property(pt => pt.Version)
            .IsConcurrencyToken();
    }
}
