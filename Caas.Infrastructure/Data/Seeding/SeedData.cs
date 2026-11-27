namespace Caas.Infrastructure.Data.Seeding;

/// <summary>
/// Fixed development data: two organizations, two users in the first and one in the second,
/// one room shared by both organizations with all three users as members, and carol as an external user of Acme.
/// </summary>
public static class SeedData
{
    public static readonly SeedOrganization Acme = new(Guid.Parse("10000000-0000-0000-0000-000000000001"), "Acme Corporation");
    public static readonly SeedOrganization Globex = new(Guid.Parse("10000000-0000-0000-0000-000000000002"), "Globex Corporation");

    public static readonly SeedUser Alice = new(Guid.Parse("20000000-0000-0000-0000-000000000001"), "alice", "alice@acme.test", Acme.Id);
    public static readonly SeedUser Bob = new(Guid.Parse("20000000-0000-0000-0000-000000000002"), "bob", "bob@acme.test", Acme.Id);
    public static readonly SeedUser Carol = new(Guid.Parse("20000000-0000-0000-0000-000000000003"), "carol", "carol@globex.test", Globex.Id);

    public static readonly SeedRoom SharedRoom = new(
        Guid.Parse("30000000-0000-0000-0000-000000000001"),
        "Acme & Globex",
        OrganizationIds: [Acme.Id, Globex.Id],
        MemberUserIds: [Alice.Id, Bob.Id, Carol.Id]);

    /// <summary>carol (Globex) may chat 1:1 with Acme's members. External access is managed manually for now.</summary>
    public static readonly SeedExternalUser CarolAtAcme = new(Acme.Id, Carol.Id);

    public static IReadOnlyList<SeedOrganization> Organizations { get; } = [Acme, Globex];
    public static IReadOnlyList<SeedUser> Users { get; } = [Alice, Bob, Carol];
    public static IReadOnlyList<SeedRoom> Rooms { get; } = [SharedRoom];
    public static IReadOnlyList<SeedExternalUser> ExternalUsers { get; } = [CarolAtAcme];
}

public sealed record SeedExternalUser(Guid OrganizationId, Guid UserId);

public sealed record SeedOrganization(Guid Id, string Name);

public sealed record SeedUser(Guid Id, string UserName, string Email, Guid OrganizationId);

public sealed record SeedRoom(Guid Id, string Name, IReadOnlyList<Guid> OrganizationIds, IReadOnlyList<Guid> MemberUserIds);
