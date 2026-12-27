using System.Diagnostics.CodeAnalysis;
using Jellyfin.Plugin.GenreSection.Configuration;

namespace Jellyfin.Plugin.GenreSection.Api;

/// <summary>
/// Rules to test in a dry run. They do not have to be saved.
/// </summary>
public class RulesDryRunRequest
{
    /// <summary>
    /// Gets or sets a value indicating whether rules are turned on. Off shows what would be removed.
    /// </summary>
    public bool RulesEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the rules.
    /// </summary>
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "DTO.")]
    public GenreRule[] Rules { get; set; } = [];
}
