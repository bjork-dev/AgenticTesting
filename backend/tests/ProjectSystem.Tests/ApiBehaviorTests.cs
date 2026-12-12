using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectSystem.Api.Features.Health;
using ProjectSystem.Api.Features.Projects;
using ProjectSystem.Api.Middleware;

namespace ProjectSystem.Tests;

public sealed class ApiBehaviorTests
{
    [Fact]
    public async Task Health_Liveness_ReturnsAliveWithoutUsingDatabaseProbe()
    {
        using var factory = new ApiTestFactory(isReady: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/live");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(body);
        Assert.Equal("alive", document.RootElement.GetProperty("status").GetString());
        Assert.Equal(0, factory.ReadinessProbe.Calls);
    }

    [Fact]
    public async Task Health_Readiness_WhenDatabaseIsAvailable_ReturnsReady()
    {
        using var factory = new ApiTestFactory(isReady: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(body);
        Assert.Equal("ready", document.RootElement.GetProperty("status").GetString());
        Assert.Equal(1, factory.ReadinessProbe.Calls);
    }

    [Fact]
    public async Task Health_Readiness_WhenDatabaseIsUnavailable_ReturnsSanitizedProblem()
    {
        using var factory = new ApiTestFactory(isReady: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(body);
        Assert.Equal(503, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Service unavailable", document.RootElement.GetProperty("title").GetString());
        Assert.Equal("The database is unavailable.", document.RootElement.GetProperty("detail").GetString());
        Assert.Equal("database_unavailable", document.RootElement.GetProperty("code").GetString());
        Assert.False(body.Contains("Server=127.0.0.1", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(1, factory.ReadinessProbe.Calls);
    }

    [Fact]
    public async Task ProjectsEndpoint_ZeroLimit_ReturnsValidationProblemDetails()
    {
        using var factory = new ApiTestFactory(isReady: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/projects?limit=0");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(body);
        Assert.Equal(400, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("about:blank", document.RootElement.GetProperty("type").GetString());
        Assert.Equal("Request validation failed", document.RootElement.GetProperty("title").GetString());
        Assert.Equal("invalid_request", document.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("ArgumentOutOfRangeException", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProjectsEndpoint_LimitAndCursor_ArePassedToQueryService()
    {
        var queryService = new RecordingProjectQueryService();
        using var factory = new ApiTestFactory(isReady: true, queryService: queryService);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/projects?limit=7&cursor=next-page-token");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(7, queryService.Limit);
        Assert.Equal("next-page-token", queryService.Cursor);
        using var document = JsonDocument.Parse(body);
        Assert.Empty(document.RootElement.GetProperty("items").EnumerateArray());
        Assert.False(document.RootElement.TryGetProperty("nextCursor", out _));
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    public async Task LocalRequestPolicy_LoopbackHosts_AllowNextMiddleware(string host)
    {
        var result = await InvokePolicyAsync(host, origin: null);

        Assert.Equal(StatusCodes.Status200OK, result.Context.Response.StatusCode);
        Assert.Equal(1, result.NextCalls);
        Assert.Equal(string.Empty, result.Body);
    }

    [Fact]
    public async Task LocalRequestPolicy_NonLoopbackHost_ReturnsBadRequestProblem()
    {
        var result = await InvokePolicyAsync("192.0.2.10", origin: null);

        Assert.Equal(StatusCodes.Status400BadRequest, result.Context.Response.StatusCode);
        Assert.Equal(0, result.NextCalls);
        using var document = JsonDocument.Parse(result.Body);
        Assert.Equal(400, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("untrusted_host", document.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task LocalRequestPolicy_AllowedOrigin_AllowsNextMiddleware()
    {
        var result = await InvokePolicyAsync("localhost", "http://LOCALHOST:4200");

        Assert.Equal(StatusCodes.Status200OK, result.Context.Response.StatusCode);
        Assert.Equal(1, result.NextCalls);
        Assert.Equal(string.Empty, result.Body);
    }

    [Fact]
    public async Task LocalRequestPolicy_UnlistedOrigin_ReturnsForbiddenProblem()
    {
        var result = await InvokePolicyAsync("localhost", "http://untrusted.example");

        Assert.Equal(StatusCodes.Status403Forbidden, result.Context.Response.StatusCode);
        Assert.Equal(0, result.NextCalls);
        using var document = JsonDocument.Parse(result.Body);
        Assert.Equal(403, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("untrusted_origin", document.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ApiExceptionHandler_ArgumentException_ReturnsSanitizedProblemDetails()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/projects";
        context.TraceIdentifier = "trace-safe-id";
        context.Response.Body = new MemoryStream();
        var handler = new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(
            context,
            new ArgumentException("database password must never appear in the response"),
            CancellationToken.None);
        var body = await ReadBodyAsync(context);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        using var document = JsonDocument.Parse(body);
        Assert.Equal("about:blank", document.RootElement.GetProperty("type").GetString());
        Assert.Equal("Request validation failed", document.RootElement.GetProperty("title").GetString());
        Assert.Equal(400, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("/api/v1/projects", document.RootElement.GetProperty("instance").GetString());
        Assert.Equal("invalid_request", document.RootElement.GetProperty("code").GetString());
        Assert.Equal("trace-safe-id", document.RootElement.GetProperty("traceId").GetString());
        Assert.Equal("One or more request values are invalid.", document.RootElement.GetProperty("detail").GetString());
        Assert.False(body.Contains("database password", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ApiExceptionHandler_NonArgumentException_DeclinesHandling()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var handler = new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(
            context,
            new InvalidOperationException("private implementation detail"),
            CancellationToken.None);

        Assert.False(handled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(0, context.Response.Body.Length);
    }

    private static async Task<(DefaultHttpContext Context, string Body, int NextCalls)> InvokePolicyAsync(
        string host,
        string? origin)
    {
        var context = new DefaultHttpContext();
        context.Request.Host = new HostString(host);
        context.Request.Path = "/api/v1/projects";
        if (origin is not null)
        {
            context.Request.Headers.Origin = origin;
        }

        context.Response.Body = new MemoryStream();
        var nextCalls = 0;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AllowedOrigins:0"] = "http://localhost:4200"
            })
            .Build();
        using var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();
        context.RequestServices = services;
        var middleware = new LocalRequestPolicyMiddleware(
            _ =>
            {
                nextCalls++;
                return Task.CompletedTask;
            },
            configuration);

        await middleware.InvokeAsync(context);
        var body = await ReadBodyAsync(context);
        return (context, body, nextCalls);
    }

    private static async Task<string> ReadBodyAsync(HttpContext context)
    {
        await context.Response.Body.FlushAsync();
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(
            context.Response.Body,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            bufferSize: 1024,
            leaveOpen: true);
        return await reader.ReadToEndAsync();
    }

    private sealed class ApiTestFactory(
        bool isReady,
        IProjectQueryService? queryService = null) : WebApplicationFactory<Program>
    {
        public FixedProbe ReadinessProbe { get; } = new(isReady);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            var testConfiguration = new Dictionary<string, string?>
            {
                ["ConnectionStrings:ProjectSystem"] =
                    "Server=127.0.0.1;Database=ProjectSystemTests;Integrated Security=true;TrustServerCertificate=true",
                ["AllowedOrigins:0"] = "http://localhost:4200"
            };
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(testConfiguration));
            foreach (var (key, value) in testConfiguration)
            {
                builder.UseSetting(key, value);
            }

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDatabaseReadinessProbe>();
                services.AddSingleton<IDatabaseReadinessProbe>(ReadinessProbe);
                if (queryService is not null)
                {
                    services.RemoveAll<IProjectQueryService>();
                    services.AddSingleton(queryService);
                }
            });
        }
    }

    private sealed class FixedProbe(bool isReady) : IDatabaseReadinessProbe
    {
        public int Calls { get; private set; }

        public Task<bool> IsReadyAsync(CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(isReady);
        }
    }

    private sealed class RecordingProjectQueryService : IProjectQueryService
    {
        public int? Limit { get; private set; }

        public string? Cursor { get; private set; }

        public Task<ProjectPageResponse> ListAsync(
            int? limit,
            string? cursor,
            CancellationToken cancellationToken)
        {
            Limit = limit;
            Cursor = cursor;
            return Task.FromResult(new ProjectPageResponse([], null));
        }
    }
}
