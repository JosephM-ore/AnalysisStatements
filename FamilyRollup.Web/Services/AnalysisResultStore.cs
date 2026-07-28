using FamilyRollup.Web.Interfaces;
using FamilyRollup.Web.Models;
using Microsoft.Extensions.Caching.Memory;

namespace FamilyRollup.Web.Services;

public sealed class AnalysisResultStore : IAnalysisResultStore
{
    private static readonly TimeSpan SlidingExpiration =
        TimeSpan.FromMinutes(30);

    private static readonly TimeSpan AbsoluteExpiration =
        TimeSpan.FromHours(2);

    private readonly IMemoryCache _cache;

    public AnalysisResultStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public string Store(AnalysisPageViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var analysisId =
            Guid.NewGuid().ToString("N");

        var options =
            new MemoryCacheEntryOptions
            {
                SlidingExpiration = SlidingExpiration,
                AbsoluteExpirationRelativeToNow =
                    AbsoluteExpiration,
                Size = 1
            };

        _cache.Set(
            BuildKey(analysisId),
            model,
            options);

        return analysisId;
    }

    public bool TryGet(
        string analysisId,
        out AnalysisPageViewModel? model)
    {
        model = null;

        if (string.IsNullOrWhiteSpace(analysisId))
        {
            return false;
        }

        return _cache.TryGetValue(
            BuildKey(analysisId),
            out model);
    }

    public void Remove(string analysisId)
    {
        if (string.IsNullOrWhiteSpace(analysisId))
        {
            return;
        }

        _cache.Remove(
            BuildKey(analysisId));
    }

    private static string BuildKey(
        string analysisId)
    {
        return $"family-rollup-analysis:{analysisId}";
    }
}
