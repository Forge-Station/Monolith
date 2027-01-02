#nullable enable
using System.Collections.Generic;
using System.Globalization; // Forge-Change
using System.Reflection; // Forge-Change
using System.Threading; // WOLFGATE: AsyncLocal for the returned-pair guard
using Content.Client.IoC;
using Content.Client.Parallax.Managers;
//using Content.IntegrationTests.Tests._WG.Vehicles;
using Content.Client.Sprite;
using Content.IntegrationTests.Tests.Destructible;
using Content.IntegrationTests.Tests.DeviceNetwork;
using Content.Server.GameTicking;
using Content.Shared.CCVar;
using Content.Shared.Players;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Localization; // Forge-Change
using Robust.Shared.Log;
using Robust.Shared.Network;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Pair;

/// <summary>
/// This object wraps a pooled server+client pair.
/// </summary>
public sealed partial class TestPair : RobustIntegrationTest.TestPair, IAsyncDisposable // WOLFGATE: dispose skips a pair the test already returned
{
    private List<NetUserId> _modifiedProfiles = new();

    // WOLFGATE START: a returned pair can be borrowed by another test before this test's `await using` disposes it
    // The engine's DisposeAsync then sees InUse and kills the other test's pair, so remember the clean return per test.
    private static readonly AsyncLocal<(TestPair Pair, int Borrows, string Test)?> Returned = new();

    /// <summary>Returns the pair to the pool and remembers, for this test only, that it did.</summary>
    public new ValueTask CleanReturnAsync()
    {
        // Set outside an async method, so the caller's flow keeps it.
        var history = ExtendedTestHistory;
        Returned.Value = (this, history.Count, history.Count > 0 ? history[^1].TestName : string.Empty);
        return base.CleanReturnAsync();
    }

    /// <summary>Dirty-disposes the pair unless this test returned it and it has since gone to another test.</summary>
    public new async ValueTask DisposeAsync()
    {
        var history = ExtendedTestHistory;
        if (Returned.Value is { } returned
            && returned.Pair == this
            && (history.Count == returned.Borrows || history[^1]?.TestName != returned.Test))
        {
            return;
        }

        await base.DisposeAsync();
    }
    // WOLFGATE END

    public ContentPlayerData? PlayerData => Player?.Data.ContentData();

    protected override async Task Initialize()
    {
        var settings = (PoolSettings)Settings;
        if (!settings.DummyTicker)
        {
            var gameTicker = Server.System<ServerGameTicker>();
            await Server.WaitPost(() => gameTicker.RestartRound());
        }
    }

    public override async Task RevertModifiedCvars()
    {
        // I just love order dependent cvars
        // I.e., cvars that when changed automatically cause others to also change.
        var modified = ModifiedServerCvars.TryGetValue(CCVars.PanicBunkerEnabled.Name, out var panik);

        await base.RevertModifiedCvars();

        if (!modified)
            return;

        await Server.WaitPost(() => Server.CfgMan.SetCVar(CCVars.PanicBunkerEnabled.Name, panik!));
        ClearModifiedCvars();
    }

    protected override async Task ApplySettings(IIntegrationInstance instance, PairSettings n)
    {
        var wolfgate = TestContext.CurrentContext.Test.ClassName?.Contains(".Tests._WG.") == true; // Forge-Change
        var next = (PoolSettings)n;
        await base.ApplySettings(instance, next);
        var cfg = instance.CfgMan;
        await instance.WaitPost(() =>
        {
            ApplyTestCulture(instance.Resolve<ILocalizationManager>(), wolfgate); // Forge-Change

            if (cfg.IsCVarRegistered(CCVars.GameDummyTicker.Name))
                cfg.SetCVar(CCVars.GameDummyTicker, next.DummyTicker);

            if (cfg.IsCVarRegistered(CCVars.GameLobbyEnabled.Name))
                cfg.SetCVar(CCVars.GameLobbyEnabled, next.InLobby);

            if (cfg.IsCVarRegistered(CCVars.GameMap.Name))
                cfg.SetCVar(CCVars.GameMap, next.Map);

            if (cfg.IsCVarRegistered(CCVars.AdminLogsEnabled.Name))
                cfg.SetCVar(CCVars.AdminLogsEnabled, next.AdminLogsEnabled);
        });
    }

    // Forge-Change-Start: Wolfgate tests assert English text, everything else runs in the game's own Russian
    private static readonly CultureInfo GameCulture = new("ru-RU");
    private static readonly CultureInfo WolfgateCulture = new("en-US");

    private static void ApplyTestCulture(ILocalizationManager loc, bool wolfgate)
    {
        var culture = wolfgate ? WolfgateCulture : GameCulture;
        if (!loc.HasCulture(culture) || loc.DefaultCulture?.Name == culture.Name)
            return;

        loc.SetCulture(culture);
        // Wolfgate en-US tests must not fall back to ru-RU, or ss14-ru ent-* overrides replace YAML English names.
        if (wolfgate)
            loc.SetFallbackCulture();
        else
            loc.SetFallbackCulture(WolfgateCulture);

        // Prototype names are cached in the culture they were first read in, and the engine has no public flush.
        for (var type = loc.GetType(); type != null; type = type.BaseType)
        {
            if (type.GetMethod("FlushEntityCache", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is not { } flush)
                continue;

            flush.Invoke(loc, null);
            return;
        }

        throw new MissingMethodException(loc.GetType().Name, "FlushEntityCache");
    }
    // Forge-Change-End

    protected override RobustIntegrationTest.ClientIntegrationOptions ClientOptions()
    {
        var opts = base.ClientOptions();

        opts.LoadTestAssembly = false;
        opts.ContentStart = true;
        opts.FailureLogLevel = LogLevel.Warning;
        opts.Options = new()
        {
            LoadConfigAndUserData = false,
        };

        opts.BeforeStart += () =>
        {
            IoCManager.Resolve<IModLoader>().SetModuleBaseCallbacks(new ClientModuleTestingCallbacks
                {
                    ClientBeforeIoC = () =>
                    {
                        IoCManager.Register<IParallaxManager, DummyParallaxManager>(true);
                        // Before the engine decodes every RSI into one retained pool.
                        TestClientHooks.LimitImagePool();
                    },
                    ClientPostInit = () =>
                    {
                        SpriteTreeGuardSystem.Repair = TestClientHooks.OnFrame;
                        TestClientHooks.ReleaseImageMemory();
                    },
                });
        };
        return opts;
    }

    protected override RobustIntegrationTest.ServerIntegrationOptions ServerOptions()
    {
        var opts = base.ServerOptions();

        opts.LoadTestAssembly = false;
        opts.ContentStart = true;
        opts.Options = new()
        {
            LoadConfigAndUserData = false,
        };

        opts.BeforeStart += () =>
        {
            // Server-only systems (i.e., systems that subscribe to events with server-only components)
            // There's probably a better way to do this.
            var entSysMan = IoCManager.Resolve<IEntitySystemManager>();
            entSysMan.LoadExtraSystemType<DeviceNetworkTestSystem>();
            //entSysMan.LoadExtraSystemType<VehicleEventProbeSystem>();
            entSysMan.LoadExtraSystemType<TestDestructibleListenerSystem>();
        };
        return opts;
    }
}
