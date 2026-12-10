using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(user => user.Username)
            .HasMaxLength(32)
            .UseCollation("NOCASE");

        builder.HasIndex(user => user.Username).IsUnique();

        builder.Property(user => user.Role)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.HasOne(user => user.Organization)
            .WithMany(organization => organization.Users)
            .HasForeignKey(user => user.OrganizationId);

        builder.HasData(SeedData.Users);
    }
}
