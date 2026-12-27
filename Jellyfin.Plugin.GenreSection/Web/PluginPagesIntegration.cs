using System;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.GenreSection.Web;

/// <summary>
/// Adds the settings page to the "Plugin Settings" menu of the Plugin Pages plugin
/// (https://github.com/IAmParadox27/jellyfin-plugin-pages), when it is installed.
/// </summary>
public static class PluginPagesIntegration
{
    /// <summary>
    /// The id of the page in Plugin Pages.
    /// </summary>
    public const string PageId = "Jellyfin.Plugin.GenreSection";

    /// <summary>
    /// The URL Plugin Pages loads the page from.
    /// </summary>
    public const string PageUrl = "/GenreSection/SettingsPage";

    /// <summary>
    /// Called by Plugin Pages each time it lists its pages. Plugin Pages does not pass the user, so
    /// non-administrators are handled by the client script (which hides the menu entry) and by the page itself.
    /// </summary>
    /// <param name="id">The page id.</param>
    /// <returns>Whether the page is listed.</returns>
    public static bool IsEnabled(string id)
        => string.Equals(id, PageId, StringComparison.Ordinal)
            && (Plugin.Instance?.Configuration.ShowInPluginPages ?? false);

    /// <summary>
    /// Registers the page with Plugin Pages, if it is installed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public static void Register(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        try
        {
            var assembly = AssemblyLoadContext.All
                .SelectMany(c => c.Assemblies)
                .FirstOrDefault(a => a.GetName().Name == "Jellyfin.Plugin.PluginPages");
            if (assembly is null)
            {
                logger.LogInformation("Genre Section: Plugin Pages is not installed, so the settings page is only in the dashboard");
                return;
            }

            var method = assembly.GetType("Jellyfin.Plugin.PluginPages.PluginInterface")
                ?.GetMethod("RegisterPage", BindingFlags.Public | BindingFlags.Static);
            var payloadType = method?.GetParameters().FirstOrDefault()?.ParameterType;

            // RegisterPage takes a Newtonsoft JObject. Build it with Plugin Pages' own copy of Newtonsoft,
            // so this plugin needs no Newtonsoft reference and the types match whatever load context it lives in.
            var parse = payloadType?.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, [typeof(string)]);
            if (method is null || parse is null)
            {
                logger.LogWarning("Genre Section: this version of Plugin Pages has no RegisterPage(JObject); the settings page was not added to it");
                return;
            }

            var json = JsonSerializer.Serialize(new
            {
                id = PageId,
                url = PageUrl,
                displayText = "Genre Section",
                icon = "category",
                isEnabledAssembly = typeof(PluginPagesIntegration).Assembly.GetName().Name,
                isEnabledClass = nameof(PluginPagesIntegration),
                isEnabledMethod = nameof(IsEnabled)
            });
            method.Invoke(null, [parse.Invoke(null, [json])]);
            logger.LogInformation("Genre Section: settings page added to Plugin Pages");
        }
#pragma warning disable CA1031 // An optional integration must never stop the server from starting.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogWarning(ex, "Genre Section: could not add the settings page to Plugin Pages");
        }
    }
}
