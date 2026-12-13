namespace ProjectSystem.Api.Features.Projects;

public interface IProjectQueryService
{
    Task<ProjectPageResponse> ListAsync(int? limit, string? cursor, CancellationToken cancellationToken);
}
