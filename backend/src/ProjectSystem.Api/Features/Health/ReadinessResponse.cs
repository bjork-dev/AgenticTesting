namespace ProjectSystem.Api.Features.Health;

/// <summary>Indicates that the API and its required database are ready.</summary>
public sealed record ReadinessResponse(string Status);

/// <summary>Indicates that the API process is responsive.</summary>
public sealed record LivenessResponse(string Status);
