using Newtonsoft.Json.Linq;

namespace WpAiContentStudio.Services;

public interface IWpThemeService
{
    Task<(bool Success, string? ThemeName, string? Error)> TestConnectionAsync(string baseUrl, string username, string appPassword, string themeSlug, CancellationToken cancellationToken = default);
}

public class WpThemeService : IWpThemeService
{
    private readonly IWpClientFactory _clientFactory;

    public WpThemeService(IWpClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public async Task<(bool Success, string? ThemeName, string? Error)> TestConnectionAsync(string baseUrl, string username, string appPassword, string themeSlug, CancellationToken cancellationToken = default)
    {
        try
        {
            var client = _clientFactory.Create(baseUrl, username, appPassword);
            var response = await client.GetAsync($"/wp-json/wp/v2/global-styles/themes/{themeSlug}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return (false, null, $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}");
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var json = JObject.Parse(content);
            var titleToken = json["title"];
            var themeName = titleToken switch
            {
                JObject obj => obj["rendered"]?.ToString() ?? obj.ToString(),
                _ => titleToken?.ToString()
            };
            return (true, themeName, null);
        }
        catch (Exception ex)
        {
            return (false, null, ex.Message);
        }
    }
}
