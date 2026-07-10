using WpAiContentStudio.Data.Entities;

namespace WpAiContentStudio.Models;

public class HistoryIndexViewModel
{
    public Guid? SiteId { get; set; }
    public string? ContentType { get; set; }
    public string? Status { get; set; }

    public List<Site> Sites { get; set; } = new();
    public List<string> ContentTypes { get; set; } = new();
    public List<string> Statuses { get; set; } = new();
    public List<HistoryItemViewModel> Items { get; set; } = new();
}

public class HistoryItemViewModel
{
    public GenerationRequest Generation { get; set; } = null!;
    public string? WordPressEditUrl { get; set; }
}
