namespace FamilyRollup.Web.Interfaces;

public interface IPdfTextExtractionService
{
    string ExtractText(byte[] pdfBytes);
}
