using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Json;
using ProjectSystem.Api.Features.Health;
using ProjectSystem.Api.Features.Projects;
using ProjectSystem.Api.Middleware;
using ProjectSystem.Api.Services;
using ProjectSystem.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("ProjectSystem");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("ConnectionStrings:ProjectSystem must be configured.");
}

var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("At least one explicit local frontend origin must be configured.");
}

builder.WebHost.ConfigureKestrel(server => server.ListenLocalhost(5000));
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddCors(options => options.AddPolicy(
    "LocalFrontend",
    policy => policy
        .WithOrigins(allowedOrigins)
        .WithMethods("GET", "HEAD", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
        .WithHeaders("Content-Type", "If-Match", "Idempotency-Key")));
builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    options.SerializerOptions.PropertyNameCaseInsensitive = false;
    options.SerializerOptions.AllowDuplicateProperties = false;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});
builder.Services.AddOpenApi();
builder.Services.AddProjectSystemInfrastructure(connectionString);
builder.Services.AddScoped<IDatabaseReadinessProbe, SqlServerReadinessProbe>();
builder.Services.AddScoped<IProjectQueryService, ProjectQueryService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<LocalRequestPolicyMiddleware>();
app.UseCors("LocalFrontend");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health/live", () => TypedResults.Ok(new LivenessResponse("alive")))
    .WithName("GetLiveness")
    .WithSummary("Check that the API process is responsive")
    .Produces<LivenessResponse>();

var api = app.MapGroup("/api/v1");
api.MapHealthEndpoints();
api.MapProjectEndpoints();

app.Run();

public partial class Program
{
}
