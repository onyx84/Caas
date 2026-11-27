using Caas.Abstractions.Auth;
using Caas.Abstractions.Data;
using Caas.Application;
using Caas.Application.Features.Auth;
using Caas.Domain.Entities;
using Caas.Infrastructure;
using Caas.Infrastructure.Auth;
using Caas.Infrastructure.Data;
using Caas.Infrastructure.Data.Seeding;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Caas.Tests.TestSupport;

/// <summary>The real Core + Identity + token wiring over an isolated in-memory database.</summary>
internal sealed class AuthTestHost : IAsyncDisposable
{
    public const string Password = "Test-Passw0rd!";

    public static readonly JwtOptions Jwt = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SigningKey = "test-signing-key-that-is-at-least-32-bytes-long"
    };

    private readonly ServiceProvider _services;

    public AuthTestHost(string? seedPassword = null)
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<TimeProvider>(Clock)
            .AddSingleton(Options.Create(Jwt))
            .AddSingleton(Options.Create(new SeedOptions { UserPassword = seedPassword }))
            .AddSingleton<IAccessTokenGenerator, JwtAccessTokenGenerator>()
            .AddScoped<DevelopmentDataSeeder>()
            .AddDbContext<ApplicationDbContext>(options => options
                .UseInMemoryDatabase(databaseName)
                .AddInterceptors(new AuditingInterceptor(Clock)));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());
        services.AddIdentity();
        services.AddApplication();

        _services = services.BuildServiceProvider();
    }

    // Real "now" so issued JWTs pass lifetime validation; tests move it forward to simulate expiry.
    public FixedTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    public async Task SendAsync(IRequest request)
    {
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    public async Task<T> WithScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public Task<T> QueryAsync<T>(Func<ApplicationDbContext, Task<T>> query) =>
        WithScopeAsync(provider => query(provider.GetRequiredService<ApplicationDbContext>()));

    public Task<ApplicationUser> CreateUserAsync(string userName, string organizationName = "Acme") =>
        WithScopeAsync(async provider =>
        {
            var organization = new Organization { Id = Guid.NewGuid(), Name = organizationName };
            var dbContext = provider.GetRequiredService<ApplicationDbContext>();
            dbContext.Organizations.Add(organization);
            await dbContext.SaveChangesAsync();

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = userName,
                Email = $"{userName}@example.test",
                OrganizationId = organization.Id
            };
            var result = await provider.GetRequiredService<UserManager<ApplicationUser>>().CreateAsync(user, Password);
            Assert.True(result.Succeeded, string.Join(" ", result.Errors.Select(e => e.Description)));
            return user;
        });

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
