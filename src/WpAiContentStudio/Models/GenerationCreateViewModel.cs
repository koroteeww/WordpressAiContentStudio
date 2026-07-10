using System.ComponentModel.DataAnnotations;
using WpAiContentStudio.Data.Entities;

namespace WpAiContentStudio.Models;

public class GenerationCreateViewModel
{
    [Required]
    public Guid SiteId { get; set; }

    [Required]
    [MaxLength(50)]
    public string ContentType { get; set; } = "post";

    [MaxLength(500)]
    public string? TitleHint { get; set; }

    [Required]
    public string Brief { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Model { get; set; } = "gpt-4o-mini";

    public List<Guid> SelectedContextFileIds { get; set; } = new();

    // Populated for rendering
    public List<Site> Sites { get; set; } = new();
    public List<ContextFile> ContextFiles { get; set; } = new();
    public IEnumerable<string> AvailableModels { get; set; } = new[] { "gpt-4o-mini", "gpt-4o" };
}
