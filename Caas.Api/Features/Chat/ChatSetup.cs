using Caas.Abstractions.Chat;
using Caas.Application.Features.Chat;
using Caas.Application.Features.Chat.PersistMessage;
using Caas.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using StackExchange.Redis;

namespace Caas.Api.Features.Chat;

public static class ChatSetup
{
    public const string RedisConnectionStringName = "Redis";

    public static IServiceCollection AddChatFeature(this IServiceCollection services, IConfiguration configuration)
    {
        var signalR = services.AddSignalR();

        // Without Redis, delivery only reaches clients on this instance — fine for tests and single-node dev.
        if (configuration.GetConnectionString(RedisConnectionStringName) is { Length: > 0 } redis)
            signalR.AddStackExchangeRedis(redis, options => options.Configuration.ChannelPrefix = RedisChannel.Literal("caas"));

        services.AddSingleton<IUserIdProvider, SubjectUserIdProvider>();
        services.AddSingleton<IChatBroadcaster, SignalRChatBroadcaster>();
        services.AddQueueConsumer<ChatMessageSent, PersistChatMessageHandler>();
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, AcceptHubAccessTokenFromQuery);

        return services;
    }

    public static IEndpointRouteBuilder MapChatHub(this IEndpointRouteBuilder app)
    {
        app.MapHub<ChatHub>(ChatHub.Path);
        return app;
    }

    // Browsers cannot set headers on WebSocket/SSE requests, so SignalR sends the token as ?access_token=.
    private static void AcceptHubAccessTokenFromQuery(JwtBearerOptions options)
    {
        options.Events ??= new JwtBearerEvents();
        options.Events.OnMessageReceived = context =>
        {
            if (context.HttpContext.Request.Path.StartsWithSegments(ChatHub.Path))
                context.Token ??= context.Request.Query["access_token"];

            return Task.CompletedTask;
        };
    }
}
