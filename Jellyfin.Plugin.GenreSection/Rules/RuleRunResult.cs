namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// Summary of a rules run.
/// </summary>
public class RuleRunResult
{
    /// <summary>
    /// Gets or sets the number of items checked.
    /// </summary>
    public int ItemsChecked { get; set; }

    /// <summary>
    /// Gets or sets the number of items whose genres changed.
    /// </summary>
    public int ItemsChanged { get; set; }

    /// <summary>
    /// Gets or sets the number of genres added.
    /// </summary>
    public int GenresAdded { get; set; }

    /// <summary>
    /// Gets or sets the number of genres removed.
    /// </summary>
    public int GenresRemoved { get; set; }

    /// <summary>
    /// Gets or sets the number of items that currently carry a genre from a rule.
    /// </summary>
    public int ItemsWithRuleGenres { get; set; }
}
