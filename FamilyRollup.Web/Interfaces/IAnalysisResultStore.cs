using FamilyRollup.Web.Models;

namespace FamilyRollup.Web.Interfaces;

public interface IAnalysisResultStore
{
    string Store(AnalysisPageViewModel model);

    bool TryGet(
        string analysisId,
        out AnalysisPageViewModel? model);

    void Remove(string analysisId);
}
