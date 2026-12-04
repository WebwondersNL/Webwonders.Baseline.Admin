using Asp.Versioning;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Api.Common.OpenApi;

namespace Webwonders.Baseline.Admin.OpenApi;

/// <summary>Uses Umbraco's operation id conventions (e.g. <c>GetSettingsByAlias</c>) for this package's controllers.</summary>
internal sealed class AdminOperationIdHandler : OperationIdHandler
{
    public AdminOperationIdHandler(IOptions<ApiVersioningOptions> apiVersioningOptions)
        : base(apiVersioningOptions)
    {
    }

    protected override bool CanHandle(ApiDescription apiDescription, ControllerActionDescriptor controllerActionDescriptor) =>
        controllerActionDescriptor.ControllerTypeInfo.Namespace?.StartsWith("Webwonders.Baseline.Admin", StringComparison.Ordinal) ?? false;
}
