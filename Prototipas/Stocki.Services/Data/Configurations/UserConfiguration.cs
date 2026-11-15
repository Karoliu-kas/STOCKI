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

        builder.HasMany(user => user.FollowedCompanies)
            .WithMany(company => company.Followers)
            .UsingEntity(join => join.ToTable("UserCompanies"));
    }
}
