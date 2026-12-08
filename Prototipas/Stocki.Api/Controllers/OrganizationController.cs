using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stocki.Api.Contracts;
using Stocki.Api.Extensions;
using Stocki.Core.Interfaces;

namespace Stocki.Api.Controllers;

/// <summary>
/// Prisijungusio vartotojo organizacijos nustatymai. Organizacija imama iš slapuko,
/// todėl kitos organizacijos nustatymų nei perskaityti, nei pakeisti neįmanoma.
/// </summary>
[ApiController]
[Authorize]
[Route("api/organization/settings")]
public sealed class OrganizationController : ControllerBase
{
    private readonly IOrganizationRepository _organizationRepository;

    public OrganizationController(IOrganizationRepository organizationRepository)
    {
        _organizationRepository = organizationRepository;
    }

    [HttpGet]
    public async Task<ActionResult<OrganizationSettingsResponse>> Get(CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(User.GetOrganizationId(), cancellationToken);

        return organization is null
            ? NotFound()
            : new OrganizationSettingsResponse(organization.Name, organization.MinImportanceScore);
    }

    [Authorize(Roles = AuthorizationRoles.Admin)]
    [HttpPut]
    public async Task<IActionResult> Update(UpdateOrganizationSettingsRequest request, CancellationToken cancellationToken)
    {
        await _organizationRepository.UpdateMinImportanceScoreAsync(
            User.GetOrganizationId(), request.MinImportanceScore, cancellationToken);

        return NoContent();
    }
}
