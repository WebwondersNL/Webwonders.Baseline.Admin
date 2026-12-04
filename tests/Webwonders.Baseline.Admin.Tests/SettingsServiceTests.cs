using Webwonders.Baseline.Admin.Services;

namespace Webwonders.Baseline.Admin.Tests;

public class SettingsServiceTests
{
    // ---- copy-on-read ----

    [Fact]
    public void Get_returns_a_new_copy_every_time()
    {
        var service = new TestHost().Register<AllSettings>().CreateService();

        var first = service.Get<AllSettings>();
        var second = service.Get<AllSettings>();

        Assert.NotSame(first, second);
        Assert.NotSame(first.BlockedPaths, second.BlockedPaths);
    }

    [Fact]
    public async Task Mutating_a_returned_object_does_not_change_later_reads()
    {
        var host = new TestHost().Register<AllSettings>();
        host.DefaultStore.Data["test.all"] = """{"siteName":"Stored","blockedPaths":["/stored"],"tags":["t"]}""";
        var service = host.CreateService();

        var value = service.Get<AllSettings>();
        value.SiteName = "mutated";
        value.MaxItems = 999;
        value.BlockedPaths.Add("/evil");
        value.Tags[0] = "changed";
        value.NotStored = "mutated";

        foreach (var again in new[]
                 {
                     service.Get<AllSettings>(),
                     (AllSettings)service.Get("test.all"),
                     await service.GetAsync<AllSettings>(),
                     (AllSettings)await service.GetAsync("TEST.ALL"),
                 })
        {
            Assert.Equal("Stored", again.SiteName);
            Assert.Equal(10, again.MaxItems);
            Assert.Equal(["/stored"], again.BlockedPaths);
            Assert.Equal(["t"], again.Tags);
            Assert.Equal("class default", again.NotStored);
        }

        Assert.Equal(1, host.DefaultStore.Loads);    // still served from the cache
    }

    [Fact]
    public void The_first_read_after_a_load_is_not_the_cached_value_either()
    {
        var host = new TestHost().Register<AllSettings>();
        var service = host.CreateService();

        // The first read loads from the store; its result must not be shared with later reads.
        service.Get<AllSettings>().BlockedPaths.Add("/evil");

        Assert.Equal(["/a"], service.Get<AllSettings>().BlockedPaths);
        Assert.Equal(1, host.DefaultStore.Loads);
    }

    [Fact]
    public void IAdminSettings_Value_returns_copies()
    {
        var service = new TestHost().Register<AllSettings>().CreateService();
        IAdminSettings<AllSettings> settings = new AdminSettings<AllSettings>(service);

        settings.Value.BlockedPaths.Add("/evil");
        settings.Value.SiteName = "mutated";

        Assert.NotSame(settings.Value, settings.Value);
        Assert.Equal(["/a"], settings.Value.BlockedPaths);
        Assert.Equal("default site", settings.Value.SiteName);
    }

    [Fact]
    public async Task Concurrent_readers_get_independent_copies()
    {
        var service = new TestHost().Register<AllSettings>().CreateService();

        var results = await Task.WhenAll(Enumerable.Range(0, 50).Select(i => Task.Run(() =>
        {
            var v = service.Get<AllSettings>();
            v.BlockedPaths.Add("/" + i);
            return v.BlockedPaths.Count;
        })));

        Assert.All(results, count => Assert.Equal(2, count));
        Assert.Equal(["/a"], service.Get<AllSettings>().BlockedPaths);
    }

    // ---- saving ----

    [Fact]
    public async Task Read_modify_save_pattern()
    {
        var host = new TestHost().Register<AllSettings>();
        var service = host.CreateService();
        IAdminSettings<AllSettings> settings = new AdminSettings<AllSettings>(service);
        var userKey = Guid.NewGuid();

        var s = settings.Value;
        s.SiteName = "Saved";
        s.BlockedPaths.Add("/b");
        await service.SaveAsync(s, userKey);

        var reread = settings.Value;
        Assert.Equal("Saved", reread.SiteName);
        Assert.Equal(["/a", "/b"], reread.BlockedPaths);
        Assert.Contains("\"siteName\":\"Saved\"", host.DefaultStore.Data["test.all"]);
        Assert.Equal(userKey, host.DefaultStore.LastUserKey);
        Assert.Equal(["test.all"], host.Refreshed);

        // Mutating the saved object afterwards does not change the cache either.
        s.SiteName = "after save";
        Assert.Equal("Saved", settings.Value.SiteName);
    }

    [Fact]
    public async Task Save_by_alias()
    {
        var host = new TestHost().Register<AllSettings>();
        var service = host.CreateService();

        var s = (AllSettings)await service.GetAsync("test.all");
        s.MaxItems = 3;
        await service.SaveAsync("test.all", s);

        Assert.Equal(3, service.Get<AllSettings>().MaxItems);
    }

    [Fact]
    public async Task Saving_a_subclass_instance_uses_the_registration_of_T()
    {
        var host = new TestHost().Register<AllSettings>();
        var service = host.CreateService();

        AllSettings value = new DerivedAllSettings { SiteName = "From subclass", Extra = "not stored" };
        await service.SaveAsync(value);

        Assert.Equal("From subclass", service.Get<AllSettings>().SiteName);
        Assert.DoesNotContain("not stored", host.DefaultStore.Data["test.all"]);

        // Also via the alias overload, and with T = object (falls back to the runtime type's registration).
        await service.SaveAsync("test.all", new DerivedAllSettings { SiteName = "By alias" });
        Assert.Equal("By alias", service.Get<AllSettings>().SiteName);
        await service.SaveAsync<object>(new AllSettings { SiteName = "As object" });
        Assert.Equal("As object", service.Get<AllSettings>().SiteName);
    }

