using Microsoft.AspNetCore.Http.HttpResults;

namespace ProjectSystem.Api.Features.Health;

public static class HealthEndpoints
{
    public static RouteGroupBuilder MapHealthEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet(
                "/health/ready",
                async Task<Results<Ok<ReadinessResponse>, ProblemHttpResult>> (
                    IDatabaseReadinessProbe readinessProbe,
                    CancellationToken cancellationToken) =>
                {
                    if (!await readinessProbe.IsReadyAsync(cancellationToken))
                    {
                        return TypedResults.Problem(
                            title: "Service unavailable",
                            detail: "The database is unavailable.",
                            statusCode: StatusCodes.Status503ServiceUnavailable,
                            extensions: new Dictionary<string, object?> { ["code"] = "database_unavailable" });
                    }

                    return TypedResults.Ok(new ReadinessResponse("ready"));
                })
            .WithName("GetReadiness")
            .WithSummary("Check that the API can reach SQL Server")
            .WithDescription("Returns a sanitized readiness result without exposing database connection details.")
            .Produces<ReadinessResponse>()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return api;
    }
}
