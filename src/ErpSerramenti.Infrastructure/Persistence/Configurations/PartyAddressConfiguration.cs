using ErpSerramenti.Domain.Parties;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="PartyAddress"/>.
/// </summary>
public sealed class PartyAddressConfiguration : IEntityTypeConfiguration<PartyAddress>
{
    /// <summary>
    /// Configura la mappatura dell'entità PartyAddress sulla tabella "party_addresses".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<PartyAddress> builder)
    {
        builder.ToTable("party_addresses");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Kind)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.Street)
            .HasMaxLength(200);

        builder.Property(a => a.PostalCode)
            .HasMaxLength(10);

        builder.Property(a => a.City)
            .HasMaxLength(100);

        builder.Property(a => a.Province)
            .HasMaxLength(5);

        builder.Property(a => a.Country)
            .HasMaxLength(2);
    }
}
