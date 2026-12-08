using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Parties;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="Article"/>.
/// </summary>
public sealed class ArticleConfiguration : IEntityTypeConfiguration<Article>
{
    /// <summary>
    /// Configura la mappatura dell'entità Article sulla tabella "articles".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<Article> builder)
    {
        builder.ToTable("articles");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Code)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(a => a.Code)
            .IsUnique();

        builder.Property(a => a.Description)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.Category)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(a => a.Unit)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(a => a.SupplierCode)
            .HasMaxLength(50);

        builder.HasOne<Party>()
            .WithMany()
            .HasForeignKey(a => a.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.Version)
            .IsConcurrencyToken();
    }
}
