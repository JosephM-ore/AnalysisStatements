using FamilyRollup.Web.Models.Relationship;
using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Interfaces;

public interface IRollupService
{
    AnalysisResult AnalyzeStatements(
        IEnumerable<Statement> statements);
}