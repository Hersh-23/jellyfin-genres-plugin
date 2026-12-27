using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.GenreSection.Configuration;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// Applies genre rules to the library.
/// </summary>
public sealed class GenreRuleService : IDisposable
{
    private const int PeopleBatchSize = 500;
    private const int PreviewLimit = 200;
    private const int ValuesLimit = 10000;
    private const int ChangeListLimit = 5000;
    private const int DryRunLogLimit = 500;

    private readonly ILibraryManager _libraryManager;
    private readonly ILogger<GenreRuleService> _logger;
    private readonly SemaphoreSlim _runLock = new(1, 1);
    private readonly ConcurrentDictionary<Guid, byte> _saving = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="GenreRuleService"/> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="logger">The logger.</param>
    public GenreRuleService(ILibraryManager libraryManager, ILogger<GenreRuleService> logger)
    {
        _libraryManager = libraryManager;
        _logger = logger;
    }

    private static string TrackingPath
        => Path.Combine(Plugin.Instance?.DataFolderPath ?? Path.GetTempPath(), "rule-genres.json");

    /// <summary>
    /// Gets a value indicating whether this service is saving the item right now. Jellyfin raises
    /// <see cref="ILibraryManager.ItemUpdated"/> while the item is being saved, so this identifies the plugin's own updates.
    /// </summary>
    /// <param name="itemId">The item id.</param>
    /// <returns>Whether the update comes from this service.</returns>
    public bool IsOwnWrite(Guid itemId) => _saving.ContainsKey(itemId);

    /// <summary>
    /// Applies the saved rules. While dry run mode is on, this only reports what would change.
    /// </summary>
    /// <param name="onlyItems">Items to process, or null for the whole library.</param>
    /// <param name="progress">Progress reporter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A summary.</returns>
    public Task<RuleRunResult> ApplyAsync(IReadOnlyCollection<Guid>? onlyItems, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration ?? new PluginConfiguration();
        return RunAsync(config.RulesEnabled, config.Rules, onlyItems, config.RulesDryRun, progress, cancellationToken);
    }

    /// <summary>
    /// Works out what the given rules (saved or not) would change in the whole library, without changing anything.
    /// </summary>
    /// <param name="rulesEnabled">Whether rules are turned on.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A summary with every change that would be made.</returns>
    public Task<RuleRunResult> DryRunAsync(bool rulesEnabled, IReadOnlyList<GenreRule> rules, CancellationToken cancellationToken)
        => RunAsync(rulesEnabled, rules, null, true, null, cancellationToken);

