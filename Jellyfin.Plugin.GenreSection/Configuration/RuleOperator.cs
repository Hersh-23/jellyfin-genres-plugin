namespace Jellyfin.Plugin.GenreSection.Configuration;

/// <summary>
/// How a condition compares the field with its value.
/// </summary>
public enum RuleOperator
{
    /// <summary>
    /// Equals one of the values (text: case-insensitive; lists: any entry).
    /// </summary>
    Is,

    /// <summary>
    /// Equals none of the values.
    /// </summary>
    IsNot,

    /// <summary>
    /// Contains one of the values as a substring.
    /// </summary>
    Contains,

    /// <summary>
    /// Contains none of the values as a substring.
    /// </summary>
    NotContains,

    /// <summary>
    /// Number is greater than or equal to the value.
    /// </summary>
    AtLeast,

    /// <summary>
    /// Number is less than or equal to the value.
    /// </summary>
    AtMost
}
