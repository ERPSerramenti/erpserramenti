using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="OptionGroup"/>.
/// </summary>
public sealed class OptionGroupConfiguration : IEntityTypeConfiguration<OptionGroup>
{
    /// <summary>
    /// Configura la mappatura dell'entità OptionGroup sulla tabella "option_groups".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<OptionGroup> builder)
    {
        builder.ToTable("option_groups");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(o => o.Code)
            .IsUnique();

        builder.Property(o => o.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.IsRequired)
            .IsRequired();

        builder.Property(o => o.IsActive)
            .IsRequired();

        builder.HasMany(o => o.Values)
            .WithOne()
            .HasForeignKey(v => v.OptionGroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.Values)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(o => o.Version)
            .IsConcurrencyToken();
    }
}
