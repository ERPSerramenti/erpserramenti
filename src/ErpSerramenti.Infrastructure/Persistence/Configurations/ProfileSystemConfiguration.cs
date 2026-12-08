using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Profiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="ProfileSystem"/>.
/// </summary>
public sealed class ProfileSystemConfiguration : IEntityTypeConfiguration<ProfileSystem>
{
    /// <summary>
    /// Configura la mappatura dell'entità ProfileSystem sulla tabella "profile_systems".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<ProfileSystem> builder)
    {
        builder.ToTable("profile_systems");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.Material)
            .HasMaxLength(20);

        builder.Property(s => s.Notes)
            .HasMaxLength(2000);

        builder.HasIndex(s => new { s.ManufacturerId, s.Name })
            .IsUnique();

        builder.HasOne<Party>()
            .WithMany()
            .HasForeignKey(s => s.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(s => s.Version)
            .IsConcurrencyToken();
    }
}
