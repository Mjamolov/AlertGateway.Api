namespace AlertGateway.Api.v1.Data.Entities;

public class NotificationRoute
{
    public int Id { get; set; }
    public int ProjectDbId { get; set; }

    public string? Env { get; set; }
    public string? Service { get; set; }
    public string? Severity { get; set; }

    public string ChatIdsCsv { get; set; } = default!;
}