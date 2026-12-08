using ErpSerramenti.Domain.Parties;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="Party"/>.
/// </summary>
public sealed class PartyConfiguration : IEntityTypeConfiguration<Party>
{
    /// <summary>
    /// Configura la mappatura dell'entità Party sulla tabella "parties".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<Party> builder)
    {
        builder.ToTable("parties");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(p => p.Code)
            .IsUnique();

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.HasIndex(p => p.Name);

        builder.Property(p => p.VatNumber)
            .HasMaxLength(20);

        builder.Property(p => p.TaxCode)
            .HasMaxLength(20);

        builder.Property(p => p.SdiCode)
            .HasMaxLength(7);

        builder.Property(p => p.Email)
            .HasMaxLength(200);

        builder.Property(p => p.Pec)
            .HasMaxLength(200);

        builder.Property(p => p.Phone)
            .HasMaxLength(50);

        builder.Property(p => p.Notes)
            .HasMaxLength(2000);

        builder.HasOne<PaymentTerm>()
            .WithMany()
            .HasForeignKey(p => p.PaymentTermId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Addresses)
            .WithOne()
            .HasForeignKey(a => a.PartyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Addresses)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.Contacts)
            .WithOne()
            .HasForeignKey(c => c.PartyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Contacts)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(p => p.Version)
            .IsConcurrencyToken();
    }
}
