using System.Text.Json.Serialization;
using Caas.Api.Auth;
using Caas.Api.Cors;
using Caas.Api.Features.Chat;
using Caas.Application;
using Caas.Infrastructure;
using Caas.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddChatFeature(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddCaasAuthorization();
builder.Services.AddBrowserClientCors(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
    await app.Services.InitializeDevelopmentDatabaseAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseBrowserClientCors(app.Configuration);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapChatHub();

app.Run();

// Exposes the entry point to WebApplicationFactory in integration tests.
public partial class Program;
