using System.Collections.Generic;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// What a rule can see of an item.
/// </summary>
/// <param name="IsMovie">Whether the item is a movie (otherwise a series).</param>
/// <param name="Titles">The title and original title.</param>
/// <param name="Genres">The genres from the metadata, without genres added by rules.</param>
/// <param name="Tags">The tags.</param>
/// <param name="Studios">The studios.</param>
/// <param name="Collections">The names of the collections the item is in.</param>
/// <param name="People">The cast and crew names, or null when not loaded.</param>
/// <param name="Year">The production year.</param>
/// <param name="CommunityRating">The community rating.</param>
/// <param name="CriticRating">The critic rating.</param>
/// <param name="OfficialRating">The parental rating.</param>
/// <param name="RuntimeMinutes">The runtime in minutes.</param>
public sealed record ItemFacts(
    bool IsMovie,
    IReadOnlyList<string> Titles,
    IReadOnlyList<string> Genres,
    IReadOnlyList<string> Tags,
    IReadOnlyList<string> Studios,
    IReadOnlyList<string> Collections,
    IReadOnlyList<string>? People,
    double? Year,
    double? CommunityRating,
    double? CriticRating,
    string? OfficialRating,
    double? RuntimeMinutes);
