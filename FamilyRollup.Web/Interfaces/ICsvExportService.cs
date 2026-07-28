using FamilyRollup.Web.Models.Relationship;

namespace FamilyRollup.Web.Interfaces;

public interface ICsvExportService
{
    string Export(AnalysisResult result);
}
