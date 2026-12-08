using Stocki.Core.Models;

namespace Stocki.Api.Contracts;

public sealed record CompanyDetailsResponse(
    int Id,
    string Name,
    string Ticker,
    bool IsFollowed,
    IReadOnlyList<CompanyResponse> Competitors)
{
    public static CompanyDetailsResponse From(
        Company company,
        IEnumerable<Company> competitors,
        IReadOnlySet<int> followedIds) =>
        new(
            company.Id,
            company.Name,
            company.Ticker,
            followedIds.Contains(company.Id),
            competitors
                .Select(competitor => CompanyResponse.From(competitor, followedIds.Contains(competitor.Id)))
                .ToList());
}
