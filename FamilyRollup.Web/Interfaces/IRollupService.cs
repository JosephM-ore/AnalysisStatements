using FamilyRollup.Web.Models.Relationship;
using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Interfaces;

public interface IRollupService
{
    AnalysisResult AnalyzeStatements(
        IReadOnlyCollection<Statement> statements,
        decimal relationshipCreditRatePercent = 0.25m,
        decimal relationshipReservePercent = 10.0m);
}
