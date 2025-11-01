using AlertGateway.Api.v1.Data;
using AlertGateway.Api.v1.Data.Entities;
using AlertGateway.Api.v1.Models;
using AlertGateway.Api.v1.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlertGateway.Api.v1.Services;

/// <summary>
/// Service for resolving notification routes based on event criteria
/// </summary>
public interface IRouteService
{
    Task<IReadOnlyList<string>> GetChatIdsAsync(Project project, EventDto eventDto, CancellationToken ct);
}

public sealed class RouteService : IRouteService
{
    private readonly AlertsDb _db;
    private readonly IOptions<TelegramOptions> _telegramOptions;
    private readonly ILogger<RouteService> _logger;

    public RouteService(
        AlertsDb db,
        IOptions<TelegramOptions> telegramOptions,
        ILogger<RouteService> logger)
    {
        _db = db;
        _telegramOptions = telegramOptions;
        _logger = logger;
    }

    public async Task<IReadOnlyList<string>> GetChatIdsAsync(Project project, EventDto eventDto, CancellationToken ct)
    {
        var routes = await _db.NotificationRoutes
            .Where(r => r.ProjectDbId == project.Id
                     && (r.Env == null || r.Env == eventDto.Env)
                     && (r.Service == null || r.Service == eventDto.Service)
                     && (r.Severity == null || r.Severity == eventDto.Severity))
            .ToListAsync(ct);

        var chatIds = routes
            .SelectMany(r => (r.ChatIdsCsv ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Distinct()
            .ToList();

        if (chatIds.Count == 0)
        {
            var fallback = _telegramOptions.Value.ChatId;
            if (!string.IsNullOrWhiteSpace(fallback))
            {
                chatIds.AddRange(fallback
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => s.Trim()));
            }
        }

        return chatIds;
    }
}

