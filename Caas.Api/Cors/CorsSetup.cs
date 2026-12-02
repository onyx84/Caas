namespace Caas.Api.Cors;

/// <summary>
/// Lets browser clients on other origins call the API and the chat hub. Origins come from
/// <c>Cors:AllowedOrigins</c>; with none configured, CORS stays off and cross-origin calls are blocked.
/// </summary>
public static class CorsSetup
{
    public const string AllowedOriginsKey = "Cors:AllowedOrigins";
    private const string PolicyName = "BrowserClients";

    public static IServiceCollection AddBrowserClientCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = AllowedOrigins(configuration);
        if (origins.Length == 0)
            return services;

        // SignalR negotiates with credentials, so origins must be explicit (no wildcard).
        return services.AddCors(options => options.AddPolicy(PolicyName, policy => policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));
    }

    public static IApplicationBuilder UseBrowserClientCors(this IApplicationBuilder app, IConfiguration configuration) =>
        AllowedOrigins(configuration).Length == 0 ? app : app.UseCors(PolicyName);

    private static string[] AllowedOrigins(IConfiguration configuration) =>
        configuration.GetSection(AllowedOriginsKey).Get<string[]>() ?? [];
}
