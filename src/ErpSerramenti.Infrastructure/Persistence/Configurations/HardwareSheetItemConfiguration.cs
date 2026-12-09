using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Globalization;
using ErpSerramenti.Domain.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="HardwareSheetItem"/>.
/// </summary>
public sealed class HardwareSheetItemConfiguration : IEntityTypeConfiguration<HardwareSheetItem>
{
    /// <summary>
    /// Configura la mappatura dell'entità HardwareSheetItem sulla tabella "hardware_sheet_items".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<HardwareSheetItem> builder)
    {
        builder.ToTable("hardware_sheet_items");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.ArticleCode)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(i => i.Description)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(i => i.Machining)
            .HasMaxLength(100);

        builder.Property(i => i.PositionMm)
            .HasPrecision(10, 2);

        builder.Property(i => i.Length1Mm)
            .HasPrecision(10, 2);

        builder.Property(i => i.Length2Mm)
            .HasPrecision(10, 2);

        builder.Property(i => i.HandleHeightMm)
            .HasPrecision(10, 2);

        builder.Property(i => i.TrimSide1Mm)
            .HasPrecision(10, 2);

        builder.Property(i => i.TrimSide2Mm)
            .HasPrecision(10, 2);

        builder.Property(i => i.Cost)
            .HasPrecision(18, 4);

        builder.Property(i => i.Side)
            .HasConversion<int>();

        builder.Property(i => i.Reference)
            .HasConversion<int>();

        builder.Property(i => i.Seat)
            .HasConversion<int>();

        builder.HasOne<OpeningType>()
            .WithMany()
            .HasForeignKey(i => i.OpeningTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.HardwareSheetId, i.OpeningTypeId });

        builder.Ignore(i => i.LockingPinPositionsMm);

        var converter = new ValueConverter<List<decimal>, string>(
            v => string.Join("|", v.Select(d => d.ToString(CultureInfo.InvariantCulture))),
            v => string.IsNullOrEmpty(v)
                ? new List<decimal>()
                : v.Split('|').Select(s => decimal.Parse(s, CultureInfo.InvariantCulture)).ToList());

        var comparer = new ValueComparer<List<decimal>>(
            (a, b) => a!.SequenceEqual(b!),
            v => v.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
            v => v.ToList());

        builder.Property<List<decimal>>("_lockingPinPositionsMm")
            .HasColumnName("LockingPinPositionsMm")
            .HasConversion(converter, comparer)
            .HasMaxLength(500);

        builder.OwnsMany(i => i.ScrewHoles, h =>
        {
            h.ToTable("hardware_screw_holes");
            h.WithOwner().HasForeignKey("HardwareSheetItemId");
            h.Property<int>("Id");
            h.HasKey("Id");
            h.Property(x => x.XMm).HasPrecision(10, 2);
            h.Property(x => x.ScrewType).HasMaxLength(50).IsRequired();
        });

        builder.Navigation(i => i.ScrewHoles)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(i => i.Version)
            .IsConcurrencyToken();
    }
}
