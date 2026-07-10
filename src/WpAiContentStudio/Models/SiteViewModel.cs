using System.ComponentModel.DataAnnotations;

namespace WpAiContentStudio.Models;

public class SiteViewModel
{
    public Guid? Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Url]
    [MaxLength(500)]
    public string BaseUrl { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string WpUsername { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    public string? WpAppPassword { get; set; }

    [Required]
    [MaxLength(200)]
    public string ThemeSlug { get; set; } = string.Empty;
}
