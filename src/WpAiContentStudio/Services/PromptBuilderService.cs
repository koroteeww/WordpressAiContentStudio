using System.Linq;
using System.Text;
using WpAiContentStudio.Data.Entities;

namespace WpAiContentStudio.Services;

public interface IPromptBuilderService
{
    (string system, string user) BuildForPost(string brief, IEnumerable<ContextFile> contextFiles);
    (string system, string user) BuildForPage(string brief, IEnumerable<ContextFile> contextFiles, IReadOnlyList<ThemeColor> palette);
}

public class PromptBuilderService : IPromptBuilderService
{
    private static readonly string[] AllowedPageBlocks =
    {
        "group", "heading", "paragraph", "image", "buttons", "columns", "spacer", "separator", "cover", "media-text"
    };

    private static readonly string[] AllowedPageFontSizes = { "small", "medium", "large", "x-large" };

    public (string system, string user) BuildForPost(string brief, IEnumerable<ContextFile> contextFiles)
    {
        if (string.IsNullOrWhiteSpace(brief))
        {
            throw new ArgumentException("Brief is required", nameof(brief));
        }

        var system = BuildPostSystemPrompt();
        var user = BuildUserMessage(brief, contextFiles);
        return (system, user);
    }

    public (string system, string user) BuildForPage(string brief, IEnumerable<ContextFile> contextFiles, IReadOnlyList<ThemeColor> palette)
    {
        if (string.IsNullOrWhiteSpace(brief))
        {
            throw new ArgumentException("Brief is required", nameof(brief));
        }

        var system = BuildPageSystemPrompt(palette);
        var user = BuildUserMessage(brief, contextFiles);
        return (system, user);
    }

    private static string BuildPostSystemPrompt()
    {
        return "You are an assistant that writes WordPress blog posts as Gutenberg block markup. " +
               "Use only these blocks: heading, paragraph, list, quote, image. " +
               "Output valid Gutenberg comment syntax. Do not include raw HTML. " +
               "Do not set custom colors, backgrounds, or inline styles; inherit theme defaults. " +
               "Stay concise, well-structured, and readable.";
    }

    private static string BuildPageSystemPrompt(IReadOnlyList<ThemeColor> palette)
    {
        var paletteLines = palette
            .Select(c => $"- {c.Slug}: {c.Name} ({c.Color})")
            .ToArray();

        var sb = new StringBuilder();
        sb.Append("You are an assistant that writes WordPress PAGES as Gutenberg block markup. ");
        sb.Append("Use only these blocks: group, heading, paragraph, image, buttons, columns, spacer, separator, cover, media-text. ");
        sb.Append("Use wp:group with layout: constrained for sections, wp:group with layout: flex for rows. ");
        sb.Append("Font sizes must be one of: small, medium, large, x-large. ");
        sb.Append("Colors must use the REAL theme palette slugs provided below; do NOT invent new slugs. ");
        sb.Append("Output valid Gutenberg comment syntax only (no raw HTML). ");
        sb.Append("Align with the theme so the page looks native to the site.");

        sb.AppendLine();
        sb.AppendLine();
        sb.AppendLine("Theme palette (slug: name (hex)): ");
        foreach (var line in paletteLines)
        {
            sb.AppendLine(line);
        }

        sb.AppendLine();
        sb.AppendLine("Rules:");
        sb.AppendLine("- Only these block types are allowed: " + string.Join(", ", AllowedPageBlocks));
        sb.AppendLine("- Colors must reference palette slugs (e.g., uses \"backgroundColor\": \"base\").");
        sb.AppendLine("- Font sizes must be one of: " + string.Join(", ", AllowedPageFontSizes));
        sb.AppendLine("- Sections: use wp:group with layout constrained; rows: use wp:group layout flex.");

        return sb.ToString();
    }

    private static string BuildUserMessage(string brief, IEnumerable<ContextFile> contextFiles)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BRIEF:");
        sb.AppendLine(brief.Trim());

        if (contextFiles != null)
        {
            foreach (var file in contextFiles)
            {
                if (string.IsNullOrWhiteSpace(file.ExtractedText))
                {
                    continue;
                }

                sb.AppendLine();
                sb.AppendLine($"--- FILE: {file.OriginalName} ---");
                sb.AppendLine(file.ExtractedText.Trim());
            }
        }

        return sb.ToString();
    }
}
