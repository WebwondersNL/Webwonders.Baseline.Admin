using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Umbraco.Cms.Api.Management.OpenApi;

namespace Webwonders.Baseline.Admin.OpenApi;

/// <summary>Adds the <c>webwonders-admin</c> Swagger document (<c>/umbraco/swagger/webwonders-admin/swagger.json</c>).</summary>
internal sealed class ConfigureAdminSwaggerGenOptions : IConfigureOptions<SwaggerGenOptions>
{
    public void Configure(SwaggerGenOptions options)
    {
        options.SwaggerDoc(Constants.ApiName, new OpenApiInfo
        {
            Title = "Webwonders Admin API",
            Version = "1.0",
            Description = "Backoffice API of the Webwonders Admin section.",
        });

        options.OperationFilter<AdminBackOfficeSecurityRequirementsOperationFilter>();
    }
}

/// <summary>Marks the operations of the <c>webwonders-admin</c> document as requiring a backoffice user.</summary>
internal sealed class AdminBackOfficeSecurityRequirementsOperationFilter : BackOfficeSecurityRequirementsOperationFilterBase
{
    protected override string ApiName => Constants.ApiName;
}
