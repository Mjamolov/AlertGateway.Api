using System.Collections.Concurrent;

namespace AlertGateway.Api.v1.Services;

/// <summary>
/// In-memory implementation of deduplication store with periodic cleanup
/// </summary>
public sealed class MemoryDedupStore : IDedupStore, IDisposable
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _store = new();
    private readonly Timer _cleanupTimer;
    private readonly ILogger<MemoryDedupStore>? _logger;

    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(5);

    public MemoryDedupStore(ILogger<MemoryDedupStore>? logger = null)
    {
        _logger = logger;
        _cleanupTimer = new Timer(PerformCleanup, null, CleanupInterval, CleanupInterval);
    }

    public Task<bool> TryReserveAsync(string key, TimeSpan ttl, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        CleanupExpired(now);

        var expiresAt = now.Add(ttl);
        var added = _store.TryAdd(key, expiresAt);

        if (!added && _store.TryGetValue(key, out var existingExpiry))
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(added);
    }

    private void CleanupExpired(DateTimeOffset now)
    {
        var expiredKeys = _store
            .Where(kv => kv.Value < now)
            .Select(kv => kv.Key)
            .ToList();

        foreach (var key in expiredKeys)
        {
            _store.TryRemove(key, out _);
        }

        if (expiredKeys.Count > 0)
        {
            _logger?.LogDebug("Cleaned up {Count} expired deduplication keys", expiredKeys.Count);
        }
    }

    private void PerformCleanup(object? state)
    {
        CleanupExpired(DateTimeOffset.UtcNow);
    }

    public void Dispose()
    {
        _cleanupTimer?.Dispose();
    }
}