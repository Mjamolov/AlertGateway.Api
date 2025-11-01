namespace AlertGateway.Api.v1.Data.Entities;

public class AlertLog
{
    public long Id { get; set; }

    public int ProjectDbId { get; set; }
    public string ProjectId { get; set; } = default!;
    public string EventId { get; set; } = default!;
    public string Service { get; set; } = default!;
    public string Env { get; set; } = default!;
    public string Severity { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string Message { get; set; } = default!;
    public string? TagsJson { get; set; }
    public DateTimeOffset? Ts { get; set; }

    public DateTimeOffset ReceivedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? SourceIp { get; set; }
    public string? UserAgent { get; set; }

    public string Status { get; set; } = "received";
    public string? Routes { get; set; }
    public string RawBody { get; set; } = default!;
}