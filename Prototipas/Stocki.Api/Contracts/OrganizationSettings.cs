using System.ComponentModel.DataAnnotations;
using Stocki.Core.Models;

namespace Stocki.Api.Contracts;

public sealed record OrganizationSettingsResponse(string OrganizationName, int MinImportanceScore);

/// <summary>
/// Validacija vyksta automatiškai ([ApiController]): netinkama reikšmė grąžina 400 su šiuo pranešimu.
/// </summary>
public sealed record UpdateOrganizationSettingsRequest(
    [Range(
        NewsAnalysis.MinImportanceScore,
        NewsAnalysis.MaxImportanceScore,
        ErrorMessage = "Minimalus svarbos balas turi būti sveikasis skaičius nuo 1 iki 10.")]
    int MinImportanceScore);
