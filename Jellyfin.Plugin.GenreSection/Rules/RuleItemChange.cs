using System.Collections.Generic;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// The genres a rules run added to or removed from one item.
/// </summary>
public class RuleItemChange
{
    /// <summary>
    /// Gets or sets the item name, with its year.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the genres added.
    /// </summary>
    public IReadOnlyList<string> Added { get; set; } = [];

    /// <summary>
    /// Gets or sets the genres removed.
    /// </summary>
    public IReadOnlyList<string> Removed { get; set; } = [];
}
