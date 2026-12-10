using Stocki.Core.Models;

namespace Stocki.Services.Data;

public static class SeedData
{
    public const string DemoPassword = "Stocki2026!";

    public const int VuOrganizationId = 1;
    public const int KaunasOrganizationId = 2;

    public const string VuAdmin = "vu-admin";
    public const string VuViewer = "vu-viewer";
    public const string KaunasAdmin = "kaunas-admin";
    public const string KaunasViewer = "kaunas-viewer";

    private const int Apple = 1;
    private const int Microsoft = 2;
    private const int Nvidia = 3;
    private const int Tesla = 4;
    private const int Amazon = 5;

    public static readonly Organization[] Organizations =
    [
        new() { Id = VuOrganizationId, Name = "Investavimo klubas VU", MinImportanceScore = 1 },
        new() { Id = KaunasOrganizationId, Name = "Kauno investuotojai", MinImportanceScore = 1 }
    ];

    public static readonly User[] Users =
    [
        CreateUser(1, VuAdmin, VuOrganizationId, UserRole.Admin,
            "AQAAAAIAAYagAAAAEEZU59VDEwL4Xrz4shiYDEiw81GZRWrDbbRJlcvjD/6jNPOjaAz+eK2qOuH3uxub7g=="),
        CreateUser(2, VuViewer, VuOrganizationId, UserRole.Viewer,
            "AQAAAAIAAYagAAAAEHLG/eTwgrtiz9hBItSYZMaue2R8G1WESL8B1aQiDAtN1fdJY9D4kilykhPLLEqkow=="),
        CreateUser(3, KaunasAdmin, KaunasOrganizationId, UserRole.Admin,
            "AQAAAAIAAYagAAAAEPN3GhUhRQiyqe7Vb7LHbfOlMkVXJtag0VueNVvMlF1CJU+FT+KYHTI1ZuQiZk2rrw=="),
        CreateUser(4, KaunasViewer, KaunasOrganizationId, UserRole.Viewer,
            "AQAAAAIAAYagAAAAEMq6SABczMqk5RqeU/hwfTIPAvZ4s4ZNTh+ZqoGN8jrJjMtUjeBV5nQYZo1HcVMI1A==")
    ];

    public static readonly OrganizationCompany[] FollowedCompanies =
    [
        new() { OrganizationId = VuOrganizationId, CompanyId = Apple },
        new() { OrganizationId = VuOrganizationId, CompanyId = Microsoft },
        new() { OrganizationId = VuOrganizationId, CompanyId = Nvidia },
        new() { OrganizationId = KaunasOrganizationId, CompanyId = Apple },
        new() { OrganizationId = KaunasOrganizationId, CompanyId = Tesla },
        new() { OrganizationId = KaunasOrganizationId, CompanyId = Amazon }
    ];

    private static User CreateUser(int id, string username, int organizationId, UserRole role, string passwordHash) =>
        new()
        {
            Id = id,
            Username = username,
            OrganizationId = organizationId,
            Role = role,
            PasswordHash = passwordHash
        };
}
