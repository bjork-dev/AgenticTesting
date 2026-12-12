namespace ProjectSystem.Api.Features.Projects;

/// <summary>A bounded page of projects.</summary>
public sealed record ProjectPageResponse(IReadOnlyList<ProjectResponse> Items, string? NextCursor);
