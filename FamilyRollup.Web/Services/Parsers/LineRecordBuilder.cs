using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Services.Parsers;

public static class LineRecordBuilder
{
    public static List<LineRecord> Build(
        string text)
    {
        return text
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => new LineRecord
            {
                Raw = line,
                Clean = line,
                Upper = line.ToUpperInvariant()
            })
            .ToList();
    }
}