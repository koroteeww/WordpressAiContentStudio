using System.ComponentModel.DataAnnotations;

namespace WpAiContentStudio.Data.Entities;

public class ContextFile
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(500)]
    public string OriginalName { get; set; } = string.Empty;

    [Required]
    [MaxLength(10)]
    public string FileType { get; set; } = string.Empty; // md | pdf | docx

    [Required]
    public string ExtractedText { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public DateTimeOffset UploadedAt { get; set; }
}
