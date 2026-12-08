using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="OptionValue"/>.
/// </summary>
public sealed class OptionValueConfiguration : IEntityTypeConfiguration<OptionValue>
{
    /// <summary>
    /// Configura la mappatura dell'entità OptionValue sulla tabella "option_values".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<OptionValue> builder)
    {
        builder.ToTable("option_values");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(v => new { v.OptionGroupId, v.Code })
            .IsUnique();

        builder.Property(v => v.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(v => v.SortOrder)
            .IsRequired();
    }
}
