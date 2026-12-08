using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Configurations;

internal sealed class ArticleConfiguration : IEntityTypeConfiguration<Article>
{
    public void Configure(EntityTypeBuilder<Article> builder)
    {
        builder.Property(article => article.Sentiment)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.HasOne(article => article.Organization)
            .WithMany()
            .HasForeignKey(article => article.OrganizationId);

        builder.HasOne(article => article.Company)
            .WithMany(company => company.Articles)
            .HasForeignKey(article => article.CompanyId);

        // Ta pati naujiena tai pačiai įmonei vienoje organizacijoje negali būti išsaugota du kartus
        builder.HasIndex(article => new { article.OrganizationId, article.CompanyId, article.Url }).IsUnique();
        builder.HasIndex(article => new { article.OrganizationId, article.CompanyId, article.PublishedAt });
    }
}
