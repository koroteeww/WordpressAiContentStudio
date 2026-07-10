using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace WpAiContentStudio.Services;

public interface IWordPressPublishService
{
    Task<(bool Success, int? PostId, string? Error)> CreateDraftAsync(string baseUrl, string username, string appPassword, string contentType, string title, string content, CancellationToken cancellationToken = default);
    Task<(bool Success, int? PostId, string? Error)> UpdateDraftAsync(string baseUrl, string username, string appPassword, string contentType, int postId, string title, string content, CancellationToken cancellationToken = default);

    // Legacy post-only helpers (kept for compatibility)
    Task<(bool Success, int? PostId, string? Error)> CreateDraftPostAsync(string baseUrl, string username, string appPassword, string title, string content, CancellationToken cancellationToken = default);
    Task<(bool Success, int? PostId, string? Error)> UpdateDraftPostAsync(string baseUrl, string username, string appPassword, int postId, string title, string content, CancellationToken cancellationToken = default);
}

public class WordPressPublishService : IWordPressPublishService
{
    private readonly IWpClientFactory _clientFactory;
    private readonly ILogger<WordPressPublishService> _logger;

    public WordPressPublishService(IWpClientFactory clientFactory, ILogger<WordPressPublishService> logger)
    {
        _clientFactory = clientFactory;
        _logger = logger;
    }

    public Task<(bool Success, int? PostId, string? Error)> CreateDraftAsync(string baseUrl, string username, string appPassword, string contentType, string title, string content, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(contentType);
        return SendAsync(baseUrl, username, appPassword, path, title, content, cancellationToken);
    }

    public Task<(bool Success, int? PostId, string? Error)> UpdateDraftAsync(string baseUrl, string username, string appPassword, string contentType, int postId, string title, string content, CancellationToken cancellationToken = default)
    {
        var path = $"{ResolvePath(contentType)}/{postId}";
        return SendAsync(baseUrl, username, appPassword, path, title, content, cancellationToken);
    }

    public Task<(bool Success, int? PostId, string? Error)> CreateDraftPostAsync(string baseUrl, string username, string appPassword, string title, string content, CancellationToken cancellationToken = default)
    {
        return CreateDraftAsync(baseUrl, username, appPassword, "post", title, content, cancellationToken);
    }

    public Task<(bool Success, int? PostId, string? Error)> UpdateDraftPostAsync(string baseUrl, string username, string appPassword, int postId, string title, string content, CancellationToken cancellationToken = default)
    {
        return UpdateDraftAsync(baseUrl, username, appPassword, "post", postId, title, content, cancellationToken);
    }

    private static string ResolvePath(string contentType)
    {
        var ct = contentType?.ToLowerInvariant();
        return ct switch
        {
            "page" => "/wp-json/wp/v2/pages",
            _ => "/wp-json/wp/v2/posts"
        };
    }

    private async Task<(bool Success, int? PostId, string? Error)> SendAsync(string baseUrl, string username, string appPassword, string path, string title, string content, CancellationToken cancellationToken)
    {
        var correlationId = Guid.NewGuid().ToString("N")[..8];
        try
        {
            _logger.LogInformation("WP publish {CorrelationId}: preparing request baseUrl={BaseUrl} path={Path} username={Username} titleLength={TitleLength} contentLength={ContentLength}",
                correlationId,
                baseUrl,
                path,
                Mask(username),
                title?.Length ?? 0,
                content?.Length ?? 0);

            var client = _clientFactory.Create(baseUrl, username, appPassword);

            _logger.LogInformation("WP publish {CorrelationId}: HttpClient configured base={BaseAddress} authScheme={AuthScheme} hasAuthParam={HasAuthParam}",
                correlationId,
                client.BaseAddress,
                client.DefaultRequestHeaders.Authorization?.Scheme,
                !string.IsNullOrWhiteSpace(client.DefaultRequestHeaders.Authorization?.Parameter));

            var payload = new
            {
                title,
                content,
                status = "draft"
            };

            var json = JsonConvert.SerializeObject(payload);
            using var stringContent = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await client.PostAsync(path, stringContent, cancellationToken);

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("WP publish {CorrelationId}: request failed status={Status} reason={Reason} bodyPreview={BodyPreview}",
                    correlationId,
                    (int)response.StatusCode,
                    response.ReasonPhrase,
                    Truncate(body, 2000));

                var message = $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}. Body: {body}";
                return (false, null, message);
            }

            try
            {
                var jsonObj = JObject.Parse(body);
                var id = jsonObj["id"]?.Value<int?>();
                if (id == null)
                {
                    _logger.LogError("WP publish {CorrelationId}: response missing id bodyPreview={BodyPreview}", correlationId, Truncate(body, 2000));
                    return (false, null, "WordPress response missing post ID.");
                }

                _logger.LogInformation("WP publish {CorrelationId}: success postId={PostId}", correlationId, id);
                return (true, id, null);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "WP publish {CorrelationId}: unable to parse response bodyPreview={BodyPreview}", correlationId, Truncate(body, 2000));
                return (false, null, $"Unable to parse WordPress response: {ex.Message}. Body: {body}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "WP publish {CorrelationId}: exception {Message}", correlationId, ex.Message);
            return (false, null, ex.Message);
        }
    }

    private static string Mask(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Length switch
        {
            1 => "*",
            2 => "**",
            _ => string.Concat(value[0], "***", value[^1])
        };
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value.Length <= maxLength)
        {
            return value;
        }

        return value[..maxLength] + "...(truncated)";
    }
}
