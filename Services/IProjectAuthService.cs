using AlertGateway.Api.v1.Data.Entities;

namespace AlertGateway.Api.v1.Services;

/// <summary>
/// Service for authenticating API requests and validating HMAC signatures
/// </summary>
public interface IProjectAuthService
{
    Task<Project?> ValidateApiKeyAsync(string apiKey, CancellationToken ct);
    bool ValidateSignature(string signature, string rawBody, string apiKey);
}

