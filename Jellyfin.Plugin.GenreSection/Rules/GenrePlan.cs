using System.Collections.Generic;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// The change rules make to one item's genres.
/// </summary>
/// <param name="Genres">The genres the item should have.</param>
/// <param name="Tracked">The genres that are on the item because of a rule.</param>
/// <param name="Added">Genres to add.</param>
/// <param name="Removed">Genres to remove.</param>
public sealed record GenrePlan(
    IReadOnlyList<string> Genres,
    IReadOnlyList<string> Tracked,
    IReadOnlyList<string> Added,
    IReadOnlyList<string> Removed)
{
    /// <summary>
    /// Gets a value indicating whether the item has to be saved.
    /// </summary>
    public bool Changed => Added.Count > 0 || Removed.Count > 0;
}
