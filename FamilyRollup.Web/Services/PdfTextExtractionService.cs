using System.Text;
using UglyToad.PdfPig;

namespace FamilyRollup.Web.Services;

public class PdfTextExtractionService
{
    public string ExtractText(byte[] pdfBytes)
    {
        using var stream = new MemoryStream(pdfBytes);
        using var pdf = PdfDocument.Open(stream);

        var sb = new StringBuilder();

        foreach (var page in pdf.GetPages())
        {
            sb.AppendLine(page.Text);
        }

        return sb.ToString();
    }
}