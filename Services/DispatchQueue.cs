using System.Threading.Channels;
using AlertGateway.Api.v1.Models;

namespace AlertGateway.Api.v1.Services;

/// <summary>
/// Represents a work item to be processed by the dispatcher
/// </summary>
public record WorkItem(EventDto Event, long LogId, IReadOnlyList<string> ChatIds);

/// <summary>
/// Thread-safe queue for dispatching alert events to background workers
/// </summary>
public sealed class DispatchQueue
{
    private readonly Channel<WorkItem> _channel = Channel.CreateUnbounded<WorkItem>();

    public void Enqueue(WorkItem item)
    {
        if (!_channel.Writer.TryWrite(item))
        {
            throw new InvalidOperationException("Failed to enqueue work item");
        }
    }

    public IAsyncEnumerable<WorkItem> ReadAllAsync(CancellationToken ct)
    {
        return _channel.Reader.ReadAllAsync(ct);
    }
}