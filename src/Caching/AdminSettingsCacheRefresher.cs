using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Sync;

namespace Webwonders.Baseline.Admin.Caching;

/// <summary>
/// Distributed cache refresher for admin settings. Refreshing an alias clears it from the
/// <see cref="AdminSettingsCache"/> on every server.
/// </summary>
public sealed class AdminSettingsCacheRefresher
    : PayloadCacheRefresherBase<AdminSettingsCacheRefresherNotification, AdminSettingsCacheRefresher.JsonPayload>
{
    public static readonly Guid UniqueId = Guid.Parse(Constants.CacheRefresherId);

    private readonly AdminSettingsCache _cache;

    public AdminSettingsCacheRefresher(
        AppCaches appCaches,
        IJsonSerializer serializer,
        IEventAggregator eventAggregator,
        ICacheRefresherNotificationFactory factory,
        AdminSettingsCache cache)
        : base(appCaches, serializer, eventAggregator, factory)
    {
        _cache = cache;
    }

    public override Guid RefresherUniqueId => UniqueId;

    public override string Name => "Webwonders Admin Settings Cache Refresher";

    public override void RefreshAll()
    {
        _cache.ClearAll();
        base.RefreshAll();
    }

    public override void Refresh(JsonPayload[] payloads)
    {
        foreach (var payload in payloads)
        {
            if (string.IsNullOrEmpty(payload.Alias))
                _cache.ClearAll();
            else
                _cache.Clear(payload.Alias);
        }

        base.Refresh(payloads);
    }

    /// <summary>Payload: the alias to clear (null/empty clears everything).</summary>
    public sealed class JsonPayload
    {
        public JsonPayload()
        {
        }

        public JsonPayload(string? alias) => Alias = alias;

        public string? Alias { get; set; }
    }
}

public sealed class AdminSettingsCacheRefresherNotification : CacheRefresherNotification
{
    public AdminSettingsCacheRefresherNotification(object messageObject, MessageType messageType)
        : base(messageObject, messageType)
    {
    }
}
