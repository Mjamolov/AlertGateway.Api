namespace AlertGateway.Api.v1.Models;

/// <summary>
/// Data transfer object for alert events
/// </summary>
public sealed class EventDto
{
    public string EventId { get; set; } = default!;
    public string ProjectId { get; set; } = default!;
    public string Service { get; set; } = default!;
    public string Env { get; set; } = default!;
    public string Severity { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string Message { get; set; } = default!;
    public Dictionary<string, string>? Tags { get; set; }
    public DateTimeOffset? Ts { get; set; }
    public string? ProjectName { get; set; }
}

/// <summary>
/// Extension methods for EventDto validation
/// </summary>
public static class EventDtoValidation
{
    /// <summary>
    /// Validates the event DTO and returns validation result
    /// </summary>
    public static (bool ok, string? reason) Validate(this EventDto eventDto)
    {
        if (string.IsNullOrWhiteSpace(eventDto.EventId))
            return (false, nameof(eventDto.EventId));

        if (string.IsNullOrWhiteSpace(eventDto.Service))
            return (false, nameof(eventDto.Service));

        if (string.IsNullOrWhiteSpace(eventDto.Env))
            return (false, nameof(eventDto.Env));

        if (string.IsNullOrWhiteSpace(eventDto.Severity))
            return (false, nameof(eventDto.Severity));

        if (string.IsNullOrWhiteSpace(eventDto.Title))
            return (false, nameof(eventDto.Title));

        if (string.IsNullOrWhiteSpace(eventDto.Message))
            return (false, nameof(eventDto.Message));

        return (true, null);
    }
}