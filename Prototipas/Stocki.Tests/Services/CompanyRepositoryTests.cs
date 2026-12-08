using Stocki.Services.Data.Repositories;

namespace Stocki.Tests.Services;

/// <summary>
/// Testai su tikra SQLite duomenų baze atmintyje (be failo).
/// </summary>
public sealed class CompanyRepositoryTests : IDisposable
{
    private const int NvidiaId = 3;

    private readonly SqliteTestDatabase _database = new();
    private readonly CompanyRepository _repository;

    public CompanyRepositoryTests()
    {
        _repository = new CompanyRepository(_database.DbContext);
    }

    [Fact]
    public async Task GetCompetitorsAsync_Nvidia_ReturnsAmdAndIntel()
    {
        var competitors = await _repository.GetCompetitorsAsync(NvidiaId);

        Assert.Equal(["AMD", "Intel"], competitors.Select(company => company.Name));
    }

    [Fact]
    public async Task GetCompetitorsAsync_EveryCompany_IsCompetitorOfItsCompetitors()
    {
        foreach (var company in await _repository.GetAllAsync())
        {
            foreach (var competitor in await _repository.GetCompetitorsAsync(company.Id))
            {
                var competitorsOfCompetitor = await _repository.GetCompetitorsAsync(competitor.Id);

                Assert.Contains(competitorsOfCompetitor, other => other.Id == company.Id);
            }
        }
    }

    [Fact]
    public async Task GetCompetitorsAsync_EveryCompany_HasAtLeastOneCompetitor()
    {
        foreach (var company in await _repository.GetAllAsync())
        {
            Assert.NotEmpty(await _repository.GetCompetitorsAsync(company.Id));
        }
    }

    public void Dispose() => _database.Dispose();
}
