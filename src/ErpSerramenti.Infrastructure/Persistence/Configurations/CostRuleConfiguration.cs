using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Profiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSerramenti.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configurazione EF Core per l'entità <see cref="CostRule"/>.
/// </summary>
public sealed class CostRuleConfiguration : IEntityTypeConfiguration<CostRule>
{
    /// <summary>
    /// Configura la mappatura dell'entità CostRule sulla tabella "cost_rules".
    /// </summary>
    /// <param name="builder">Il builder del tipo di entità da configurare.</param>
    public void Configure(EntityTypeBuilder<CostRule> builder)
    {
        builder.ToTable("cost_rules", t => t.HasCheckConstraint(
            "ck_cost_rules_single_item",
            "(CASE WHEN \"ProfileId\" IS NULL THEN 0 ELSE 1 END) + " +
            "(CASE WHEN \"ArticleId\" IS NULL THEN 0 ELSE 1 END) + " +
            "(CASE WHEN \"GlassId\" IS NULL THEN 0 ELSE 1 END) = 1"));

        builder.HasKey(cr => cr.Id);

        builder.Property(cr => cr.Unit)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(cr => cr.Amount)
            .HasPrecision(18, 4);

        builder.Property(cr => cr.MinimumQuantity)
            .HasPrecision(18, 4);

        builder.HasOne<ProfileSystem>()
            .WithMany()
            .HasForeignKey(cr => cr.ProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(cr => cr.ProfileId);

        builder.HasOne<Article>()
            .WithMany()
            .HasForeignKey(cr => cr.ArticleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(cr => cr.ArticleId);

        builder.HasOne<Glass>()
            .WithMany()
            .HasForeignKey(cr => cr.GlassId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(cr => cr.GlassId);

        builder.HasOne<Party>()
            .WithMany()
            .HasForeignKey(cr => cr.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(cr => cr.Version)
            .IsConcurrencyToken();
    }
}
