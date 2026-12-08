using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stocki.Api.Contracts;
using Stocki.Api.Extensions;
using Stocki.Core.Interfaces;

namespace Stocki.Api.Controllers;

/// <summary>
/// Įmonių katalogas ir organizacijos sekamos įmonės.
/// </summary>
[ApiController]
[Authorize]
[Route("api/companies")]
public sealed class CompaniesController : ControllerBase
{
    private readonly ICompanyRepository _companyRepository;

    public CompaniesController(ICompanyRepository companyRepository)
    {
        _companyRepository = companyRepository;
    }

    [HttpGet]
    public async Task<IReadOnlyList<CompanyResponse>> GetAll(CancellationToken cancellationToken)
    {
        var companies = await _companyRepository.GetAllAsync(cancellationToken);
        var followedIds = await _companyRepository.GetFollowedIdsAsync(User.GetOrganizationId(), cancellationToken);

        return companies
            .Select(company => CompanyResponse.From(company, followedIds.Contains(company.Id)))
            .ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CompanyDetailsResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var company = await _companyRepository.GetByIdAsync(id, cancellationToken);

        if (company is null)
        {
            return NotFound();
        }

        var competitors = await _companyRepository.GetCompetitorsAsync(id, cancellationToken);
        var followedIds = await _companyRepository.GetFollowedIdsAsync(User.GetOrganizationId(), cancellationToken);

        return CompanyDetailsResponse.From(company, competitors, followedIds);
    }

    [Authorize(Roles = AuthorizationRoles.Admin)]
    [HttpPut("{id:int}/follow")]
    public async Task<IActionResult> Follow(int id, CancellationToken cancellationToken)
    {
        var company = await _companyRepository.GetByIdAsync(id, cancellationToken);

        if (company is null)
        {
            return NotFound();
        }

        await _companyRepository.FollowAsync(User.GetOrganizationId(), company.Id, cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = AuthorizationRoles.Admin)]
    [HttpDelete("{id:int}/follow")]
    public async Task<IActionResult> Unfollow(int id, CancellationToken cancellationToken)
    {
        await _companyRepository.UnfollowAsync(User.GetOrganizationId(), id, cancellationToken);
        return NoContent();
    }
}
