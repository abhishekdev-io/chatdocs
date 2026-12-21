using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace ChatDocs.Api.Features.Ingestion;

public record ExtractedPage(
        int PageNumber,
        string PageText
    );
    
public class PdfExtractionService
{
    public Task<(int PageCount, List<ExtractedPage>)> Extract(string filePath, CancellationToken ct)
    {
        using var pdf = PdfDocument.Open(filePath);

        var pages = new List<ExtractedPage>();

        foreach (var page in pdf.GetPages())
        {
            ct.ThrowIfCancellationRequested();
            var text = ContentOrderTextExtractor.GetText(page);
            text = Clean(text);
            if (!string.IsNullOrWhiteSpace(text))
                pages.Add(new ExtractedPage(page.Number, text));
        }

        return Task.FromResult((pdf.NumberOfPages, pages));
    }

    private static string Clean(string s) =>
        Regex.Replace(s.Replace("\0", "").Replace("\r", ""), @"[ \t]+", " ")
            .Trim();
        }

