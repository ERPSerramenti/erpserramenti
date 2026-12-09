using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="SalesDocument"/>.
/// </summary>
public sealed class SalesDocumentConfiguration : IEntityTypeConfiguration<SalesDocument>
{
    /// <summary>
    /// Configura la mappatura dell'entità SalesDocument sulla tabella "sales_documents".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<SalesDocument> builder)
    {
        builder.ToTable("sales_documents");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Kind)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(d => d.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(d => new { d.Kind, d.Year, d.Number })
            .IsUnique();

        builder.Property(d => d.Reference)
            .HasMaxLength(100);

        builder.Property(d => d.Notes)
            .HasMaxLength(2000);

        builder.Property(d => d.DiscountPercent)
            .HasPrecision(5, 2);

        builder.Property(d => d.VatRate)
            .HasPrecision(5, 2);

        builder.Ignore(d => d.DisplayNumber);
        builder.Ignore(d => d.LinesTotal);
        builder.Ignore(d => d.DiscountAmount);
        builder.Ignore(d => d.Taxable);
        builder.Ignore(d => d.VatAmount);
        builder.Ignore(d => d.Total);
        builder.Ignore(d => d.TotalCost);
        builder.Ignore(d => d.Margin);
        builder.Ignore(d => d.MarginPercent);

        builder.HasOne<Party>()
            .WithMany()
            .HasForeignKey(d => d.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PriceList>()
            .WithMany()
            .HasForeignKey(d => d.PriceListId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<SalesDocument>()
            .WithMany()
            .HasForeignKey(d => d.SourceDocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(d => d.Lines)
            .WithOne()
            .HasForeignKey(l => l.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(d => d.Lines)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
