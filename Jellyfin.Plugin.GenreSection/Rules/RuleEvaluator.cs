using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Jellyfin.Plugin.GenreSection.Configuration;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// Decides whether an item matches a rule.
/// </summary>
public static class RuleEvaluator
{
    /// <summary>
    /// Gets a value indicating whether the rule can produce a genre at all.
    /// </summary>
    /// <param name="rule">The rule.</param>
    /// <returns>Whether the rule is usable.</returns>
    public static bool IsUsable(GenreRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return rule.Enabled
            && !string.IsNullOrWhiteSpace(rule.Genre)
            && !rule.Genre.Contains('|', StringComparison.Ordinal)
            && (rule.ApplyToMovies || rule.ApplyToSeries)
            && rule.Conditions.Any(c => !string.IsNullOrWhiteSpace(c.Value));
    }

    /// <summary>
    /// Gets a value indicating whether any of the rules looks at cast and crew.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <returns>Whether people must be loaded.</returns>
    public static bool NeedsPeople(IEnumerable<GenreRule> rules)
        => rules.Any(r => r.Conditions.Any(c => c.Field == RuleField.Person));

    /// <summary>
    /// Gets a value indicating whether any of the rules looks at collections.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <returns>Whether collections must be loaded.</returns>
    public static bool NeedsCollections(IEnumerable<GenreRule> rules)
        => rules.Any(r => r.Conditions.Any(c => c.Field == RuleField.Collection));

    /// <summary>
    /// Evaluates a rule against an item. Unusable rules never match.
    /// </summary>
    /// <param name="rule">The rule.</param>
    /// <param name="item">The item.</param>
    /// <returns>Whether the item matches.</returns>
    public static bool Matches(GenreRule rule, ItemFacts item)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(item);
        if (!IsUsable(rule) || (item.IsMovie ? !rule.ApplyToMovies : !rule.ApplyToSeries))
        {
            return false;
        }

        // Conditions without a value are ignored, so a half-filled row does not change the result.
        var conditions = rule.Conditions.Where(c => !string.IsNullOrWhiteSpace(c.Value));
        return rule.Match == RuleMatch.Any
            ? conditions.Any(c => Matches(c, item))
            : conditions.All(c => Matches(c, item));
    }

    /// <summary>
    /// Evaluates one condition.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <param name="item">The item.</param>
    /// <returns>Whether the condition holds.</returns>
    public static bool Matches(RuleCondition condition, ItemFacts item)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(item);
        return condition.Field switch
        {
            RuleField.Genre => MatchText(item.Genres, condition),
            RuleField.Tag => MatchText(item.Tags, condition),
            RuleField.Studio => MatchText(item.Studios, condition),
            RuleField.Collection => MatchText(item.Collections, condition),
            RuleField.Person => MatchText(item.People ?? [], condition),
            RuleField.Title => MatchText(item.Titles, condition),
            RuleField.OfficialRating => MatchText(string.IsNullOrEmpty(item.OfficialRating) ? [] : [item.OfficialRating], condition),
            RuleField.Year => MatchNumber(item.Year, condition),
            RuleField.CommunityRating => MatchNumber(item.CommunityRating, condition),
            RuleField.CriticRating => MatchNumber(item.CriticRating, condition),
            RuleField.Runtime => MatchNumber(item.RuntimeMinutes, condition),
            _ => false
        };
    }

    private static string[] Alternatives(string value)
        => value.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static bool MatchText(IReadOnlyList<string> values, RuleCondition condition)
    {
        var alternatives = Alternatives(condition.Value);
        bool AnyEquals() => values.Any(v => alternatives.Any(a => string.Equals(v.Trim(), a, StringComparison.OrdinalIgnoreCase)));
        bool AnyContains() => values.Any(v => alternatives.Any(a => v.Contains(a, StringComparison.OrdinalIgnoreCase)));

        return condition.Operator switch
        {
            RuleOperator.Is => AnyEquals(),
            RuleOperator.IsNot => !AnyEquals(),
            RuleOperator.Contains => AnyContains(),
            RuleOperator.NotContains => !AnyContains(),
            _ => false
        };
    }

    private static bool MatchNumber(double? actual, RuleCondition condition)
    {
        if (actual is null
            || !double.TryParse(condition.Value.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var expected))
        {
            // An item without the value (e.g. no rating) never matches a numeric condition, not even "is not".
            return false;
        }

        return condition.Operator switch
        {
            RuleOperator.Is => Math.Abs(actual.Value - expected) < 0.0001,
            RuleOperator.IsNot => Math.Abs(actual.Value - expected) >= 0.0001,
            RuleOperator.AtLeast => actual.Value >= expected,
            RuleOperator.AtMost => actual.Value <= expected,
            _ => false
        };
    }
}
