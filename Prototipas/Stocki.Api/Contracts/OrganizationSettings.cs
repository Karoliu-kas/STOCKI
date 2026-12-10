using System.ComponentModel.DataAnnotations;
using Stocki.Core.Models;

namespace Stocki.Api.Contracts;

public sealed record OrganizationSettingsResponse(string OrganizationName, int MinImportanceScore);

public sealed record UpdateOrganizationSettingsRequest(
    [Range(
        NewsAnalysis.MinImportanceScore,
        NewsAnalysis.MaxImportanceScore,
        ErrorMessage = "Minimalus svarbos balas turi būti sveikasis skaičius nuo 1 iki 10.")]
    int MinImportanceScore);
