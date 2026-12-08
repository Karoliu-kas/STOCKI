namespace Stocki.Core.Models;

/// <summary>
/// Organizacijos sekama įmonė (ryšys daug su daug su papildoma informacija).
/// Čia saugoma ir atnaujinimo būsena, nes cooldown galioja kiekvienai organizacijai atskirai.
/// </summary>
public class OrganizationCompany
{
    public int OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    // Kada ši organizacija paskutinį kartą sėkmingai atnaujino šios įmonės naujienas (null – dar niekada)
    public DateTime? LastFetchedAt { get; set; }
}
