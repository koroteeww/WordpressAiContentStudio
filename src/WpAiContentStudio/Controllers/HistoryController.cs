using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WpAiContentStudio.Data;
using WpAiContentStudio.Models;

namespace WpAiContentStudio.Controllers;

public class HistoryController : Controller
{
    private readonly AppDbContext _dbContext;

    public HistoryController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index(Guid? siteId, string? contentType, string? status)
    {
        var query = _dbContext.GenerationRequests
            .Include(g => g.Site)
            .AsQueryable();

        if (siteId.HasValue)
        {
            query = query.Where(g => g.SiteId == siteId.Value);
        }

        if (!string.IsNullOrWhiteSpace(contentType))
        {
            query = query.Where(g => g.ContentType == contentType);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(g => g.Status == status);
        }

        var generations = await query
            .OrderByDescending(g => g.CreatedAt)
            .ToListAsync();

        var items = generations.Select(g => new HistoryItemViewModel
        {
            Generation = g,
            WordPressEditUrl = g.WpPostId.HasValue && g.Site != null
                ? $"{g.Site.BaseUrl.TrimEnd('/')}/wp-admin/post.php?post={g.WpPostId.Value}&action=edit"
                : null
        }).ToList();

        var vm = new HistoryIndexViewModel
        {
            SiteId = siteId,
            ContentType = contentType,
            Status = status,
            Items = items,
            Sites = await _dbContext.Sites.OrderBy(s => s.Name).ToListAsync(),
            ContentTypes = new List<string> { "post", "page" },
            Statuses = new List<string> { "draft_generated", "pushed", "failed" }
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var generation = await _dbContext.GenerationRequests
            .Include(g => g.ContextFiles)
            .Include(g => g.Site)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (generation == null)
        {
            return NotFound();
        }

        var contextFiles = await _dbContext.ContextFiles
            .Where(cf => generation.ContextFiles.Select(x => x.ContextFileId).Contains(cf.Id))
            .ToListAsync();

        var wpEditUrl = generation.WpPostId.HasValue
            ? $"{generation.Site?.BaseUrl.TrimEnd('/')}/wp-admin/post.php?post={generation.WpPostId.Value}&action=edit"
            : null;

        var vm = new GenerationPreviewViewModel
        {
            Generation = generation,
            AttachedFiles = contextFiles,
            SuccessMessage = TempData["Success"] as string,
            ErrorMessage = TempData["Error"] as string,
            WordPressEditUrl = TempData["WpEditUrl"] as string ?? wpEditUrl
        };

        return View("~/Views/Generate/Preview.cshtml", vm);
    }
}
