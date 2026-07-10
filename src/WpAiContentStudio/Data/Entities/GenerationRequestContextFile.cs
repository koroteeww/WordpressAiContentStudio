using System.ComponentModel.DataAnnotations;

namespace WpAiContentStudio.Data.Entities;

public class GenerationRequestContextFile
{
    [Required]
    public Guid GenerationRequestId { get; set; }

    [Required]
    public Guid ContextFileId { get; set; }

    public GenerationRequest? GenerationRequest { get; set; }

    public ContextFile? ContextFile { get; set; }
}
