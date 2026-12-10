using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stocki.Core.Models;

namespace Stocki.Services.Data.Configurations;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    private const string CompetitorsTable = "CompanyCompetitors";
    private const string CompanyIdColumn = "CompanyId";
    private const string CompetitorIdColumn = "CompetitorId";

    private static readonly Company[] Companies =
    [
        CreateCompany(1, "Apple", "AAPL", "Apple"),
        CreateCompany(2, "Microsoft", "MSFT", "Microsoft"),
        CreateCompany(3, "Nvidia", "NVDA", "Nvidia"),
        CreateCompany(4, "Tesla", "TSLA", "Tesla"),
        CreateCompany(5, "Amazon", "AMZN", "Amazon"),
        CreateCompany(6, "Alphabet (Google)", "GOOGL", "(Alphabet OR Google)"),
        CreateCompany(7, "Meta", "META", "(Meta OR Facebook)"),
        CreateCompany(8, "AMD", "AMD", "AMD"),
        CreateCompany(9, "Intel", "INTC", "Intel"),
        CreateCompany(10, "Rivian", "RIVN", "Rivian")
    ];

    private static readonly (int CompanyId, int CompetitorId)[] CompetitorPairs =
    [
        (1, 2),
        (1, 6),
        (2, 5),
        (2, 6),
        (5, 6),
        (6, 7),
        (3, 8),
        (3, 9),
        (8, 9),
        (4, 10)
    ];

    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.Property(company => company.Name).HasMaxLength(64);
        builder.Property(company => company.Ticker).HasMaxLength(8);
        builder.Property(company => company.SearchQuery).HasMaxLength(256);

        builder.HasData(Companies);

        builder.HasMany(company => company.Competitors)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                CompetitorsTable,
                competitor => competitor.HasOne<Company>().WithMany().HasForeignKey(CompetitorIdColumn),
                company => company.HasOne<Company>().WithMany().HasForeignKey(CompanyIdColumn),
                join =>
                {
                    join.HasKey(CompanyIdColumn, CompetitorIdColumn);
                    join.HasData(CreateCompetitorLinks());
                });
    }

    private static Company CreateCompany(int id, string name, string ticker, string nameQuery) => new()
    {
        Id = id,
        Name = name,
        Ticker = ticker,
        SearchQuery = $"{nameQuery} AND (stock OR shares OR earnings OR investors OR {ticker})"
    };

    private static object[] CreateCompetitorLinks() =>
        CompetitorPairs
            .SelectMany(pair => new object[]
            {
                new { CompanyId = pair.CompanyId, CompetitorId = pair.CompetitorId },
                new { CompanyId = pair.CompetitorId, CompetitorId = pair.CompanyId }
            })
            .ToArray();
}
