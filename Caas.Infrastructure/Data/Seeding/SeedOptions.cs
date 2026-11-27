namespace Caas.Infrastructure.Data.Seeding;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>Password given to every seeded development user.</summary>
    public string? UserPassword { get; set; }
}
