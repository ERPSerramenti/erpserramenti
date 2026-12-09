using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="HardwareSheet"/>.
/// </summary>
public sealed class HardwareSheetConfiguration : IEntityTypeConfiguration<HardwareSheet>
{
    /// <summary>
    /// Configura la mappatura dell'entità HardwareSheet sulla tabella "hardware_sheets".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<HardwareSheet> builder)
    {
        builder.ToTable("hardware_sheets");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(s => s.Code)
            .IsUnique();

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.IsActive)
            .IsRequired();

        builder.Property(s => s.ConnectionKind)
            .HasConversion<int>();

        builder.Property(s => s.ProviderName)
            .HasMaxLength(100);

        builder.Property(s => s.Address)
            .HasMaxLength(300);

        builder.Property(s => s.ExternalCode)
            .HasMaxLength(50);

        builder.Property(s => s.AccessKey)
            .HasMaxLength(200);

        builder.Property(s => s.LastImportFileName)
            .HasMaxLength(260);

        builder.HasOne<ProfileSystem>()
            .WithMany()
            .HasForeignKey(s => s.SystemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Items)
            .WithOne()
            .HasForeignKey(i => i.HardwareSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(s => s.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(s => s.Version)
            .IsConcurrencyToken();
    }
}
