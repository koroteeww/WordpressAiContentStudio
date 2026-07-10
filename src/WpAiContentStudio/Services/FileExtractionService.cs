using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.AspNetCore.Http;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace WpAiContentStudio.Services;

public interface IFileExtractionService
{
    Task<string> ExtractTextAsync(IFormFile file, CancellationToken cancellationToken = default);
}

public class FileExtractionService : IFileExtractionService
{
    public async Task<string> ExtractTextAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        using var memory = new MemoryStream();
        await file.CopyToAsync(memory, cancellationToken);
        memory.Position = 0;

        return extension switch
        {
            ".md" => await ExtractMarkdownAsync(memory, cancellationToken),
            ".pdf" => ExtractPdf(memory),
            ".docx" => ExtractDocx(memory),
            _ => throw new InvalidOperationException($"Unsupported file type: {extension}")
        };
    }

    private static async Task<string> ExtractMarkdownAsync(Stream stream, CancellationToken cancellationToken)
    {
        stream.Position = 0;
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var content = await reader.ReadToEndAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException("The markdown file is empty.");
        }
        return content.Trim();
    }

    private static string ExtractPdf(Stream stream)
    {
        stream.Position = 0;
        using var pdf = PdfDocument.Open(stream);
        var builder = new StringBuilder();
        foreach (var page in pdf.GetPages())
        {
            var text = ContentOrderTextExtractor.GetText(page);
            if (!string.IsNullOrWhiteSpace(text))
            {
                builder.AppendLine(text.Trim());
                builder.AppendLine();
            }
        }

        var result = builder.ToString().Trim();
        if (string.IsNullOrWhiteSpace(result))
        {
            throw new InvalidOperationException("No text could be extracted from the PDF.");
        }
        return result;
    }

    private static string ExtractDocx(Stream stream)
    {
        stream.Position = 0;
        using var wordDoc = WordprocessingDocument.Open(stream, false);
        var body = wordDoc.MainDocumentPart?.Document?.Body;
        if (body == null)
        {
            throw new InvalidOperationException("The DOCX document has no body content.");
        }

        var paragraphs = body.Descendants<Paragraph>();
        var builder = new StringBuilder();
        foreach (var paragraph in paragraphs)
        {
            var text = paragraph.InnerText;
            if (!string.IsNullOrWhiteSpace(text))
            {
                builder.AppendLine(text.Trim());
            }
        }

        var result = builder.ToString().Trim();
        if (string.IsNullOrWhiteSpace(result))
        {
            throw new InvalidOperationException("No text could be extracted from the DOCX file.");
        }
        return result;
    }
}
