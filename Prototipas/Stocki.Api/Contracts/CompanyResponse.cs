using Stocki.Core.Models;

namespace Stocki.Api.Contracts;

public sealed record CompanyResponse(int Id, string Name, string Ticker, bool IsFollowed, DateTime? LastFetchedAt)
{
    public static CompanyResponse From(Company company, bool isFollowed) =>
        new(company.Id, company.Name, company.Ticker, isFollowed, company.LastFetchedAt);
}
