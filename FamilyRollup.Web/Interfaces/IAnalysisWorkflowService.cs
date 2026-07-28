using FamilyRollup.Web.Models;
using FamilyRollup.Web.Models.Core;

namespace FamilyRollup.Web.Interfaces;

public interface IAnalysisWorkflowService
{
    AnalysisPageViewModel CreateInitialModel();

    AliasConfiguration ParseAliasConfiguration(
        string? rawJson);

    string SerializeAliasConfiguration(
        AliasConfiguration configuration);

    Task<AnalysisPageViewModel> AnalyzeUploadsAsync(
        IReadOnlyCollection<IFormFile> childFiles,
        IFormFile? parentFile,
        string? aliasJson,
        string? relationshipCreditRateRaw,
        string? relationshipReservePercentRaw,
        string? businessName,
        string? businessAddress,
        string? contactName,
        string? contactPhone);

    Task<AnalysisPageViewModel> AnalyzeSamplesAsync(
        string? businessName,
        string? businessAddress,
        string? contactName,
        string? contactPhone);
}
