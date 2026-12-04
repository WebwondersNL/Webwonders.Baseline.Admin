using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Core.DependencyInjection;
using Webwonders.Baseline.Admin.Attributes;
using Webwonders.Baseline.Admin.Caching;
using Webwonders.Baseline.Admin.OpenApi;
using Webwonders.Baseline.Admin.Persistence;
using Webwonders.Baseline.Admin.Security;
using Webwonders.Baseline.Admin.Services;
using Webwonders.Baseline.Admin.Stores;

namespace Webwonders.Baseline.Admin.Configuration;

public static class UmbracoBuilderExtensions
{
    private const string BackOfficeAuthenticationScheme = "OpenIddict.Validation.AspNetCore";

    /// <summary>
    /// Adds the Admin section services. Called by <see cref="WebwondersAdminComposer"/>; safe to call more than once.
    /// </summary>
    public static IUmbracoBuilder AddWebwondersAdmin(this IUmbracoBuilder builder)
    {
        var registry = GetOrAddRegistry(builder.Services);
        if (builder.Services.Any(s => s.ServiceType == typeof(WebwondersAdminMarker)))
            return builder;

        builder.Services.AddSingleton<WebwondersAdminMarker>();
        builder.Services.TryAddSingleton<IAdminSettingsRegistry>(registry);
        builder.Services.TryAddSingleton<AdminSettingsCache>();
        builder.Services.TryAddSingleton<IAdminSettingsService, AdminSettingsService>();
        builder.Services.TryAddSingleton(typeof(IAdminSettings<>), typeof(AdminSettings<>));
        builder.Services.TryAddSingleton<IAdminSettingsRepository, AdminSettingsRepository>();
        builder.Services.TryAddSingleton<DatabaseAdminSettingsStore>();
        builder.Services.TryAddSingleton<IAdminSettingsStore>(sp => sp.GetRequiredService<DatabaseAdminSettingsStore>());

        builder.Services.AddSingleton<IAuthorizationHandler, AdminSectionAccessHandler>();
        builder.Services.AddAuthorization(options =>
            options.AddPolicy(Constants.SectionAccessPolicy, policy =>
            {
                policy.AuthenticationSchemes.Add(BackOfficeAuthenticationScheme);
                policy.Requirements.Add(new AdminSectionAccessRequirement(Constants.SectionAlias));
            }));

        builder.Services.ConfigureOptions<ConfigureAdminSwaggerGenOptions>();
        builder.Services.AddSingleton<IOperationIdHandler, AdminOperationIdHandler>();

        builder.CacheRefreshers().Add<AdminSettingsCacheRefresher>();

        return builder;
    }

    /// <summary>Registers a settings class tagged with <see cref="AdminSettingsAttribute"/>.</summary>
    /// <exception cref="InvalidOperationException">The class is not valid or its alias is already used.</exception>
    public static IUmbracoBuilder AddAdminSettings<T>(this IUmbracoBuilder builder, Action<AdminSettingsRegistrationOptions>? configure = null)
        where T : class, new()
        => builder.AddAdminSettings(typeof(T), configure);

    /// <inheritdoc cref="AddAdminSettings{T}"/>
    public static IUmbracoBuilder AddAdminSettings(this IUmbracoBuilder builder, Type type, Action<AdminSettingsRegistrationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(type);
        builder.AddWebwondersAdmin();

        var options = new AdminSettingsRegistrationOptions();
        configure?.Invoke(options);

        var descriptor = GetOrAddRegistry(builder.Services).Register(type, options.StoreType);
        if (descriptor.StoreType is not null)
            builder.Services.TryAddScoped(descriptor.StoreType);

        return builder;
    }

    /// <summary>Registers every class in the assembly that is tagged with <see cref="AdminSettingsAttribute"/>.</summary>
    public static IUmbracoBuilder AddAdminSettingsFromAssembly(this IUmbracoBuilder builder, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        var types = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.GetCustomAttribute<AdminSettingsAttribute>(inherit: false) is not null)
            .OrderBy(t => t.FullName, StringComparer.Ordinal);

        foreach (var type in types)
            builder.AddAdminSettings(type);

        return builder;
    }

    private static AdminSettingsRegistry GetOrAddRegistry(IServiceCollection services)
    {
        var existing = services
            .FirstOrDefault(s => s.ServiceType == typeof(AdminSettingsRegistry) && s.ImplementationInstance is not null)
            ?.ImplementationInstance as AdminSettingsRegistry;
        if (existing is not null)
            return existing;

        var registry = new AdminSettingsRegistry();
        services.AddSingleton(registry);
        return registry;
    }

    private sealed class WebwondersAdminMarker;
}
