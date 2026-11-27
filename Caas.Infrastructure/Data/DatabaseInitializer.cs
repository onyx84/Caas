using Caas.Infrastructure.Data.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Caas.Infrastructure.Data;

public static class DatabaseInitializer
{
    /// <summary>Applies pending migrations and seeds development data. Intended for local/dev environments only.</summary>
    public static async Task InitializeDevelopmentDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        await provider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync(cancellationToken);
        await provider.GetRequiredService<DevelopmentDataSeeder>().SeedAsync(cancellationToken);
    }
}
