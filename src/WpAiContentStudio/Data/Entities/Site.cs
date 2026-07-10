using System.ComponentModel.DataAnnotations;

namespace WpAiContentStudio.Data.Entities;

public class Site
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string BaseUrl { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string WpUsername { get; set; } = string.Empty;

    [Required]
    public byte[] WpAppPasswordEncrypted { get; set; } = Array.Empty<byte>();

    [Required]
    [MaxLength(200)]
    public string ThemeSlug { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
