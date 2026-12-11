using ErpSerramenti.Domain.Profiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="Profile"/>.
/// </summary>
public sealed class ProfileConfiguration : IEntityTypeConfiguration<Profile>
{
    /// <summary>
    /// Configura la mappatura dell'entità Profile sulla tabella "profiles".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<Profile> builder)
    {
        builder.ToTable("profiles");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(p => new { p.SystemId, p.Code })
            .IsUnique();

        builder.Property(p => p.Description)
            .HasMaxLength(200);

        builder.Property(p => p.Role)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasOne<ProfileSystem>()
            .WithMany()
            .HasForeignKey(p => p.SystemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(p => p.WeightKgPerMeter)
            .HasPrecision(18, 4);

        builder.Property(p => p.CornerJoint)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(p => p.WeldAllowanceMm)
            .HasPrecision(9, 2);

        builder.Property(p => p.SectionFileName)
            .HasMaxLength(260);

        builder.OwnsOne(p => p.Dimensions, d =>
        {
            d.Property(x => x.FaceWidth).HasColumnName("face_width").HasPrecision(9, 2);
            d.Property(x => x.Depth).HasColumnName("depth").HasPrecision(9, 2);
            d.Property(x => x.Overlap).HasColumnName("overlap").HasPrecision(9, 2);
            d.Property(x => x.Rebate).HasColumnName("rebate").HasPrecision(9, 2);
            d.Property(x => x.GlazingDepth).HasColumnName("glazing_depth").HasPrecision(9, 2);
            d.Property(x => x.Clearance).HasColumnName("clearance").HasPrecision(9, 2);
        });

        builder.Navigation(p => p.Dimensions).IsRequired();

        builder.Property(p => p.Version)
            .IsConcurrencyToken();
    }
}
