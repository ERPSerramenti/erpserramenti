using ErpSerramenti.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="SalesDocumentLine"/>.
/// </summary>
public sealed class SalesDocumentLineConfiguration : IEntityTypeConfiguration<SalesDocumentLine>
{
    /// <summary>
    /// Configura la mappatura dell'entità SalesDocumentLine sulla tabella "sales_document_lines".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<SalesDocumentLine> builder)
    {
        builder.ToTable("sales_document_lines");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(l => l.UnitPrice)
            .HasPrecision(18, 2);

        builder.Property(l => l.UnitCost)
            .HasPrecision(18, 2);

        builder.Property(l => l.DiscountPercent)
            .HasPrecision(5, 2);

        builder.Property<string?>("_configurationJson")
            .HasColumnName("configuration_json");

        builder.HasOne<TradeProduct>()
            .WithMany()
            .HasForeignKey(l => l.TradeProductId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Ignore(l => l.Configuration);
        builder.Ignore(l => l.NetUnitPrice);
        builder.Ignore(l => l.LineTotal);
        builder.Ignore(l => l.LineCost);
        builder.Ignore(l => l.LineMargin);
    }
}
