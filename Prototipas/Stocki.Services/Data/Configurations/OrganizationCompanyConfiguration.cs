using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Configurations;

internal sealed class OrganizationCompanyConfiguration : IEntityTypeConfiguration<OrganizationCompany>
{
    public void Configure(EntityTypeBuilder<OrganizationCompany> builder)
    {
        builder.ToTable("OrganizationCompanies");

        // Organizacija tą pačią įmonę gali sekti tik vieną kartą
        builder.HasKey(followed => new { followed.OrganizationId, followed.CompanyId });

        builder.HasOne(followed => followed.Organization)
            .WithMany(organization => organization.FollowedCompanies)
            .HasForeignKey(followed => followed.OrganizationId);

        builder.HasOne(followed => followed.Company)
            .WithMany()
            .HasForeignKey(followed => followed.CompanyId);

        builder.HasData(SeedData.FollowedCompanies);
    }
}
