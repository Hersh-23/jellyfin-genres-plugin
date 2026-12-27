namespace Jellyfin.Plugin.GenreSection.Configuration;

/// <summary>
/// The item property a condition looks at.
/// </summary>
public enum RuleField
{
    /// <summary>
    /// The genres from the item's metadata (never genres added by rules).
    /// </summary>
    Genre,

    /// <summary>
    /// The item's tags. Jellyfin stores TMDb keywords as tags.
    /// </summary>
    Tag,

    /// <summary>
    /// The item's studios.
    /// </summary>
    Studio,

    /// <summary>
    /// The names of the collections (box sets) the item belongs to.
    /// </summary>
    Collection,

    /// <summary>
    /// The names of the item's cast and crew (actors, directors, writers, ...).
    /// </summary>
    Person,

    /// <summary>
    /// The item's title or original title.
    /// </summary>
    Title,

    /// <summary>
    /// The production year.
    /// </summary>
    Year,

    /// <summary>
    /// The community rating (0-10).
    /// </summary>
    CommunityRating,

    /// <summary>
    /// The critic rating (0-100).
    /// </summary>
    CriticRating,

    /// <summary>
    /// The parental rating, e.g. "PG-13".
    /// </summary>
    OfficialRating,

    /// <summary>
    /// The runtime in minutes.
    /// </summary>
    Runtime
}
