using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stocki.Api.Contracts;
using Stocki.Api.Extensions;
using Stocki.Core.Interfaces;

namespace Stocki.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/companies")]
public sealed class CompaniesController(ICompanyRepository companyRepository) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<CompanyResponse>> GetAll(CancellationToken cancellationToken)
    {
        var companies = await companyRepository.GetAllAsync(cancellationToken);
        var followedIds = await companyRepository.GetFollowedIdsAsync(User.GetUserId(), cancellationToken);

        return companies
            .Select(company => CompanyResponse.From(company, followedIds.Contains(company.Id)))
            .ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CompanyDetailsResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByIdAsync(id, cancellationToken);

        if (company is null)
        {
            return NotFound();
        }

        var competitors = await companyRepository.GetCompetitorsAsync(id, cancellationToken);
        var followedIds = await companyRepository.GetFollowedIdsAsync(User.GetUserId(), cancellationToken);

        return CompanyDetailsResponse.From(company, competitors, followedIds);
    }

    [HttpPut("{id:int}/follow")]
    public async Task<IActionResult> Follow(int id, CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByIdAsync(id, cancellationToken);

        if (company is null)
        {
            return NotFound();
        }

        await companyRepository.FollowAsync(User.GetUserId(), company, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}/follow")]
    public async Task<IActionResult> Unfollow(int id, CancellationToken cancellationToken)
    {
        await companyRepository.UnfollowAsync(User.GetUserId(), id, cancellationToken);
        return NoContent();
    }
}
