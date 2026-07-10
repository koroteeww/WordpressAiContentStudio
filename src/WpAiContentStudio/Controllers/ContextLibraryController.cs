using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WpAiContentStudio.Data;
using WpAiContentStudio.Data.Entities;
using WpAiContentStudio.Services;

namespace WpAiContentStudio.Controllers;

public class ContextLibraryController : Controller
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".md", ".pdf", ".docx" };

    private readonly AppDbContext _db;
    private readonly IFileExtractionService _fileExtractionService;

    public ContextLibraryController(AppDbContext db, IFileExtractionService fileExtractionService)
    {
        _db = db;
        _fileExtractionService = fileExtractionService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var files = await _db.ContextFiles
            .OrderByDescending(f => f.UploadedAt)
            .ToListAsync();
        return View(files);
    }

    [HttpPost]
    [RequestSizeLimit(50 * 1024 * 1024)] // 50 MB cap for safety
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please choose a non-empty file (.md, .pdf, .docx).";
            return RedirectToAction(nameof(Index));
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            TempData["Error"] = "Unsupported file type. Allowed: .md, .pdf, .docx.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var extractedText = await _fileExtractionService.ExtractTextAsync(file, cancellationToken);
            var entity = new ContextFile
            {
                Id = Guid.NewGuid(),
                OriginalName = file.FileName,
                FileType = extension.Trim('.'),
                ExtractedText = extractedText,
                SizeBytes = file.Length,
                UploadedAt = DateTimeOffset.UtcNow
            };

            _db.ContextFiles.Add(entity);
            await _db.SaveChangesAsync(cancellationToken);

            TempData["Success"] = "File uploaded and text extracted.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Extraction failed: {ex.Message}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _db.ContextFiles.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (entity == null)
        {
            TempData["Error"] = "File not found.";
            return RedirectToAction(nameof(Index));
        }

        _db.ContextFiles.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "File deleted.";
        return RedirectToAction(nameof(Index));
    }
}
