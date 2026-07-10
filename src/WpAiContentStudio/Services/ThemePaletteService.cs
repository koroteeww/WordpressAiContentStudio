using System.Linq;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using WpAiContentStudio.Data.Entities;

namespace WpAiContentStudio.Services;

public record ThemeColor(string Slug, string Name, string Color);

public interface IThemePaletteService
{
    Task<IReadOnlyList<ThemeColor>> GetPaletteAsync(Site site, CancellationToken cancellationToken = default);
}

public class ThemePaletteService : IThemePaletteService
{
    private readonly IWpClientFactory _clientFactory;
    private readonly ISiteEncryptionService _siteEncryption;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ThemePaletteService> _logger;

    private static readonly IReadOnlyList<ThemeColor> FallbackPalette = new List<ThemeColor>
    {
        new("base", "Base", "#111111"),
        new("contrast", "Contrast", "#ffffff")
    };

    public ThemePaletteService(
        IWpClientFactory clientFactory,
        ISiteEncryptionService siteEncryption,
        IMemoryCache cache,
        ILogger<ThemePaletteService> logger)
    {
        _clientFactory = clientFactory;
        _siteEncryption = siteEncryption;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ThemeColor>> GetPaletteAsync(Site site, CancellationToken cancellationToken = default)
    {
        if (site == null) throw new ArgumentNullException(nameof(site));

        var cacheKey = $"theme-palette:{site.Id}:{site.ThemeSlug}";
        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<ThemeColor>? cached) && cached is { Count: > 0 })
        {
            return cached;
        }

        try
        {
            if (!_siteEncryption.TryDecrypt(site.WpAppPasswordEncrypted, out var appPassword) || string.IsNullOrWhiteSpace(appPassword))
            {
                _logger.LogWarning("Theme palette fetch failed for site {SiteId}: cannot decrypt stored application password", site.Id);
                return CacheAndReturn(cacheKey, FallbackPalette);
            }

            var client = _clientFactory.Create(site.BaseUrl, site.WpUsername, appPassword);

            var response = await client.GetAsync($"/wp-json/wp/v2/global-styles/themes/{site.ThemeSlug}", cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Theme palette fetch failed for site {SiteId} with status {Status}: {Reason}", site.Id, response.StatusCode, response.ReasonPhrase);
                return CacheAndReturn(cacheKey, FallbackPalette);
            }

            var colors = ParsePalette(content);
            if (colors.Count == 0)
            {
                _logger.LogInformation("Theme palette missing for site {SiteId}; using fallback palette", site.Id);
                return CacheAndReturn(cacheKey, FallbackPalette);
            }

            return CacheAndReturn(cacheKey, colors);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Theme palette fetch threw for site {SiteId}; using fallback palette", site?.Id);
            return CacheAndReturn(cacheKey, FallbackPalette);
        }
    }

    private IReadOnlyList<ThemeColor> CacheAndReturn(string cacheKey, IReadOnlyList<ThemeColor> palette)
    {
        _cache.Set(cacheKey, palette, TimeSpan.FromMinutes(30));
        return palette;
    }

    private static IReadOnlyList<ThemeColor> ParsePalette(string json)
    {
        try
        {
            var jObj = JObject.Parse(json);
            var paletteToken = jObj.SelectToken("settings.color.palette.theme")
                               ?? jObj.SelectToken("settings.color.palette");

            if (paletteToken is not JArray arr)
            {
                return Array.Empty<ThemeColor>();
            }

            var colors = arr
                .OfType<JObject>()
                .Select(o => new ThemeColor(
                    o["slug"]?.ToString()?.Trim() ?? string.Empty,
                    o["name"]?.ToString()?.Trim() ?? string.Empty,
                    o["color"]?.ToString()?.Trim() ?? string.Empty))
                .Where(c => !string.IsNullOrWhiteSpace(c.Slug) && !string.IsNullOrWhiteSpace(c.Color))
                .ToList();

            return colors;
        }
        catch
        {
            return Array.Empty<ThemeColor>();
        }
    }
}
