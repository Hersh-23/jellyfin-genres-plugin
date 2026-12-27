using System.Diagnostics.CodeAnalysis;

namespace Jellyfin.Plugin.GenreSection.Configuration;

/// <summary>
/// A rule that adds a genre to every item matching its conditions.
/// </summary>
public class GenreRule
{
    /// <summary>
    /// Gets or sets the genre added to matching items.
    /// </summary>
    public string Genre { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the rule is active.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the rule applies to movies.
    /// </summary>
    public bool ApplyToMovies { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the rule applies to TV series.
    /// </summary>
    public bool ApplyToSeries { get; set; }

    /// <summary>
    /// Gets or sets how the conditions are combined.
    /// </summary>
    public RuleMatch Match { get; set; } = RuleMatch.All;

    /// <summary>
    /// Gets or sets the conditions. A rule without conditions matches nothing.
    /// </summary>
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "Required for XML serialization.")]
    public RuleCondition[] Conditions { get; set; } = [];
}
