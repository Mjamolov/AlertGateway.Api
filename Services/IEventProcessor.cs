using AlertGateway.Api.v1.Models;

namespace AlertGateway.Api.v1.Services;

public interface IEventProcessor
{
    Task<EventProcessingResult> ProcessAsync(EventDto eventDto, string rawBody, HttpRequest request, CancellationToken ct);
}

public sealed record EventProcessingResult(
    string Status,
    IReadOnlyList<string> Routes,
    long? LogId = null
);

