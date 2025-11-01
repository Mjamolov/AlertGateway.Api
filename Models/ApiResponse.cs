namespace AlertGateway.Api.v1.Models;

public sealed record ApiResponse<T>(T Data, string? Error = null, string? RequestId = null);

public sealed record EventResponse(string Status, IReadOnlyList<string>? Routes = null);

