using WpAiContentStudio.Data.Entities;

namespace WpAiContentStudio.Models;

public class GenerationPreviewViewModel
{
    public GenerationRequest Generation { get; set; } = null!;
    public List<ContextFile> AttachedFiles { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public string? WordPressEditUrl { get; set; }
}
