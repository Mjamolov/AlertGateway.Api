using System.Text;
using System.Text.Json;
using AlertGateway.Api.v1.Data;
using AlertGateway.Api.v1.Data.Entities;
using AlertGateway.Api.v1.Models;
using AlertGateway.Api.v1.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlertGateway.Api.v1.Services;

/// <summary>
/// Service responsible for processing incoming alert events
/// </summary>
public sealed class EventProcessor : IEventProcessor
{
    private readonly AlertsDb _db;
    private readonly IDedupStore _dedupStore;
    private readonly IRouteService _routeService;
    private readonly DispatchQueue _queue;
    private readonly IOptions<DedupOptions> _dedupOptions;
    private readonly ILogger<EventProcessor> _logger;

    public EventProcessor(
        AlertsDb db,
        IDedupStore dedupStore,
        IRouteService routeService,
        DispatchQueue queue,
        IOptions<DedupOptions> dedupOptions,
        ILogger<EventProcessor> logger)
    {
        _db = db;
        _dedupStore = dedupStore;
        _routeService = routeService;
        _queue = queue;
        _dedupOptions = dedupOptions;
        _logger = logger;
    }

    public async Task<EventProcessingResult> ProcessAsync(
        EventDto eventDto,
        string rawBody,
        HttpRequest request,
        CancellationToken ct)
    {
        var apiKey = ExtractApiKey(request);
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new UnauthorizedAccessException("API key is required");
        }

        var project = await _db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ApiKey == apiKey && p.Enabled, ct);

        if (project is null)
        {
            throw new UnauthorizedAccessException("Invalid API key");
        }

        eventDto.ProjectId = project.ProjectId;
        eventDto.ProjectName = project.Name;
        eventDto.Ts ??= DateTimeOffset.UtcNow;

        var log = await CreateAlertLogAsync(eventDto, rawBody, request, project, ct);

        var ttlSec = _dedupOptions.Value.TtlSeconds > 0 ? _dedupOptions.Value.TtlSeconds : 3600;
        var isDuplicate = !await _dedupStore.TryReserveAsync($"event:{eventDto.EventId}", TimeSpan.FromSeconds(ttlSec), ct);

        if (isDuplicate)
        {
            log.Status = "duplicate";
            await _db.SaveChangesAsync(ct);
            return new EventProcessingResult("duplicate", Array.Empty<string>(), log.Id);
        }

        var chatIds = await _routeService.GetChatIdsAsync(project, eventDto, ct);
        log.Routes = string.Join(",", chatIds);

        if (chatIds.Count == 0)
        {
            log.Status = "no_routes";
            await _db.SaveChangesAsync(ct);
            return new EventProcessingResult("no_routes", Array.Empty<string>(), log.Id);
        }

        _queue.Enqueue(new WorkItem(eventDto, log.Id, chatIds.ToList()));
        log.Status = "queued";
        await _db.SaveChangesAsync(ct);

        return new EventProcessingResult("queued", chatIds, log.Id);
    }

    private static string? ExtractApiKey(HttpRequest request)
    {
        var auth = request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(auth) || !auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return auth[7..];
    }

    private async Task<AlertLog> CreateAlertLogAsync(
        EventDto eventDto,
        string rawBody,
        HttpRequest request,
        Project project,
        CancellationToken ct)
    {
        var log = new AlertLog
        {
            ProjectDbId = project.Id,
            ProjectId = project.ProjectId,
            EventId = eventDto.EventId,
            Service = eventDto.Service,
            Env = eventDto.Env,
            Severity = eventDto.Severity,
            Title = eventDto.Title,
            Message = eventDto.Message,
            TagsJson = eventDto.Tags is null ? null : JsonSerializer.Serialize(eventDto.Tags),
            Ts = eventDto.Ts,
            ReceivedAt = DateTimeOffset.UtcNow,
            SourceIp = request.HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = request.Headers.UserAgent.ToString(),
            Status = "received",
            RawBody = rawBody
        };

        _db.AlertLogs.Add(log);
        await _db.SaveChangesAsync(ct);
        return log;
    }
}

