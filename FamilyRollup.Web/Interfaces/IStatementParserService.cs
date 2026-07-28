using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Interfaces;

public interface IStatementParserService
{
    Statement ParseStatement(
        string filename,
        byte[] pdfBytes);
}
