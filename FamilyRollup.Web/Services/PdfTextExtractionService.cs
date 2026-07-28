using System.Text;
using FamilyRollup.Web.Interfaces;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace FamilyRollup.Web.Services;

public class PdfTextExtractionService : IPdfTextExtractionService
{
    public string ExtractText(byte[] pdfBytes)
    {
        ArgumentNullException.ThrowIfNull(pdfBytes);

        if (pdfBytes.Length == 0)
        {
            throw new ArgumentException(
                "PDF content cannot be empty.",
                nameof(pdfBytes));
        }

        using var stream = new MemoryStream(pdfBytes);
        using var document = PdfDocument.Open(stream);

        var output = new StringBuilder();

        foreach (var page in document.GetPages())
        {
            var pageText =
                ContentOrderTextExtractor.GetText(page);

            if (string.IsNullOrWhiteSpace(pageText))
            {
                continue;
            }

            if (output.Length > 0)
            {
                output.AppendLine();
            }

            output.Append(pageText.TrimEnd());
        }

        return output.ToString();
    }
}
