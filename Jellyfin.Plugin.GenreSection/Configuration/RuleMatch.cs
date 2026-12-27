namespace Jellyfin.Plugin.GenreSection.Configuration;

/// <summary>
/// How the conditions of a rule are combined.
/// </summary>
public enum RuleMatch
{
    /// <summary>
    /// Every condition must match.
    /// </summary>
    All,

    /// <summary>
    /// At least one condition must match.
    /// </summary>
    Any
}
