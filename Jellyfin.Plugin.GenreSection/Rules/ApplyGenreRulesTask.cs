using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// Scheduled task (Dashboard → Scheduled Tasks) that applies the genre rules to the whole library.
/// </summary>
public class ApplyGenreRulesTask : IScheduledTask
{
    private readonly GenreRuleService _service;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApplyGenreRulesTask"/> class.
    /// </summary>
    /// <param name="service">The rule service.</param>
    public ApplyGenreRulesTask(GenreRuleService service)
    {
        _service = service;
    }

    /// <inheritdoc />
    public string Name => "Apply genre rules";

    /// <inheritdoc />
    public string Key => "GenreSectionApplyRules";

    /// <inheritdoc />
    public string Description => "Adds the genres of the Genre Section rules to matching movies and series, and removes genres whose rule no longer matches.";

    /// <inheritdoc />
    public string Category => "Genre Section";

    /// <inheritdoc />
    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
        => _service.ApplyAsync(null, progress, cancellationToken);

    /// <inheritdoc />
    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        // Rules already run after every library scan, after metadata refreshes and when they are saved.
        return [];
    }
}
