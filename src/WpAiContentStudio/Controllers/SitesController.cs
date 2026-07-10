using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WpAiContentStudio.Data;
using WpAiContentStudio.Data.Entities;
using WpAiContentStudio.Models;
using WpAiContentStudio.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WpAiContentStudio.Controllers;

public class SitesController : Controller
{
    private readonly AppDbContext _dbContext;
    private readonly ISiteEncryptionService _encryptionService;
    private readonly IWpThemeService _themeService;
    private readonly IWordPressPublishService _publishService;
    private readonly IOptions<WordPressJwtOptions> _jwtOptions;
    private readonly ILogger<SitesController> _logger;
    private readonly IWordPressPclService _pclService;

    public SitesController(
        AppDbContext dbContext,
        ISiteEncryptionService encryptionService,
        IWpThemeService themeService,
        IWordPressPublishService publishService,
        IWordPressPclService pclService,
        IOptions<WordPressJwtOptions> jwtOptions,
        ILogger<SitesController> logger)
    {
        _dbContext = dbContext;
        _encryptionService = encryptionService;
        _themeService = themeService;
        _publishService = publishService;
        _pclService = pclService;
        _jwtOptions = jwtOptions;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var sites = await _dbContext.Sites.OrderByDescending(s => s.CreatedAt).ToListAsync();
        return View(sites);
    }

    public IActionResult Create()
    {
        return View(new SiteViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(SiteViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (string.IsNullOrWhiteSpace(model.WpAppPassword))
        {
            ModelState.AddModelError(nameof(model.WpAppPassword), "Application Password is required.");
            return View(model);
        }

        var site = new Site
        {
            Id = Guid.NewGuid(),
            Name = model.Name.Trim(),
            BaseUrl = model.BaseUrl.Trim().TrimEnd('/'),
            WpUsername = model.WpUsername.Trim(),
            WpAppPasswordEncrypted = _encryptionService.Encrypt(model.WpAppPassword),
            ThemeSlug = model.ThemeSlug.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.Sites.Add(site);
        await _dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var site = await _dbContext.Sites.FindAsync(id);
        if (site == null)
        {
            return NotFound();
        }

        var vm = new SiteViewModel
        {
            Id = site.Id,
            Name = site.Name,
            BaseUrl = site.BaseUrl,
            WpUsername = site.WpUsername,
            ThemeSlug = site.ThemeSlug
        };

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, SiteViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var site = await _dbContext.Sites.FindAsync(id);
        if (site == null)
        {
            return NotFound();
        }

        site.Name = model.Name.Trim();
        site.BaseUrl = model.BaseUrl.Trim().TrimEnd('/');
        site.WpUsername = model.WpUsername.Trim();
        site.ThemeSlug = model.ThemeSlug.Trim();

        if (!string.IsNullOrWhiteSpace(model.WpAppPassword))
        {
            site.WpAppPasswordEncrypted = _encryptionService.Encrypt(model.WpAppPassword);
        }

        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        var site = await _dbContext.Sites.FindAsync(id);
        if (site == null)
        {
            return NotFound();
        }

        _dbContext.Sites.Remove(site);
        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> TestConnection([FromBody] TestConnectionRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await _themeService.TestConnectionAsync(request.BaseUrl.Trim().TrimEnd('/'), request.Username.Trim(), request.AppPassword, request.ThemeSlug.Trim());

        if (result.Success)
        {
            return Ok(new { success = true, themeName = result.ThemeName });
        }

        return StatusCode(502, new { success = false, error = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> TestPost([FromBody] TestPostRequest request)
    {
        if (request == null || request.SiteId == Guid.Empty)
        {
            return BadRequest(new { error = "SiteId is required" });
        }

        var correlationId = Guid.NewGuid().ToString("N")[..8];

        var site = await _dbContext.Sites.FindAsync(request.SiteId);
        if (site == null)
        {
            return NotFound(new { error = "Site not found" });
        }

        _logger.LogInformation("Test post {CorrelationId}: start for site {SiteId} baseUrl={BaseUrl} username={Username} theme={Theme}",
            correlationId,
            site.Id,
            site.BaseUrl,
            Mask(site.WpUsername),
            site.ThemeSlug);

        if (!_encryptionService.TryDecrypt(site.WpAppPasswordEncrypted, out var appPassword) || string.IsNullOrWhiteSpace(appPassword))
        {
            _logger.LogWarning("Test post failed for site {SiteId} at {BaseUrl}: cannot decrypt stored application password", site.Id, site.BaseUrl);
            return StatusCode(502, new { success = false, error = "Stored application password is invalid or cannot be decrypted. Please re-save credentials." });
        }

        _logger.LogInformation("Test post {CorrelationId}: credentials decrypted length={Length}", correlationId, appPassword.Length);
        var title = $"Connectivity check {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss 'UTC'}";
        var content = "<p>Connectivity verification post from WpAiContentStudio.</p>";

        _logger.LogInformation("Test post {CorrelationId}: sending draft to WordPress", correlationId);
        var result = await _publishService.CreateDraftPostAsync(site.BaseUrl, site.WpUsername, appPassword, title, content);

        if (result.Success)
        {
            _logger.LogInformation("Test post created for site {SiteId} at {BaseUrl} with post id {PostId}", site.Id, site.BaseUrl, result.PostId);
            return Ok(new { success = true, postId = result.PostId });
        }

        _logger.LogWarning("Test post {CorrelationId} failed for site {SiteId} at {BaseUrl}: {Error}", correlationId, site.Id, site.BaseUrl, result.Error);
        return StatusCode(502, new { success = false, error = result.Error });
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

    [HttpPost]
    public async Task<IActionResult> TestPostPcl([FromBody] TestPostRequest request)
    {
        if (request == null || request.SiteId == Guid.Empty)
        {
            return BadRequest(new { error = "SiteId is required" });
        }

        var correlationId = Guid.NewGuid().ToString("N")[..8];

        var site = await _dbContext.Sites.FindAsync(request.SiteId);
        if (site == null)
        {
            return NotFound(new { error = "Site not found" });
        }

        var token = _jwtOptions.Value.Token;
        if (string.IsNullOrWhiteSpace(token))
        {
            return StatusCode(500, new { success = false, error = "JWT token not configured. Set WordPressJwt:Token in configuration." });
        }

        _logger.LogInformation("Test PCL post {CorrelationId}: start for site {SiteId} baseUrl={BaseUrl} username={Username}",
            correlationId,
            site.Id,
            site.BaseUrl,
            Mask(site.WpUsername));

        var title = $"PCL Connectivity check {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss 'UTC'}";
        var content = "<p>PCL connectivity verification post from WpAiContentStudio.</p>";

        var result = await _pclService.CreateDraftPostAsync(site.BaseUrl, token, title, content);

        if (result.Success)
        {
            _logger.LogInformation("Test PCL post {CorrelationId} created postId={PostId}", correlationId, result.PostId);
            return Ok(new { success = true, postId = result.PostId });
        }

        _logger.LogWarning("Test PCL post {CorrelationId} failed for site {SiteId} at {BaseUrl}: {Error}", correlationId, site.Id, site.BaseUrl, result.Error);
        return StatusCode(502, new { success = false, error = result.Error ?? "Unknown error" });
    }

}

public class TestConnectionRequest
{
    [Required]
    public string BaseUrl { get; set; } = string.Empty;

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string AppPassword { get; set; } = string.Empty;

    [Required]
    public string ThemeSlug { get; set; } = string.Empty;
}

public class TestPostRequest
{
    [Required]
    public Guid SiteId { get; set; }
}
