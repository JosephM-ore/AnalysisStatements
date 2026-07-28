namespace FamilyRollup.Web.Services.Parsers;

public static class SectionLocator
{
    public static string? ExtractSection(
        string text,
        string startMarker,
        params string[] endMarkers)
    {
        var start =
            text.IndexOf(
                startMarker,
                StringComparison.OrdinalIgnoreCase);

        if (start < 0)
        {
            return null;
        }

        var end = text.Length;

        foreach (var marker in endMarkers)
        {
            var position =
                text.IndexOf(
                    marker,
                    start + startMarker.Length,
                    StringComparison.OrdinalIgnoreCase);

            if (position > start &&
                position < end)
            {
                end = position;
            }
        }

        return text[start..end];
    }
}