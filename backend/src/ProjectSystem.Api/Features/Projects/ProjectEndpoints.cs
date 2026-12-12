using Microsoft.AspNetCore.Http.HttpResults;

namespace ProjectSystem.Api.Features.Projects;

public static class ProjectEndpoints
{
    public static RouteGroupBuilder MapProjectEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet(
                "/projects",
                async Task<Ok<ProjectPageResponse>> (
                    int? limit,
                    string? cursor,
                    IProjectQueryService projectQueryService,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await projectQueryService.ListAsync(limit, cursor, cancellationToken)))
            .WithName("ListProjects")
            .WithSummary("List projects")
            .WithDescription("Returns a bounded page ordered by creation time and stable project identity.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return api;
    }
}
