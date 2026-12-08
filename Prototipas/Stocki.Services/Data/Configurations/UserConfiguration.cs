using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // NOCASE – "Jonas" ir "jonas" laikomi tuo pačiu vartotoju
        builder.Property(user => user.Username)
            .HasMaxLength(32)
            .UseCollation("NOCASE");

        builder.HasIndex(user => user.Username).IsUnique();

        // Rolė saugoma tekstu ("Admin"/"Viewer"), kad DB būtų lengva skaityti
        builder.Property(user => user.Role)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.HasOne(user => user.Organization)
            .WithMany(organization => organization.Users)
            .HasForeignKey(user => user.OrganizationId);

        builder.HasData(SeedData.Users);
    }
}
