using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// Works out how an item's genres change. Only genres a rule added earlier are ever removed,
/// so genres from the metadata (or typed in by hand) are never touched.
/// </summary>
public static class GenrePlanner
{
    private static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// Splits the item's current genres into the ones from the metadata and the ones a rule added.
    /// </summary>
    /// <param name="current">The item's current genres.</param>
    /// <param name="tracked">The genres recorded as added by rules.</param>
    /// <returns>The genres from the metadata.</returns>
    public static IReadOnlyList<string> OriginalGenres(IReadOnlyList<string> current, IReadOnlyCollection<string> tracked)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(tracked);
        var trackedSet = new HashSet<string>(tracked, Comparer);
        return current.Where(g => !trackedSet.Contains(g)).ToArray();
    }

    /// <summary>
    /// Plans the change.
    /// </summary>
    /// <param name="current">The item's current genres.</param>
    /// <param name="tracked">The genres recorded as added by rules.</param>
    /// <param name="desired">The genres the rules want on the item.</param>
    /// <returns>The plan.</returns>
    public static GenrePlan Plan(IReadOnlyList<string> current, IReadOnlyCollection<string> tracked, IReadOnlyCollection<string> desired)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(tracked);
        ArgumentNullException.ThrowIfNull(desired);

        var currentSet = new HashSet<string>(current, Comparer);
        var desiredSet = new HashSet<string>(desired, Comparer);

        // A tracked genre that is no longer on the item (e.g. a metadata refresh replaced the genres) is forgotten.
        var presentTracked = tracked.Where(currentSet.Contains).Distinct(Comparer).ToArray();
        var removed = presentTracked.Where(g => !desiredSet.Contains(g)).ToArray();
        var added = desired.Where(g => !currentSet.Contains(g)).Distinct(Comparer).ToArray();

        var removedSet = new HashSet<string>(removed, Comparer);
        var genres = current.Where(g => !removedSet.Contains(g)).Concat(added).ToArray();
        var newTracked = presentTracked.Where(desiredSet.Contains).Concat(added).Distinct(Comparer).ToArray();

        return new GenrePlan(genres, newTracked, added, removed);
    }
}
