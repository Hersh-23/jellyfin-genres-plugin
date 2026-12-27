using System.Collections.Generic;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// Items a rule would match.
/// </summary>
public class RulePreviewResult
{
    /// <summary>
    /// Gets or sets the number of matching items.
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// Gets or sets the names of the first matching items.
    /// </summary>
    public IReadOnlyList<string> Items { get; set; } = [];
}
