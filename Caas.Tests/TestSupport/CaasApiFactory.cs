using System.Net.Http.Json;
using Caas.Abstractions.Messaging;
using Caas.Api.Features.Chat;
using Caas.Application.Features.Auth;
using Caas.Domain.Entities;
using Caas.Infrastructure.Data;
using Caas.Infrastructure.Data.Seeding;
using Caas.Infrastructure.Messaging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Caas.Tests.TestSupport;

/// <summary>
/// Hosts the real API in-process with an in-memory database. RabbitMQ is replaced by
/// <see cref="InProcessMessagePublisher"/>, so a sent message flows through the real persistence handler and hub.
/// </summary>
public sealed class CaasApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Issuer", AuthTestHost.Jwt.Issuer);
        builder.UseSetting("Jwt:Audience", AuthTestHost.Jwt.Audience);
        builder.UseSetting("Jwt:SigningKey", AuthTestHost.Jwt.SigningKey);
        builder.UseSetting("Seed:UserPassword", AuthTestHost.Password);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>((provider, options) => options
                .UseInMemoryDatabase(_databaseName)
                .AddInterceptors(provider.GetRequiredService<AuditingInterceptor>()));

            services.RemoveAll<IMessagePublisher>();
            services.AddSingleton<IMessagePublisher, InProcessMessagePublisher>();

            var queueProcessors = services
                .Where(d => d.ServiceType == typeof(IHostedService) &&
                            d.ImplementationType is { IsGenericType: true } type &&
                            type.GetGenericTypeDefinition() == typeof(QueueProcessor<>))
                .ToList();
            queueProcessors.ForEach(d => services.Remove(d));
        });
    }

    /// <summary>Seeds the development data set (Acme: alice, bob; Globex: carol; one shared room).</summary>
    public async Task SeedDevelopmentDataAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DevelopmentDataSeeder>().SeedAsync();
    }

    public async Task<ApplicationUser> CreateUserAsync(string userName, string organizationName)
    {
        await using var scope = Services.CreateAsyncScope();
        var organization = new Organization { Id = Guid.NewGuid(), Name = organizationName };
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.Organizations.Add(organization);
        await dbContext.SaveChangesAsync();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = userName,
            Email = $"{userName}@example.test",
            OrganizationId = organization.Id
        };
        var result = await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
            .CreateAsync(user, AuthTestHost.Password);
        Assert.True(result.Succeeded);
        return user;
    }

    public async Task<AuthTokens> LoginAsync(string userName)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { userName, password = AuthTestHost.Password });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthTokens>())!;
    }

    /// <summary>A SignalR client over the test server's WebSockets, passing the token the way browsers must.</summary>
    public HubConnection CreateChatConnection(string? accessToken)
    {
        var query = accessToken is null ? string.Empty : $"?access_token={Uri.EscapeDataString(accessToken)}";
        var server = Server;

        return new HubConnectionBuilder()
            .WithUrl(new Uri(server.BaseAddress, ChatHub.Path + query), options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.SkipNegotiation = true;
                options.WebSocketFactory = async (context, cancellationToken) =>
                    await server.CreateWebSocketClient().ConnectAsync(context.Uri, cancellationToken);
            })
            .Build();
    }
}
