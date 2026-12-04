using Microsoft.AspNetCore.Authorization;
using Umbraco.Cms.Api.Management.Security.Authorization;
using Umbraco.Cms.Core.Security.Authorization;

namespace Webwonders.Baseline.Admin.Security;

/// <summary>Requires the current backoffice user to have access to the given section.</summary>
public sealed class AdminSectionAccessRequirement : IAuthorizationRequirement
{
    public AdminSectionAccessRequirement(string sectionAlias) => SectionAlias = sectionAlias;

    public string SectionAlias { get; }
}

internal sealed class AdminSectionAccessHandler : MustSatisfyRequirementAuthorizationHandler<AdminSectionAccessRequirement>
{
    private readonly IAuthorizationHelper _authorizationHelper;

    public AdminSectionAccessHandler(IAuthorizationHelper authorizationHelper) => _authorizationHelper = authorizationHelper;

    protected override Task<bool> IsAuthorized(AuthorizationHandlerContext context, AdminSectionAccessRequirement requirement) =>
        Task.FromResult(
            _authorizationHelper.TryGetUmbracoUser(context.User, out var user)
            && user.AllowedSections.Contains(requirement.SectionAlias));
}
