using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EliteStroy.Bot.Bot;

public sealed class TelegramApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TelegramApiClient> _logger;
    private readonly string _baseUrl;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public TelegramApiClient(HttpClient httpClient, IConfiguration configuration, ILogger<TelegramApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        var token = configuration["Bot:Token"];
        if (string.IsNullOrWhiteSpace(token) || token.Contains("PASTE_YOUR", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Укажите Telegram bot token в src/EliteStroy.Bot/appsettings.json");
        }

        _baseUrl = $"https://api.telegram.org/bot{token}/";
    }

    public async Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(long offset, CancellationToken cancellationToken)
    {
        var url = $"{_baseUrl}getUpdates?offset={offset}&timeout=25";
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Telegram getUpdates error: {Payload}", payload);
            return Array.Empty<TelegramUpdate>();
        }

        var telegramResponse = JsonSerializer.Deserialize<TelegramResponse<List<TelegramUpdate>>>(payload, JsonOptions);
        return telegramResponse?.Result ?? new List<TelegramUpdate>();
    }

    public async Task SendMessageAsync(long chatId, string text, object? replyMarkup = null, CancellationToken cancellationToken = default)
    {
        var body = new
        {
            chat_id = chatId,
            text,
            parse_mode = "HTML",
            reply_markup = replyMarkup
        };

        await PostAsync("sendMessage", body, cancellationToken);
    }

    public async Task SendPhotoAsync(long chatId, string photoFileId, string caption, object? replyMarkup = null, CancellationToken cancellationToken = default)
    {
        var body = new
        {
            chat_id = chatId,
            photo = photoFileId,
            caption,
            parse_mode = "HTML",
            reply_markup = replyMarkup
        };

        await PostAsync("sendPhoto", body, cancellationToken);
    }

    private async Task PostAsync(string method, object body, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsJsonAsync(_baseUrl + method, body, JsonOptions, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Telegram {Method} error: {Payload}", method, payload);
        }
    }
}
