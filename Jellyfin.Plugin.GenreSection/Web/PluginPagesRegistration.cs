using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.GenreSection.Web;

/// <summary>
/// Registers the settings page with Plugin Pages when the server starts.
/// </summary>
public class PluginPagesRegistration : IHostedService
{
    private readonly ILogger<PluginPagesRegistration> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginPagesRegistration"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public PluginPagesRegistration(ILogger<PluginPagesRegistration> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        // Every plugin, Plugin Pages included, is loaded before hosted services start.
        PluginPagesIntegration.Register(_logger);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
