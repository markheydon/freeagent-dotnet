namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Parses Turpinverse bank explanation markers from FreeAgent description text.
/// </summary>
internal static class TurpinverseBankExplanationMarkerSupport
{
    /// <summary>
    /// Adds every Turpinverse bank explanation marker embedded in <paramref name="description"/>.
    /// </summary>
    public static void CollectMarkersFromDescription(
        string? description,
        ISet<string> markers,
        string descriptionPrefix = TurpinverseBankTransactionExplanationSeeder.DescriptionPrefix)
    {
        if (string.IsNullOrEmpty(description))
        {
            return;
        }

        var searchFrom = 0;
        while (true)
        {
            var prefixIndex = description.IndexOf(descriptionPrefix, searchFrom, StringComparison.Ordinal);
            if (prefixIndex < 0)
            {
                break;
            }

            var end = prefixIndex + descriptionPrefix.Length;
            while (end < description.Length
                   && description[end] is not (' ' or ')' or '\n' or '\r'))
            {
                end++;
            }

            markers.Add(description[prefixIndex..end]);
            searchFrom = end;
        }
    }
}
