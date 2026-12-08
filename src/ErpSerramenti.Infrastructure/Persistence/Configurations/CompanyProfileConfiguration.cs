using ErpSerramenti.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="CompanyProfile"/>.
/// </summary>
public sealed class CompanyProfileConfiguration : IEntityTypeConfiguration<CompanyProfile>
{
    /// <summary>
    /// Configura la mappatura dell'entità CompanyProfile sulla tabella "company_profiles".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<CompanyProfile> builder)
    {
        builder.ToTable("company_profiles");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.VatNumber)
            .HasMaxLength(20);

        builder.Property(c => c.TaxCode)
            .HasMaxLength(20);

        builder.Property(c => c.Address)
            .HasMaxLength(200);

        builder.Property(c => c.PostalCode)
            .HasMaxLength(10);

        builder.Property(c => c.City)
            .HasMaxLength(100);

        builder.Property(c => c.Province)
            .HasMaxLength(5);

        builder.Property(c => c.Country)
            .IsRequired()
            .HasMaxLength(2);

        builder.Property(c => c.Email)
            .HasMaxLength(200);

        builder.Property(c => c.Phone)
            .HasMaxLength(50);

        builder.Property(c => c.Version)
            .IsConcurrencyToken();
    }
}
