using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="Kit"/>.
/// </summary>
public sealed class KitConfiguration : IEntityTypeConfiguration<Kit>
{
    /// <summary>
    /// Configura la mappatura dell'entità Kit sulla tabella "kits".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<Kit> builder)
    {
        builder.ToTable("kits");

        builder.HasKey(k => k.Id);

        builder.Property(k => k.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(k => k.Code)
            .IsUnique();

        builder.Property(k => k.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(k => k.IsActive)
            .IsRequired();

        builder.HasMany(k => k.Items)
            .WithOne()
            .HasForeignKey(i => i.KitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(k => k.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(k => k.Version)
            .IsConcurrencyToken();
    }
}
