using System.Linq;
using Content.Server._Lua.AmmoLoader;
using Content.Server._Mono.AmmoLoader;
using Content.Shared._Forge.ShipAmmo;
using Content.Shared._Lua.AmmoLoader;
using Content.Shared._Mono.AmmoLoader;
using Content.Shared._Mono.FireControl;
using Robust.Server.GameObjects;

namespace Content.Server._Forge.ShipAmmo;

/// <summary>
/// Feed profiles of ship guns and the ammo tab of the gunnery console. A console talks to the nearest
/// ammo loader anchored on its own ship, so no link is needed.
/// </summary>
public sealed class ShipAmmoFeedSystem : EntitySystem
{
    [Dependency] private readonly AmmoLoaderSystem _ammoLoader = default!;
    [Dependency] private readonly AmmoLoaderUiSystem _loaderUi = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    private const float ConsoleUpdateInterval = 1f;

    private readonly HashSet<EntityUid> _openTabs = new();
    private float _accumulator;

    public override void Initialize()
    {
        base.Initialize();

        // The loader's own window.
        Subs.BuiEvents<AmmoLoaderComponent>(AmmoLoaderUiKey.Key, subs =>
        {
            subs.Event<ShipAmmoSetProfileMessage>(OnLoaderSetProfile);
            subs.Event<ShipAmmoFeedTurretMessage>(OnLoaderFeedTurret);
        });

        // The ammo tab of the gunnery console.
        SubscribeLocalEvent<FireControlConsoleComponent, ShipAmmoConsoleRequestMessage>(OnConsoleRequest);
        SubscribeLocalEvent<FireControlConsoleComponent, ShipAmmoConsoleCloseMessage>(OnConsoleClose);
        SubscribeLocalEvent<FireControlConsoleComponent, ShipAmmoSetProfileMessage>(OnConsoleSetProfile);
        SubscribeLocalEvent<FireControlConsoleComponent, ShipAmmoFeedTurretMessage>(OnConsoleFeedTurret);
        SubscribeLocalEvent<FireControlConsoleComponent, AmmoLoaderUnloadTurretMessage>(OnConsoleUnloadTurret);
        SubscribeLocalEvent<FireControlConsoleComponent, AmmoLoaderReplenishMessage>(OnConsoleReplenish);
    }

    public override void Update(float frameTime)
    {
        if (_openTabs.Count == 0)
            return;

        _accumulator += frameTime;
        if (_accumulator < ConsoleUpdateInterval)
            return;

        _accumulator = 0f;
        foreach (var console in _openTabs.ToArray())
        {
            if (!Exists(console) || !_ui.IsUiOpen(console, FireControlConsoleUiKey.Key))
            {
                _openTabs.Remove(console);
                continue;
            }

            SendConsoleState(console);
        }
    }

    // --- loader window ---

    private void OnLoaderSetProfile(Entity<AmmoLoaderComponent> ent, ref ShipAmmoSetProfileMessage args)
    {
        if (TrySetProfile(ent, args))
            _loaderUi.UpdateUi(ent);
    }

    private void OnLoaderFeedTurret(Entity<AmmoLoaderComponent> ent, ref ShipAmmoFeedTurretMessage args)
    {
        if (!TryGetEntity(args.Turret, out var gun) || gun == null)
            return;

        _ammoLoader.RefreshGridGuns(ent);
        _ammoLoader.TryFeedGunNow(ent, gun.Value, args.Actor);
        _loaderUi.UpdateUi(ent);
    }

    // --- console tab ---

    private void OnConsoleRequest(Entity<FireControlConsoleComponent> ent, ref ShipAmmoConsoleRequestMessage args)
    {
        _openTabs.Add(ent);
        SendConsoleState(ent);
    }

    private void OnConsoleClose(Entity<FireControlConsoleComponent> ent, ref ShipAmmoConsoleCloseMessage args)
    {
        _openTabs.Remove(ent);
    }

    private void OnConsoleSetProfile(Entity<FireControlConsoleComponent> ent, ref ShipAmmoSetProfileMessage args)
    {
        if (!TryFindLoader(ent, out var loader))
            return;

        TrySetProfile(loader, args);
        SendConsoleState(ent);
    }

    private void OnConsoleFeedTurret(Entity<FireControlConsoleComponent> ent, ref ShipAmmoFeedTurretMessage args)
    {
        if (!TryFindLoader(ent, out var loader) || !TryGetEntity(args.Turret, out var gun) || gun == null)
            return;

        _ammoLoader.TryFeedGunNow(loader, gun.Value, args.Actor);
        SendConsoleState(ent);
    }

    private void OnConsoleUnloadTurret(Entity<FireControlConsoleComponent> ent, ref AmmoLoaderUnloadTurretMessage args)
    {
        if (!TryFindLoader(ent, out var loader) || !TryGetEntity(args.Turret, out var gun) || gun == null)
            return;

        _ammoLoader.TryUnloadTurretToLoader(loader, gun.Value, args.Actor);
        SendConsoleState(ent);
    }

    private void OnConsoleReplenish(Entity<FireControlConsoleComponent> ent, ref AmmoLoaderReplenishMessage args)
    {
        if (!TryFindLoader(ent, out var loader))
            return;

        _ammoLoader.RefreshGridGuns(loader);
        _ammoLoader.TryReplenish(loader, args.Actor, force: true);
        SendConsoleState(ent);
    }

    private void SendConsoleState(EntityUid console)
    {
        AmmoLoaderBoundUserInterfaceState? state = null;
        if (TryFindLoader(console, out var loader))
        {
            _ammoLoader.RefreshGridGuns(loader);
            state = _loaderUi.BuildState(loader);
        }

        _ui.ServerSendUiMessage(console, FireControlConsoleUiKey.Key, new ShipAmmoConsoleStateMessage(state));
    }

    /// <summary>The ammo loader anchored on the console's ship, nearest to the console.</summary>
    private bool TryFindLoader(EntityUid console, out Entity<AmmoLoaderComponent> loader)
    {
        loader = default;
        var grid = Transform(console).GridUid;
        if (grid == null)
            return false;

        var origin = _transform.GetWorldPosition(console);
        var best = float.MaxValue;
        var query = EntityQueryEnumerator<AmmoLoaderComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            if (!xform.Anchored || xform.GridUid != grid)
                continue;

            var distance = (_transform.GetWorldPosition(uid) - origin).LengthSquared();
            if (distance >= best)
                continue;

            best = distance;
            loader = (uid, comp);
        }

        return best < float.MaxValue;
    }

    private bool TrySetProfile(Entity<AmmoLoaderComponent> loader, ShipAmmoSetProfileMessage message)
    {
        if (!TryGetEntity(message.Turret, out var gun) || gun == null)
            return false;

        if (!_ammoLoader.IsTurretLinked(loader, gun.Value))
            return false;

        var profile = EnsureComp<ShipAmmoFeedComponent>(gun.Value);
        profile.Mode = message.Mode;
        profile.PreferredAmmo = message.PreferredAmmo;
        return true;
    }
}
