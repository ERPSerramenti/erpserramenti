using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="HardwareRuleSet"/>.
/// </summary>
public sealed class HardwareRuleSetConfiguration : IEntityTypeConfiguration<HardwareRuleSet>
{
    /// <summary>
    /// Configura la mappatura dell'entità HardwareRuleSet sulla tabella "hardware_rule_sets".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<HardwareRuleSet> builder)
    {
        builder.ToTable("hardware_rule_sets");

        builder.HasKey(h => h.Id);

        builder.Property(h => h.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(h => h.Code)
            .IsUnique();

        builder.Property(h => h.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(h => h.IsActive)
            .IsRequired();

        builder.HasOne<OpeningType>()
            .WithMany()
            .HasForeignKey(h => h.OpeningTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProfileSystem>()
            .WithMany()
            .HasForeignKey(h => h.SystemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(h => h.Rules)
            .WithOne()
            .HasForeignKey(r => r.RuleSetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(h => h.Rules)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(h => h.Version)
            .IsConcurrencyToken();
    }
}
