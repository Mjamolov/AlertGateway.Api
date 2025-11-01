namespace AlertGateway.Api.v1.Services;

/// <summary>
/// Interface for event deduplication storage
/// </summary>
public interface IDedupStore
{
    /// <summary>
    /// Attempts to reserve a key for the specified TTL. Returns true if the key was reserved, false if it already exists.
    /// </summary>
    Task<bool> TryReserveAsync(string key, TimeSpan ttl, CancellationToken ct);
}