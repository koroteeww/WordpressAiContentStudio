using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WpAiContentStudio.Data;
using WpAiContentStudio.Data.Entities;
using WpAiContentStudio.Models;
using WpAiContentStudio.Services;

namespace WpAiContentStudio.Controllers;

public class GenerateController : Controller
{
    private readonly AppDbContext _dbContext;
    private readonly IPromptBuilderService _promptBuilder;
    private readonly IOpenAiGenerationService _openAi;
    private readonly IWordPressPublishService _wpPublish;
    private readonly ISiteEncryptionService _siteEncryption;
    private readonly IThemePaletteService _themePalette;
    private readonly ILogger<GenerateController> _logger;

    public GenerateController(
        AppDbContext dbContext,
        IPromptBuilderService promptBuilder,
        IOpenAiGenerationService openAi,
        IWordPressPublishService wpPublish,
        ISiteEncryptionService siteEncryption,
        IThemePaletteService themePalette,
        ILogger<GenerateController> logger)
    {
        _dbContext = dbContext;
        _promptBuilder = promptBuilder;
        _openAi = openAi;
        _wpPublish = wpPublish;
        _siteEncryption = siteEncryption;
        _themePalette = themePalette;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = await BuildCreateViewModelAsync();
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(GenerationCreateViewModel viewModel, CancellationToken cancellationToken)
    {
        var model = await PopulateListsAsync(viewModel);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var site = model.Sites.FirstOrDefault(s => s.Id == model.SiteId);
        if (site == null)
        {
            ModelState.AddModelError(nameof(model.SiteId), "Site not found.");
            return View(model);
        }

        var selectedFiles = model.ContextFiles.Where(cf => model.SelectedContextFileIds.Contains(cf.Id)).ToList();
        (string system, string user) prompt;

        if (string.Equals(model.ContentType, "page", StringComparison.OrdinalIgnoreCase))
        {
            var palette = await _themePalette.GetPaletteAsync(site, cancellationToken);
            prompt = _promptBuilder.BuildForPage(model.Brief, selectedFiles, palette);
        }
        else
        {
            prompt = _promptBuilder.BuildForPost(model.Brief, selectedFiles);
        }

        var markup = await _openAi.GenerateAsync(prompt.system, prompt.user, model.Model, cancellationToken);

        var generation = new GenerationRequest
        {
            Id = Guid.NewGuid(),
            SiteId = model.SiteId,
            ContentType = string.Equals(model.ContentType, "page", StringComparison.OrdinalIgnoreCase) ? "page" : "post",
            TitleHint = string.IsNullOrWhiteSpace(model.TitleHint) ? null : model.TitleHint.Trim(),
            Brief = model.Brief.Trim(),
            Model = model.Model,
            Status = "draft_generated",
            GeneratedMarkup = markup,
            CreatedAt = DateTimeOffset.UtcNow,
            ContextFiles = selectedFiles.Select(cf => new GenerationRequestContextFile
            {
                GenerationRequestId = Guid.Empty, // will be set by EF
                ContextFileId = cf.Id
            }).ToList()
        };

        _dbContext.GenerationRequests.Add(generation);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Preview), new { id = generation.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Preview(Guid id)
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

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Push(Guid id, CancellationToken cancellationToken)
    {
        var generation = await _dbContext.GenerationRequests
            .Include(g => g.Site)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

        if (generation == null)
        {
            return NotFound();
        }

        if (generation.Site == null)
        {
            TempData["Error"] = "Site configuration not found for this generation.";
            return RedirectToAction(nameof(Preview), new { id });
        }

        if (!_siteEncryption.TryDecrypt(generation.Site.WpAppPasswordEncrypted, out var appPassword) || string.IsNullOrWhiteSpace(appPassword))
        {
            TempData["Error"] = "Stored application password is invalid or cannot be decrypted. Please re-save the site credentials.";
            return RedirectToAction(nameof(Preview), new { id });
        }
        var titleFallback = string.Equals(generation.ContentType, "page", StringComparison.OrdinalIgnoreCase) ? "Generated Page" : "Generated Post";
        var title = string.IsNullOrWhiteSpace(generation.TitleHint) ? titleFallback : generation.TitleHint!.Trim();

        (bool Success, int? PostId, string? Error) result;
        if (generation.WpPostId.HasValue)
        {
            result = await _wpPublish.UpdateDraftAsync(
                generation.Site.BaseUrl,
                generation.Site.WpUsername,
                appPassword,
                generation.ContentType,
                generation.WpPostId.Value,
                title,
                generation.GeneratedMarkup,
                cancellationToken);
        }
        else
        {
            result = await _wpPublish.CreateDraftAsync(
                generation.Site.BaseUrl,
                generation.Site.WpUsername,
                appPassword,
                generation.ContentType,
                title,
                generation.GeneratedMarkup,
                cancellationToken);
        }

        if (!result.Success || result.PostId == null)
        {
            TempData["Error"] = result.Error ?? "Failed to push to WordPress.";
            return RedirectToAction(nameof(Preview), new { id });
        }

        generation.WpPostId = result.PostId;
        generation.Status = "pushed";
        await _dbContext.SaveChangesAsync(cancellationToken);

        var editUrl = $"{generation.Site.BaseUrl.TrimEnd('/')}/wp-admin/post.php?post={result.PostId.Value}&action=edit";
        TempData["Success"] = "Draft pushed to WordPress.";
        TempData["WpEditUrl"] = editUrl;

        return RedirectToAction(nameof(Preview), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Regenerate(Guid id, string brief, CancellationToken cancellationToken)
    {
        var generation = await _dbContext.GenerationRequests
            .Include(g => g.ContextFiles)
            .Include(g => g.Site)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (generation == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(brief))
        {
            ModelState.AddModelError(nameof(brief), "Brief is required.");
            return await Preview(id);
        }

        var contextFiles = await _dbContext.ContextFiles
            .Where(cf => generation.ContextFiles.Select(x => x.ContextFileId).Contains(cf.Id))
            .ToListAsync(cancellationToken);

        (string system, string user) prompt;

        if (string.Equals(generation.ContentType, "page", StringComparison.OrdinalIgnoreCase))
        {
            var palette = await _themePalette.GetPaletteAsync(generation.Site!, cancellationToken);
            prompt = _promptBuilder.BuildForPage(brief, contextFiles, palette);
        }
        else
        {
            prompt = _promptBuilder.BuildForPost(brief, contextFiles);
        }

        var markup = await _openAi.GenerateAsync(prompt.system, prompt.user, generation.Model, cancellationToken);

        generation.Brief = brief.Trim();
        generation.GeneratedMarkup = markup;
        generation.Status = "draft_generated";
        await _dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Preview), new { id });
    }

    private async Task<GenerationCreateViewModel> BuildCreateViewModelAsync()
    {
        var sites = await _dbContext.Sites.OrderBy(s => s.Name).ToListAsync();
        var files = await _dbContext.ContextFiles.OrderByDescending(f => f.UploadedAt).ToListAsync();

        return new GenerationCreateViewModel
        {
            Sites = sites,
            ContextFiles = files,
            ContentType = "post",
            Model = "gpt-4o-mini"
        };
    }

    private async Task<GenerationCreateViewModel> PopulateListsAsync(GenerationCreateViewModel model)
    {
        model.Sites = await _dbContext.Sites.OrderBy(s => s.Name).ToListAsync();
        model.ContextFiles = await _dbContext.ContextFiles.OrderByDescending(f => f.UploadedAt).ToListAsync();
        model.AvailableModels = new[] { "gpt-4o-mini", "gpt-4o" };
        return model;
    }
}