    [Fact]
    public async Task Saving_an_unregistered_type_throws()
    {
        var service = new TestHost().Register<AllSettings>().CreateService();
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SaveAsync(new OrderSettings()));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync("test.all", new OrderSettings()));
        Assert.Throws<ArgumentException>(() => service.Get("unknown.alias"));
    }

    [Fact]
    public async Task Invalid_values_are_not_saved()
    {
        var host = new TestHost().Register<AllSettings>();
        var service = host.CreateService();

        var s = service.Get<AllSettings>();
        s.SiteName = "";
        var ex = await Assert.ThrowsAsync<AdminSettingsValidationException>(() => service.SaveAsync(s));

        Assert.Equal("test.all", ex.Alias);
        Assert.Equal(["Site name is required"], ex.Errors["siteName"]);
        Assert.Empty(host.DefaultStore.Data);
        Assert.Empty(host.Refreshed);
    }

    [Fact]
    public async Task A_failing_store_leaves_the_cache_alone()
    {
        var host = new TestHost().Register<AllSettings>();
        var service = host.CreateService();
        service.Get<AllSettings>();
        host.DefaultStore.ThrowOnSave = new InvalidOperationException("disk full");

        var s = service.Get<AllSettings>();
        s.SiteName = "Unsaved";
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.SaveAsync(s));

        Assert.Equal("disk full", ex.Message);
        Assert.Equal("default site", service.Get<AllSettings>().SiteName);
        Assert.Empty(host.Refreshed);
        Assert.Equal(1, host.DefaultStore.Loads);
    }

    [Fact]
    public void Invalidate_clears_the_cache_and_refreshes_servers()
    {
        var host = new TestHost().Register<AllSettings>();
        var service = host.CreateService();
        service.Get<AllSettings>();

        host.DefaultStore.Data["test.all"] = """{"siteName":"Changed outside"}""";
        Assert.Equal("default site", service.Get<AllSettings>().SiteName);   // cached

        service.Invalidate<AllSettings>();
        Assert.Equal(["test.all"], host.Refreshed);
        Assert.Equal("Changed outside", service.Get<AllSettings>().SiteName);
        Assert.Equal(2, host.DefaultStore.Loads);
    }

    [Fact]
    public void Cache_refresher_clear_forces_a_reload()
    {
        var host = new TestHost().Register<AllSettings>();
        var service = host.CreateService();
        service.Get<AllSettings>();

        host.Cache.ClearAll();      // what the distributed cache refresher does on another server
        service.Get<AllSettings>();
        Assert.Equal(2, host.DefaultStore.Loads);
    }

    // ---- store resolution ----

    [Fact]
    public void Default_store_is_used_without_a_store_type()
    {
        var host = new TestHost().Register<AllSettings>();
        host.DefaultStore.Data["test.all"] = """{"siteName":"From default store"}""";
        Assert.Equal("From default store", host.CreateService().Get<AllSettings>().SiteName);
    }

    [Fact]
    public async Task Attribute_store_is_used()
    {
        var host = new TestHost().Register<AttributeStoreSettings>();
        Assert.Equal(typeof(AttributeStore), host.Registry.Descriptors.Single().StoreType);
        var service = host.CreateService();

        host.AttributeStore.Data["test.attrStore"] = """{"name":"From attribute store"}""";
        Assert.Equal("From attribute store", service.Get<AttributeStoreSettings>().Name);

        await service.SaveAsync(new AttributeStoreSettings { Name = "Saved" });
        Assert.Contains("Saved", host.AttributeStore.Data["test.attrStore"]);
        Assert.Empty(host.DefaultStore.Data);
    }

    [Fact]
    public void Builder_option_wins_over_the_attribute()
    {
        var host = new TestHost().Register<AttributeStoreSettings>(typeof(BuilderStore));
        Assert.Equal(typeof(BuilderStore), host.Registry.Descriptors.Single().StoreType);

        host.AttributeStore.Data["test.attrStore"] = """{"name":"attribute"}""";
        host.BuilderStore.Data["test.attrStore"] = """{"name":"builder"}""";
        Assert.Equal("builder", host.CreateService().Get<AttributeStoreSettings>().Name);
    }

    [Fact]
    public void Builder_option_on_re_registration_replaces_the_store()
    {
        var host = new TestHost().Register<AllSettings>().Register<AllSettings>(typeof(BuilderStore));
        Assert.Equal(typeof(BuilderStore), host.Registry.Descriptors.Single().StoreType);

        // Registering again without a store keeps the store.
        host.Register<AllSettings>();
        Assert.Equal(typeof(BuilderStore), host.Registry.Descriptors.Single().StoreType);
    }

    [Fact]
    public async Task Typed_store_is_adapted()
    {
        var host = new TestHost().Register<TypedStoreSettings>(typeof(TypedStore));
        var service = host.CreateService();

        Assert.Equal("default", service.Get<TypedStoreSettings>().Name);  // null from the store = defaults
        service.Invalidate<TypedStoreSettings>();

        var stored = new TypedStoreSettings { Name = "From typed store", Items = ["a"] };
        host.TypedStore.Value = stored;
        var read = service.Get<TypedStoreSettings>();
        Assert.Equal("From typed store", read.Name);
        Assert.NotSame(stored, read);                       // the store's own object is not handed out
        read.Items.Add("evil");
        Assert.Equal(["a"], service.Get<TypedStoreSettings>().Items);
        Assert.Equal(["a"], stored.Items);

        read.Name = "Saved";
        await service.SaveAsync(read);
        Assert.Equal("Saved", host.TypedStore.Value!.Name);
        Assert.NotSame(read, host.TypedStore.Value);        // the store gets its own copy
    }
}
