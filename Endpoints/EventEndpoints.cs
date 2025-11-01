using System.Diagnostics;
using System.Text;
using System.Text.Json;
using AlertGateway.Api.v1.Data;
using AlertGateway.Api.v1.Models;
using AlertGateway.Api.v1.Services;
using Microsoft.Extensions.Logging;

namespace AlertGateway.Api.v1.Endpoints;

/// <summary>
/// Endpoints for event processing and alert management
/// </summary>
public static class EventEndpoints
{
    /// <summary>
    /// Maps event-related endpoints to the route builder
    /// </summary>
    public static IEndpointRouteBuilder MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/events", HandleEventAsync)
            .Produces<EventResponse>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status500InternalServerError)
            .WithTags("Events");

        return app;
    }

    private static async Task<IResult> HandleEventAsync(
        HttpRequest request,
        IEventProcessor processor,
        IProjectAuthService authService,
        ILoggerFactory loggerFactory,
        CancellationToken ct)
    {
        try
        {
            var rawBody = await ReadRequestBodyAsync(request);
            if (string.IsNullOrEmpty(rawBody))
            {
                return Results.BadRequest(new { error = "empty_body" });
            }

            var eventDto = JsonSerializer.Deserialize<EventDto>(
                rawBody,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (eventDto is null)
            {
                return Results.BadRequest(new { error = "invalid_json" });
            }

            var validationResult = eventDto.Validate();
            if (!validationResult.ok)
            {
                return Results.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["field"] = new[] { validationResult.reason ?? "validation_failed" }
                    });
            }

            var apiKey = ExtractApiKey(request);
            if (string.IsNullOrEmpty(apiKey))
            {
                return Results.Unauthorized();
            }

            var project = await authService.ValidateApiKeyAsync(apiKey, ct);
            if (project is null)
            {
                return Results.Unauthorized();
            }

            if (request.Headers.TryGetValue("X-Event-Signature", out var signatureHeader))
            {
                if (!authService.ValidateSignature(signatureHeader.ToString(), rawBody, project.ApiKey))
                {
                    return Results.Unauthorized();
                }
            }

            var result = await processor.ProcessAsync(eventDto, rawBody, request, ct);
            var response = new EventResponse(result.Status, result.Routes);

            return Results.Accepted(value: response);
        }
        catch (UnauthorizedAccessException ex)
        {
            var logger = loggerFactory.CreateLogger(typeof(EventEndpoints));
            logger.LogWarning(ex, "Unauthorized access attempt");
            return Results.Unauthorized();
        }
        catch (Exception ex)
        {
            var logger = loggerFactory.CreateLogger(typeof(EventEndpoints));
            var requestId = Activity.Current?.Id ?? request.HttpContext.TraceIdentifier;
            logger.LogError(ex, "Failed to process event. RequestId={RequestId}", requestId);
            return Results.Problem(
                detail: $"internal_error (see logs). requestId={requestId}",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private static async Task<string> ReadRequestBodyAsync(HttpRequest request)
    {
        request.EnableBuffering();
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        request.Body.Position = 0;
        return body;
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
}