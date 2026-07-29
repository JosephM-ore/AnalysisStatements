using FamilyRollup.Web.Models.Relationship;

namespace FamilyRollup.Web.Interfaces;

public interface IRelationshipStatementPdfService
{
    byte[] Build(AnalysisResult result);
}
