using System;
using Microsoft.Extensions.Logging;
using WordPressPCL;
using WordPressPCL.Models;
using WordPressPCL.Models.Exceptions;

namespace WpAiContentStudio.Services;

public interface IWordPressPclService
{
    Task<(bool Success, int? PostId, string? Error)> CreateDraftPostAsync(
        string baseUrl,
        string jwtToken,
        string title,
        string content,
        CancellationToken cancellationToken = default);
}

public class WordPressPclService : IWordPressPclService
{
    private readonly ILogger<WordPressPclService> _logger;

    public WordPressPclService(ILogger<WordPressPclService> logger)
    {
        _logger = logger;
    }

    public async Task<(bool Success, int? PostId, string? Error)> CreateDraftPostAsync(string baseUrl, string jwtToken, string title, string content, CancellationToken cancellationToken = default)
    {
        var correlationId = System.Guid.NewGuid().ToString("N")[..8];
        var apiBase = BuildApiBaseUrl(baseUrl);

        _logger.LogInformation("WordPressPCL {CorrelationId}: creating client apiBase={ApiBase}", correlationId, apiBase);

        try
        {
            var client = new WordPressClient(apiBase);
            client.Auth.UseBearerAuth(JWTPlugin.JWTAuthByEnriqueChavez);
            client.Auth.SetJWToken(jwtToken);

            _logger.LogInformation("WordPressPCL {CorrelationId}: JWT client initialized", correlationId);

            var post = new Post
            {
                Title = new Title(title),
                Content = new Content(content),
                Status = Status.Draft
            };

            var created = await client.Posts.CreateAsync(post);
            if (created?.Id == null)
            {
                _logger.LogError("WordPressPCL {CorrelationId}: API returned no post id", correlationId);
                return (false, null, "WordPress did not return a post ID.");
            }

            _logger.LogInformation("WordPressPCL {CorrelationId}: created draft postId={PostId}", correlationId, created.Id);
            return (true, created.Id, null);
        }
        catch (WPException ex)
        {
            _logger.LogWarning(ex, "WordPressPCL {CorrelationId}: client error", correlationId);
            return (false, null, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "WordPressPCL {CorrelationId}: unexpected error", correlationId);
            return (false, null, ex.Message);
        }
    }

    private static string BuildApiBaseUrl(string baseUrl)
    {
        var trimmed = baseUrl?.Trim() ?? string.Empty;
        trimmed = trimmed.TrimEnd('/');

        return trimmed.EndsWith("/wp-json", StringComparison.OrdinalIgnoreCase)
            ? trimmed
            : trimmed + "/wp-json";
    }
}
