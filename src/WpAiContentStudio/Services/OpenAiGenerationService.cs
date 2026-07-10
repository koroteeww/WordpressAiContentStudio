using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;

namespace WpAiContentStudio.Services;

public interface IOpenAiGenerationService
{
    Task<string> GenerateAsync(string systemPrompt, string userPrompt, string model, CancellationToken cancellationToken = default);
}

public class OpenAiGenerationService : IOpenAiGenerationService
{
    private readonly OpenAIClient _client;

    public OpenAiGenerationService(IConfiguration configuration)
    {
        var apiKey = configuration["OpenAI:ApiKey"] ?? configuration["OpenAI__ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("OpenAI API key is missing. Configure OpenAI:ApiKey.");
        }

        _client = new OpenAIClient(apiKey);
    }

    public async Task<string> GenerateAsync(string systemPrompt, string userPrompt, string model, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(systemPrompt, nameof(systemPrompt));
        ArgumentException.ThrowIfNullOrWhiteSpace(userPrompt, nameof(userPrompt));
        ArgumentException.ThrowIfNullOrWhiteSpace(model, nameof(model));

        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(systemPrompt),
            new UserChatMessage(userPrompt)
        };

        var response = await _client.GetChatClient(model)
            .CompleteChatAsync(messages, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var text = response.Value.Content[0].Text;
        return StripCodeFences(text);
    }

    private static string StripCodeFences(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        // Handles ```...``` optionally with language after backticks.
        var fencedPattern = new Regex("^```[a-zA-Z0-9_-]*\\s*(.*?)```\\s*$", RegexOptions.Singleline | RegexOptions.Compiled);
        var match = fencedPattern.Match(text);
        if (match.Success && match.Groups.Count > 1)
        {
            return match.Groups[1].Value.Trim();
        }

        return text.Trim();
    }
}
