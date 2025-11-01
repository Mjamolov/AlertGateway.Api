using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using AlertGateway.Api.v1.Models;
using AlertGateway.Api.v1.Options;
using Microsoft.Extensions.Options;

namespace AlertGateway.Api.v1.Services;

/// <summary>
/// Service responsible for sending alert messages via Telegram Bot API
/// </summary>
public sealed class TelegramSender
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<TelegramOptions> _options;
    private readonly ILogger<TelegramSender> _logger;

    private const int MaxMessageLength = 4096;
    private const string TelegramApiBaseUrl = "https://api.telegram.org/bot";

    public TelegramSender(
        IHttpClientFactory httpClientFactory,
        IOptions<TelegramOptions> options,
        ILogger<TelegramSender> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
        _logger = logger;
    }

    public async Task<bool> SendAsync(EventDto eventDto, IEnumerable<string> chatIds, CancellationToken ct)
    {
        var token = _options.Value.BotToken;
        var chats = NormalizeChatIds(chatIds);

        if (string.IsNullOrWhiteSpace(token) || chats.Length == 0)
        {
            _logger.LogWarning("Telegram not configured: token or chat list is empty");
            return false;
        }

        var message = FormatMessage(eventDto);
        var messageParts = SplitMessage(message, MaxMessageLength).ToArray();

        var client = _httpClientFactory.CreateClient("tg");
        var apiUrl = $"{TelegramApiBaseUrl}{token}/sendMessage";

        var anySuccess = false;
        foreach (var chatId in chats)
        {
            foreach (var part in messageParts)
            {
                var success = await SendMessagePartAsync(client, apiUrl, chatId, part, ct);
                anySuccess |= success;
            }
        }

        return anySuccess;
    }

    private static string[] NormalizeChatIds(IEnumerable<string>? chatIds)
    {
        return (chatIds ?? Array.Empty<string>())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct()
            .ToArray();
    }

    private static string FormatMessage(EventDto eventDto)
    {
        var projectName = string.IsNullOrWhiteSpace(eventDto.ProjectName)
            ? eventDto.ProjectId
            : eventDto.ProjectName;

        var severity = eventDto.Severity?.ToUpperInvariant() ?? "UNKNOWN";
        var header = $"[{severity}][{eventDto.Env}][{eventDto.Service}] {eventDto.Title}";

        var tags = eventDto.Tags?.Any() == true
            ? string.Join("  ", eventDto.Tags.Select(kv => $"{kv.Key}={kv.Value}"))
            : string.Empty;

        var timestamp = (eventDto.Ts ?? DateTimeOffset.UtcNow).ToString("u");
        var footer = $"project={projectName} ({eventDto.ProjectId}) at {timestamp}";

        return string.IsNullOrEmpty(tags)
            ? $"{header}\n{eventDto.Message}\n{footer}"
            : $"{header}\n{eventDto.Message}\n{tags}\n{footer}";
    }

    private async Task<bool> SendMessagePartAsync(
        HttpClient client,
        string apiUrl,
        string chatId,
        string text,
        CancellationToken ct)
    {
        try
        {
            var payload = new
            {
                chat_id = chatId,
                text,
                disable_web_page_preview = true
            };

            var jsonOptions = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
            };

            using var response = await client.PostAsJsonAsync(apiUrl, payload, jsonOptions, ct);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning(
                    "Telegram API error. ChatId={ChatId}, Status={Status}, Response={Response}",
                    chatId, response.StatusCode, errorBody);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Telegram message. ChatId={ChatId}", chatId);
            return false;
        }
    }

    private static IEnumerable<string> SplitMessage(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text))
        {
            yield break;
        }

        for (var i = 0; i < text.Length; i += maxLength)
        {
            var length = Math.Min(maxLength, text.Length - i);
            yield return text.Substring(i, length);
        }
    }
}