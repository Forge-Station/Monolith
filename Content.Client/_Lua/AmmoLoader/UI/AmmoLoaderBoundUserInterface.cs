// LuaCorp - This file is licensed under AGPLv3
// Copyright (c) 2026 LuaCorp Contributors
// See AGPLv3.txt for details.

using Content.Client._Forge.ShipAmmo; // Forge-Change
using Content.Shared._Forge.ShipAmmo; // Forge-Change
using Content.Shared._Lua.AmmoLoader;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Lua.AmmoLoader.UI;

[UsedImplicitly]
public sealed class AmmoLoaderBoundUserInterface : BoundUserInterface
{
    private ShipAmmoLoaderWindow? _window; // Forge-Change: the table window replaces the old drag-and-drop one

    public AmmoLoaderBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        // Forge-Change-Start: table window with per-gun feed profiles.
        _window = this.CreateWindow<ShipAmmoLoaderWindow>();
        _window.SetSource(Owner);
        _window.OnUnloadOne += (protoId, emptyOnly) => SendMessage(new AmmoLoaderUnloadOneMessage(protoId, emptyOnly));
        _window.OnUnloadTurret += turret => SendMessage(new AmmoLoaderUnloadTurretMessage(turret));
        _window.OnFeedTurret += turret => SendMessage(new ShipAmmoFeedTurretMessage(turret));
        _window.OnFeedAll += () => SendMessage(new AmmoLoaderReplenishMessage());
        _window.OnSetProfile += (turret, mode, ammo) => SendMessage(new ShipAmmoSetProfileMessage(turret, mode, ammo));
        // Forge-Change-End
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is AmmoLoaderBoundUserInterfaceState ammoState) _window?.UpdateState(ammoState);
    }
}
