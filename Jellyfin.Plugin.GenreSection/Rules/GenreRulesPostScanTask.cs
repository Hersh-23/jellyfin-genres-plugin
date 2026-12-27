using System;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.GenreSection.Rules;

/// <summary>
/// Applies the genre rules after every library scan.
/// </summary>
public class GenreRulesPostScanTask : ILibraryPostScanTask
{
    private readonly GenreRuleService _service;

    /// <summary>
    /// Initializes a new instance of the <see cref="GenreRulesPostScanTask"/> class.
    /// </summary>
    /// <param name="service">The rule service.</param>
    public GenreRulesPostScanTask(GenreRuleService service)
    {
        _service = service;
    }

    /// <inheritdoc />
    public Task Run(IProgress<double> progress, CancellationToken cancellationToken)
        => _service.ApplyAsync(null, progress, cancellationToken);
}
