using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Api.Common.Attributes;
using Umbraco.Cms.Api.Management.Controllers;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Routing;
using Webwonders.Baseline.Admin.Models;
using Webwonders.Baseline.Admin.Services;

namespace Webwonders.Baseline.Admin.Controllers;

/// <summary>
/// Management API for the Admin section: <c>/umbraco/webwonders-admin/api/v1</c>.
/// Requires a backoffice user with access to the <c>Webwonders.Admin</c> section.
/// </summary>
[ApiVersion("1.0")]
[MapToApi(Constants.ApiName)]
[ApiExplorerSettings(GroupName = "Admin settings")]
[Authorize(Policy = Constants.SectionAccessPolicy)]
[BackOfficeRoute("webwonders-admin/api/v{version:apiVersion}")]
public sealed class AdminSettingsController : ManagementApiControllerBase
{
    private readonly IAdminSettingsRegistry _registry;
    private readonly IAdminSettingsService _settingsService;
    private readonly IBackOfficeSecurityAccessor _backOfficeSecurityAccessor;
    private readonly ILogger<AdminSettingsController> _logger;

    public AdminSettingsController(
        IAdminSettingsRegistry registry,
        IAdminSettingsService settingsService,
        IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
        ILogger<AdminSettingsController> logger)
    {
        _registry = registry;
        _settingsService = settingsService;
        _backOfficeSecurityAccessor = backOfficeSecurityAccessor;
        _logger = logger;
    }

    /// <summary>The whole tree: packages with their settings pages.</summary>
    [HttpGet("tree")]
    [ProducesResponseType(typeof(IEnumerable<AdminTreePackageModel>), StatusCodes.Status200OK)]
    public IActionResult GetTree() => Ok(AdminSettingsEditorMapper.BuildTree(_registry.Descriptors));

    /// <summary>The schema and current values of a settings page.</summary>
    [HttpGet("settings/{alias}")]
    [ProducesResponseType(typeof(AdminSettingsResponseModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSettings(string alias, CancellationToken cancellationToken)
    {
        if (!_registry.TryGet(alias, out var descriptor))
            return NotFound();

        var value = await _settingsService.GetAsync(descriptor.Alias, cancellationToken);
        return Ok(AdminSettingsEditorMapper.BuildResponse(descriptor, value));
    }

    /// <summary>Converts, validates and saves the values of a settings page.</summary>
    [HttpPut("settings/{alias}")]
    [ProducesResponseType(typeof(AdminSettingsResponseModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AdminValidationErrorResponseModel), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SaveSettings(string alias, [FromBody] AdminSettingsSaveRequestModel? request, CancellationToken cancellationToken)
    {
        if (!_registry.TryGet(alias, out var descriptor))
            return NotFound();

        // Start from a copy of the current values, so properties missing from the request keep their value
        // and the cached instance is never modified.
        var current = await _settingsService.GetAsync(descriptor.Alias, cancellationToken);
        var updated = AdminSettingsSerializer.Clone(descriptor, current);

        var errors = AdminSettingsEditorMapper.ApplyEditorValues(descriptor, updated, request?.Values ?? new Dictionary<string, System.Text.Json.Nodes.JsonNode?>());
        if (errors.Count > 0)
            return BadRequest(new AdminValidationErrorResponseModel { Errors = errors });

        try
        {
            await _settingsService.SaveAsync(descriptor.Alias, updated, _backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser?.Key, cancellationToken);
        }
        catch (AdminSettingsValidationException ex)
        {
            return BadRequest(new AdminValidationErrorResponseModel { Errors = ex.Errors });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Saving admin settings {Alias} failed", descriptor.Alias);
            return Problem(
                title: "Saving the settings failed",
                detail: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError);
        }

        var saved = await _settingsService.GetAsync(descriptor.Alias, cancellationToken);
        return Ok(AdminSettingsEditorMapper.BuildResponse(descriptor, saved));
    }
}
