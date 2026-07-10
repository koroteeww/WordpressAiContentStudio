using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WpAiContentStudio.Data.Entities;

public class GenerationRequest
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    public Guid SiteId { get; set; }

    [Required]
    [MaxLength(50)]
    public string ContentType { get; set; } = string.Empty; // "post" | "page" (page later)

    [MaxLength(500)]
    public string? TitleHint { get; set; }

    [Required]
    public string Brief { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Model { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = string.Empty; // draft_generated | pushed | failed

    public int? WpPostId { get; set; }

    public string GeneratedMarkup { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    [ForeignKey(nameof(SiteId))]
    public Site? Site { get; set; }

    public ICollection<GenerationRequestContextFile> ContextFiles { get; set; } = new List<GenerationRequestContextFile>();
}
