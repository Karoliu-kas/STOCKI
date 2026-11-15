using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Stocki.Services.Data;
using Stocki.Services.Data.Repositories;

namespace Stocki.Tests.Services;

/// <summary>
/// Testai su tikra SQLite duomenų baze atmintyje (be failo).
/// </summary>
public sealed class CompanyRepositoryTests : IDisposable
{
    private const int NvidiaId = 3;

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly AppDbContext _dbContext;
    private readonly CompanyRepository _repository;

    public CompanyRepositoryTests()
    {
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _dbContext = new AppDbContext(options);
        _dbContext.Database.EnsureCreated();

        _repository = new CompanyRepository(_dbContext);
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

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }
}
