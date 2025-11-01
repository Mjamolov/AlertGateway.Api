using System.Security.Cryptography;
using System.Text;
using AlertGateway.Api.v1.Data;
using AlertGateway.Api.v1.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlertGateway.Api.v1.Services;

/// <summary>
/// Implementation of project authentication and signature validation
/// </summary>
public sealed class ProjectAuthService : IProjectAuthService
{
    private readonly AlertsDb _db;
    private readonly ILogger<ProjectAuthService> _logger;

    public ProjectAuthService(AlertsDb db, ILogger<ProjectAuthService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<Project?> ValidateApiKeyAsync(string apiKey, CancellationToken ct)
    {
        return await _db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ApiKey == apiKey && p.Enabled, ct);
    }

    public bool ValidateSignature(string signature, string rawBody, string apiKey)
    {
        var provided = signature;
        var idx = provided.IndexOf("sha256=", StringComparison.OrdinalIgnoreCase);
        var hex = idx >= 0 ? provided[(idx + 7)..] : provided;

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(apiKey));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();

        var ba = Encoding.ASCII.GetBytes(hex);
        var bb = Encoding.ASCII.GetBytes(expected);
        return CryptographicOperations.FixedTimeEquals(ba, bb);
    }
}

