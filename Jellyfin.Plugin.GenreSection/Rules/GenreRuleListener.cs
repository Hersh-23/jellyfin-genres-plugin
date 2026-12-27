using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Plugins;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// Re-applies the rules when items are added or their metadata is refreshed (which replaces their genres),
/// and over the whole library when the rules are saved.
/// </summary>
public sealed class GenreRuleListener : IHostedService, IDisposable
{
    private static readonly TimeSpan ItemDelay = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ConfigDelay = TimeSpan.FromSeconds(2);

    private readonly ILibraryManager _libraryManager;
    private readonly GenreRuleService _service;
    private readonly ILogger<GenreRuleListener> _logger;
    private readonly object _sync = new();
    private readonly HashSet<Guid> _pendingItems = [];
    private readonly Timer _timer;
    private bool _pendingFullRun;
    private bool _stopped;

    /// <summary>
    /// Initializes a new instance of the <see cref="GenreRuleListener"/> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="service">The rule service.</param>
    /// <param name="logger">The logger.</param>
    public GenreRuleListener(ILibraryManager libraryManager, GenreRuleService service, ILogger<GenreRuleListener> logger)
    {
        _libraryManager = libraryManager;
        _service = service;
        _logger = logger;
        _timer = new Timer(OnTimer, null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _libraryManager.ItemAdded += OnItemChanged;
        _libraryManager.ItemUpdated += OnItemChanged;
        if (Plugin.Instance is not null)
        {
            Plugin.Instance.ConfigurationChanged += OnConfigurationChanged;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _libraryManager.ItemAdded -= OnItemChanged;
        _libraryManager.ItemUpdated -= OnItemChanged;
        if (Plugin.Instance is not null)
        {
            Plugin.Instance.ConfigurationChanged -= OnConfigurationChanged;
        }

        lock (_sync)
        {
            _stopped = true;
            _timer.Change(Timeout.Infinite, Timeout.Infinite);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Dispose() => _timer.Dispose();

    private void OnItemChanged(object? sender, ItemChangeEventArgs e)
    {
        var item = e.Item;
        if (item is not (Movie or Series) || item.IsVirtualItem || _service.IsOwnWrite(item.Id))
        {
            return;
        }

        // In dry run mode only whole-library runs report changes, so a scan does not log every item twice.
        if (Plugin.Instance?.Configuration.RulesDryRun ?? false)
        {
            return;
        }

        lock (_sync)
        {
            if (_stopped)
            {
                return;
            }

            _pendingItems.Add(item.Id);
            if (!_pendingFullRun)
            {
                _timer.Change(ItemDelay, Timeout.InfiniteTimeSpan);
            }
        }
    }

    private void OnConfigurationChanged(object? sender, BasePluginConfiguration e)
    {
        lock (_sync)
        {
            if (_stopped)
            {
                return;
            }

            _pendingFullRun = true;
            _pendingItems.Clear();
            _timer.Change(ConfigDelay, Timeout.InfiniteTimeSpan);
        }
    }

    private void OnTimer(object? state)
    {
        bool fullRun;
        Guid[] items;
        lock (_sync)
        {
            fullRun = _pendingFullRun;
            items = [.. _pendingItems];
            _pendingFullRun = false;
            _pendingItems.Clear();
        }

        if (!fullRun && items.Length == 0)
        {
            return;
        }

        _ = RunAsync(fullRun ? null : items);
    }

    private async Task RunAsync(Guid[]? items)
    {
        try
        {
            await _service.ApplyAsync(items, null, CancellationToken.None).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // A failed background run must not crash the server.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "Genre rules: applying the rules failed");
        }
    }
}
