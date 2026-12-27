namespace Jellyfin.Plugin.GenreSection.Configuration;

/// <summary>
/// One condition of a <see cref="GenreRule"/>.
/// </summary>
public class RuleCondition
{
    /// <summary>
    /// Gets or sets the field the condition looks at.
    /// </summary>
    public RuleField Field { get; set; } = RuleField.Tag;

    /// <summary>
    /// Gets or sets the comparison.
    /// </summary>
    public RuleOperator Operator { get; set; } = RuleOperator.Is;

    /// <summary>
    /// Gets or sets the value. Several alternatives can be separated with "|".
    /// </summary>
    public string Value { get; set; } = string.Empty;
}