    private async Task<RuleRunResult> RunAsync(
        bool rulesEnabled,
        IReadOnlyList<GenreRule> configuredRules,
        IReadOnlyCollection<Guid>? onlyItems,
        bool dryRun,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        await _runLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var rules = rulesEnabled ? configuredRules.Where(RuleEvaluator.IsUsable).ToArray() : [];
            var tracking = LoadTracking();
            var items = GetItems(onlyItems);
            var collections = RuleEvaluator.NeedsCollections(rules) ? GetCollectionMap() : null;
            var people = RuleEvaluator.NeedsPeople(rules) ? GetPeopleMap(items.Select(i => i.Id).ToArray()) : null;

            var result = new RuleRunResult { ItemsChecked = items.Count, DryRun = dryRun };
            var changes = new List<RuleItemChange>();
            for (var i = 0; i < items.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var item = items[i];
                tracking.TryGetValue(item.Id, out var tracked);
                tracked ??= [];

                var desired = DesiredGenres(rules, item, tracked, collections, people);
                var plan = GenrePlanner.Plan(item.Genres, tracked, desired);
                if (plan.Changed && !dryRun)
                {
                    // List results only carry the stored columns, so load the whole item before saving it.
                    var full = _libraryManager.GetItemById(item.Id);
                    if (full is null)
                    {
                        // The item vanished during the run: change nothing and keep what is recorded.
                        plan = GenrePlanner.Plan(item.Genres, tracked, tracked);
                    }
                    else
                    {
                        plan = GenrePlanner.Plan(full.Genres, tracked, desired);
                        if (plan.Changed)
                        {
                            full.Genres = plan.Genres.ToArray();
                            _saving[full.Id] = 0;
                            try
                            {
                                await full.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
                            }
                            finally
                            {
                                _saving.TryRemove(full.Id, out _);
                            }
                        }
                    }
                }

                if (plan.Changed)
                {
                    result.ItemsChanged++;
                    result.GenresAdded += plan.Added.Count;
                    result.GenresRemoved += plan.Removed.Count;
                    var name = DisplayName(item);
                    if (changes.Count < ChangeListLimit)
                    {
                        changes.Add(new RuleItemChange { Name = name, Added = plan.Added, Removed = plan.Removed });
                    }
                    else
                    {
                        result.ChangesTruncated = true;
                    }

                    if (dryRun && result.ItemsChanged <= DryRunLogLimit)
                    {
                        _logger.LogInformation(
                            "Genre rules (dry run): {Name} would get +[{Added}] -[{Removed}]",
                            name,
                            string.Join(", ", plan.Added),
                            string.Join(", ", plan.Removed));
                    }
                    else if (!dryRun)
                    {
                        _logger.LogDebug(
                            "Genre rules: {Name} +[{Added}] -[{Removed}]",
                            name,
                            string.Join(", ", plan.Added),
                            string.Join(", ", plan.Removed));
                    }
                }

                // In a dry run this only updates the in-memory copy, which is never saved.
                if (plan.Tracked.Count > 0)
                {
                    tracking[item.Id] = plan.Tracked.ToArray();
                }
                else
                {
                    tracking.Remove(item.Id);
                }

                progress?.Report(100.0 * (i + 1) / Math.Max(items.Count, 1));
            }

            if (onlyItems is null)
            {
                // Forget items that are gone from the library.
                var ids = items.Select(i => i.Id).ToHashSet();
                foreach (var stale in tracking.Keys.Where(k => !ids.Contains(k)).ToArray())
                {
                    tracking.Remove(stale);
                }
            }

            if (!dryRun)
            {
                SaveTracking(tracking);
            }

            result.ItemsWithRuleGenres = tracking.Count;
            result.Changes = changes;

            if (result.ItemsChanged > 0 || onlyItems is null)
            {
                if (dryRun)
                {
                    _logger.LogInformation(
                        "Genre rules (dry run, nothing was changed): checked {Checked} items, would change {Changed} (+{Added} / -{Removed} genres)",
                        result.ItemsChecked,
                        result.ItemsChanged,
                        result.GenresAdded,
                        result.GenresRemoved);
                }
                else
                {
                    _logger.LogInformation(
                        "Genre rules: checked {Checked} items, changed {Changed} (+{Added} / -{Removed} genres)",
                        result.ItemsChecked,
                        result.ItemsChanged,
                        result.GenresAdded,
                        result.GenresRemoved);
                }
            }

            return result;
        }
        finally
        {
            _runLock.Release();
        }
    }

    /// <summary>
    /// Lists the items a rule would match, without changing anything.
    /// </summary>
    /// <param name="rule">The rule.</param>
    /// <returns>The matching items.</returns>
    public RulePreviewResult Preview(GenreRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        var rules = new[] { rule };
        var tracking = LoadTracking();
        var items = GetItems(null);
        var collections = RuleEvaluator.NeedsCollections(rules) ? GetCollectionMap() : null;
        var people = RuleEvaluator.NeedsPeople(rules) ? GetPeopleMap(items.Select(i => i.Id).ToArray()) : null;

        var names = new List<string>();
        var count = 0;
        foreach (var item in items)
        {
            tracking.TryGetValue(item.Id, out var tracked);
            if (RuleEvaluator.Matches(rule, ToFacts(item, tracked ?? [], collections, people)))
            {
                count++;
                if (names.Count < PreviewLimit)
                {
                    names.Add(DisplayName(item));
                }
            }
        }

        names.Sort(StringComparer.CurrentCultureIgnoreCase);
        return new RulePreviewResult { Count = count, Items = names };
    }

    /// <summary>
    /// Lists the values that exist in the library for a field, for suggestions in the editor.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <returns>The distinct values, sorted.</returns>
    public IReadOnlyList<string> GetValues(RuleField field)
    {
        IEnumerable<string> values;
        switch (field)
        {
            case RuleField.Genre:
                var tracking = LoadTracking();
                values = GetItems(null).SelectMany(i => GenrePlanner.OriginalGenres(i.Genres, tracking.TryGetValue(i.Id, out var t) ? t : []));
                break;
            case RuleField.Tag:
                values = GetItems(null).SelectMany(i => i.Tags);
                break;
            case RuleField.Studio:
                values = GetItems(null).SelectMany(i => i.Studios);
                break;
            case RuleField.OfficialRating:
                values = GetItems(null).Select(i => i.OfficialRating).OfType<string>();
                break;
            case RuleField.Collection:
                values = GetCollectionMap().Values.SelectMany(v => v);
                break;
            default:
                return [];
        }

        return values
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .Take(ValuesLimit)
            .ToArray();
    }

    /// <inheritdoc />
    public void Dispose() => _runLock.Dispose();

    private static string DisplayName(BaseItem item)
        => item.ProductionYear is int year ? $"{item.Name} ({year})" : item.Name;

    private static string[] DesiredGenres(
        GenreRule[] rules,
        BaseItem item,
        IReadOnlyCollection<string> tracked,
        Dictionary<Guid, List<string>>? collections,
        IReadOnlyDictionary<Guid, IReadOnlyList<string>>? people)
    {
        if (rules.Length == 0)
        {
            return [];
        }

        var facts = ToFacts(item, tracked, collections, people);
        return rules
            .Where(r => RuleEvaluator.Matches(r, facts))
            .Select(r => r.Genre.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static ItemFacts ToFacts(
        BaseItem item,
        IReadOnlyCollection<string> tracked,
        Dictionary<Guid, List<string>>? collections,
        IReadOnlyDictionary<Guid, IReadOnlyList<string>>? people)
    {
        var titles = new List<string>(2);
        if (!string.IsNullOrEmpty(item.Name))
        {
            titles.Add(item.Name);
        }

        if (!string.IsNullOrEmpty(item.OriginalTitle) && !string.Equals(item.OriginalTitle, item.Name, StringComparison.Ordinal))
        {
            titles.Add(item.OriginalTitle);
        }

        return new ItemFacts(
            IsMovie: item is Movie,
            Titles: titles,
            Genres: GenrePlanner.OriginalGenres(item.Genres ?? [], tracked),
            Tags: item.Tags ?? [],
            Studios: item.Studios ?? [],
            Collections: collections is not null && collections.TryGetValue(item.Id, out var names) ? names : [],
            People: people is not null && people.TryGetValue(item.Id, out var p) ? p : (people is null ? null : []),
            Year: item.ProductionYear,
            CommunityRating: item.CommunityRating,
            CriticRating: item.CriticRating,
            OfficialRating: item.OfficialRating,
            RuntimeMinutes: item.RunTimeTicks is long ticks ? TimeSpan.FromTicks(ticks).TotalMinutes : null);
    }

    private List<BaseItem> GetItems(IReadOnlyCollection<Guid>? onlyItems)
    {
        if (onlyItems is not null && onlyItems.Count == 0)
        {
            return [];
        }

        var query = new InternalItemsQuery
        {
            IncludeItemTypes = [BaseItemKind.Movie, BaseItemKind.Series],
            Recursive = true,
            IsVirtualItem = false,
            DtoOptions = DtoOptions.StoredColumnsOnly
        };
        if (onlyItems is not null)
        {
            query.ItemIds = onlyItems.ToArray();
        }

        return _libraryManager.GetItemList(query).ToList();
    }

    private Dictionary<Guid, List<string>> GetCollectionMap()
    {
        var map = new Dictionary<Guid, List<string>>();
        var boxSets = _libraryManager.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = [BaseItemKind.BoxSet],
            Recursive = true,
            DtoOptions = DtoOptions.StoredColumnsOnly
        });

        foreach (var listed in boxSets)
        {
            // Only a fully loaded box set knows its children.
            if (_libraryManager.GetItemById(listed.Id) is not BoxSet boxSet || string.IsNullOrWhiteSpace(boxSet.Name))
            {
                continue;
            }

            foreach (var child in boxSet.GetLinkedChildren(DtoOptions.StoredColumnsOnly))
            {
                if (!map.TryGetValue(child.Id, out var names))
                {
                    names = [];
                    map[child.Id] = names;
                }

                names.Add(boxSet.Name);
            }
        }

        return map;
    }

    private Dictionary<Guid, IReadOnlyList<string>> GetPeopleMap(Guid[] itemIds)
    {
        var map = new Dictionary<Guid, IReadOnlyList<string>>();
        foreach (var chunk in itemIds.Chunk(PeopleBatchSize))
        {
            foreach (var pair in _libraryManager.GetPeopleNamesByItems(chunk, []))
            {
                map[pair.Key] = pair.Value;
            }
        }

        return map;
    }

    private Dictionary<Guid, string[]> LoadTracking()
    {
        try
        {
            if (File.Exists(TrackingPath))
            {
                var json = File.ReadAllText(TrackingPath);
                return JsonSerializer.Deserialize<Dictionary<Guid, string[]>>(json) ?? [];
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Genre rules: could not read {Path}; rule genres added earlier will not be removed", TrackingPath);
        }

        return [];
    }

    private void SaveTracking(Dictionary<Guid, string[]> tracking)
    {
        var path = TrackingPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(tracking));
        File.Move(temp, path, true);
    }
}
