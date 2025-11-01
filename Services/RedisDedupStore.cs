using StackExchange.Redis;

namespace AlertGateway.Api.v1.Services;

/// <summary>
/// Redis-based implementation of deduplication store
/// </summary>
public sealed class RedisDedupStore : IDedupStore
{
    private readonly IDatabase _database;

    public RedisDedupStore(IConnectionMultiplexer connectionMultiplexer)
    {
        _database = connectionMultiplexer.GetDatabase();
    }

    public async Task<bool> TryReserveAsync(string key, TimeSpan ttl, CancellationToken ct)
    {
        var created = await _database.StringSetAsync(key, "1", expiry: ttl, when: When.NotExists);
        return created;
    }
}
