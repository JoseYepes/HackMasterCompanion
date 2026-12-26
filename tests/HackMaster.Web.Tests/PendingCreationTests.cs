using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Account;

namespace HackMaster.Web.Tests;

/// <summary>El personaje a medio crear, guardado en el dispositivo (F010, US4, FR-009).</summary>
public sealed class PendingCreationTests : BunitContext
{
    private const string Key = "hackmaster.creation";
    private static readonly DateTimeOffset At = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    private readonly BunitJSModuleInterop _module;

    public PendingCreationTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _module = JSInterop.SetupModule(IndexedStore.ModulePath);
    }

    private static CharacterCreation Creation(int minute = 0, string id = "a") => new() { Id = id, Name = "Grimbold", Step = 3, StartedAt = At, UpdatedAt = At.AddMinutes(minute) };

    private void Stored(string json, string key = Key) => _module.Setup<string?>("get", key).SetResult(json);

    private static string Json(CharacterCreation? creation) => StoredData.Write(PendingCreationFile.Empty with { Creation = creation });

    [Fact]
    public async Task It_Is_Saved_With_Its_Version_And_Read_Again__FR009()
    {
        var pending = new PendingCreation(new IndexedStore(JSInterop.JSRuntime));

        Assert.Null(await pending.SaveAsync(Creation()));

        var saved = _module.Invocations["set"].Last();
        Assert.Equal((Key, Json(Creation())), ((string)saved.Arguments[0]!, (string)saved.Arguments[1]!));
        Stored((string)saved.Arguments[1]!);
        var other = new PendingCreation(new IndexedStore(JSInterop.JSRuntime));
        await other.LoadAsync();
        Assert.Equal(("Grimbold", 3), (other.Current!.Name, other.Current.Step));
    }

    [Fact]
    public async Task What_Another_Tab_Changed_Is_Not_Overwritten__FR009()
    {
        var pending = new PendingCreation(new IndexedStore(JSInterop.JSRuntime));
        await pending.SaveAsync(Creation());
        Stored(Json(Creation(minute: 5)));

        Assert.Contains("otra pestaña", await pending.SaveAsync(Creation(minute: 6)), StringComparison.Ordinal);
        Assert.Single(_module.Invocations["set"]);
    }

    [Fact]
    public async Task Once_Finished_In_Another_Tab_It_Does_Not_Come_Back__FR008()
    {
        var pending = new PendingCreation(new IndexedStore(JSInterop.JSRuntime));
        await pending.SaveAsync(Creation());
        Stored(Json(null));

        Assert.NotNull(await pending.SaveAsync(Creation(minute: 6)));
    }

    [Fact]
    public async Task Damaged_Data_Is_Kept_Until_It_Is_Discarded__Constitution_V()
    {
        Stored("{ roto");
        var pending = new PendingCreation(new IndexedStore(JSInterop.JSRuntime));
        await pending.LoadAsync();

        Assert.NotNull(pending.LoadError);
        Assert.NotNull(await pending.SaveAsync(Creation()));
        Assert.Empty(_module.Invocations["set"]);

        await pending.DiscardAsync();
        Assert.Null(pending.LoadError);
        Assert.Equal(Json(null), _module.Invocations["set"].Last().Arguments[1]);
    }

    [Fact]
    public async Task What_Another_Tab_Started_Is_Not_Discarded__US4_2()
    {
        var pending = new PendingCreation(new IndexedStore(JSInterop.JSRuntime));
        await pending.SaveAsync(Creation());
        Stored(Json(Creation(id: "b")));

        Assert.Contains("otra pestaña", await pending.DiscardAsync(), StringComparison.Ordinal);
        Assert.Single(_module.Invocations["set"]);
        Assert.NotNull(pending.Current);
    }

    [Fact]
    public async Task What_Can_Be_Read_Again_Is_Not_Discarded_As_Damaged__US4_2()
    {
        Stored("{ roto");
        var pending = new PendingCreation(new IndexedStore(JSInterop.JSRuntime));
        await pending.LoadAsync();
        Stored(Json(Creation()));

        Assert.NotNull(await pending.DiscardAsync());
        Assert.Empty(_module.Invocations["set"]);
    }

    [Fact]
    public async Task Each_Account_Has_Its_Own_And_It_Is_Not_Synced__FR009()
    {
        var session = new AccountSession();
        session.SetAccount("cuenta-a");
        var store = new IndexedStore(JSInterop.JSRuntime, session);
        var synced = false;
        store.Written += (_, _) =>
        {
            synced = true;
            return Task.CompletedTask;
        };
        var pending = new PendingCreation(store, session);
        await pending.SaveAsync(Creation());

        session.SetAccount("cuenta-b");
        await pending.LoadAsync();

        Assert.Null(pending.Current);
        Assert.False(synced);
        Assert.NotEqual(Key, _module.Invocations["set"].Last().Arguments[0]);
    }
}
