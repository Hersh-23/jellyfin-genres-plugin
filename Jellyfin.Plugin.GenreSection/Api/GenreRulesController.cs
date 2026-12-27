using System;
using System.Collections.Generic;
using System.Net.Mime;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.GenreSection.Configuration;
using Jellyfin.Plugin.GenreSection.Rules;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.GenreSection.Api;

/// <summary>
/// API endpoints for the genre rules editor.
/// </summary>
[ApiController]
[Route("GenreSection/Rules")]
[Authorize(Policy = Policies.RequiresElevation)]
[Produces(MediaTypeNames.Application.Json)]
public class GenreRulesController : ControllerBase
{
    private readonly GenreRuleService _service;

    /// <summary>
    /// Initializes a new instance of the <see cref="GenreRulesController"/> class.
    /// </summary>
    /// <param name="service">The rule service.</param>
    public GenreRulesController(GenreRuleService service)
    {
        _service = service;
    }

    /// <summary>
    /// Lists the items a rule would match, without changing anything.
    /// </summary>
    /// <param name="rule">The rule.</param>
    /// <returns>The matching items.</returns>
    [HttpPost("Preview")]
    public ActionResult<RulePreviewResult> Preview([FromBody] GenreRule rule)
        => _service.Preview(rule);

    /// <summary>
    /// Applies the saved rules to the whole library now (only reports changes while dry run mode is on).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A summary.</returns>
    [HttpPost("Apply")]
    public async Task<ActionResult<RuleRunResult>> Apply(CancellationToken cancellationToken)
        => await _service.ApplyAsync(null, null, cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// Shows what the given rules would change in the whole library, without changing anything.
    /// The rules do not have to be saved.
    /// </summary>
    /// <param name="request">The rules to test.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Every change that would be made.</returns>
    [HttpPost("DryRun")]
    public async Task<ActionResult<RuleRunResult>> DryRun([FromBody] RulesDryRunRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await _service.DryRunAsync(request.RulesEnabled, request.Rules ?? [], cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Lists the values in the library for a field (genres, tags, studios, collections, ratings).
    /// </summary>
    /// <param name="field">The field.</param>
    /// <returns>The values.</returns>
    [HttpGet("Values")]
    public ActionResult<IReadOnlyList<string>> GetValues([FromQuery] RuleField field)
        => Ok(_service.GetValues(field));
}
