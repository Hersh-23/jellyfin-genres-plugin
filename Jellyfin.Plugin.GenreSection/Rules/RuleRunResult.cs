using System.Collections.Generic;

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

    /// <summary>
    /// Gets or sets a value indicating whether this was a dry run, in which nothing was changed.
    /// </summary>
    public bool DryRun { get; set; }

    /// <summary>
    /// Gets or sets the items whose genres changed (or would change, in a dry run).
    /// </summary>
    public IReadOnlyList<RuleItemChange> Changes { get; set; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Changes"/> was cut short because it got too long.
    /// </summary>
    public bool ChangesTruncated { get; set; }
}
