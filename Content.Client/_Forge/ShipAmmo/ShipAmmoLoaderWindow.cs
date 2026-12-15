using Content.Client.UserInterface.Controls;
using Content.Shared._Forge.ShipAmmo;
using Content.Shared._Lua.AmmoLoader;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.ShipAmmo;

/// <summary>Window of the ammo loader: the shared overview panel.</summary>
public sealed class ShipAmmoLoaderWindow : FancyWindow
{
    private readonly ShipAmmoPanel _panel = new(storageActions: true);

    public event Action<EntProtoId, bool>? OnUnloadOne;
    public event Action<NetEntity>? OnUnloadTurret;
    public event Action<NetEntity>? OnFeedTurret;
    public event Action? OnFeedAll;
    public event Action<NetEntity, ShipAmmoFeedMode, EntProtoId?>? OnSetProfile;

    public ShipAmmoLoaderWindow()
    {
        Title = Loc.GetString("ammo-loader-window-title");
        MinSize = new System.Numerics.Vector2(1150, 680);
        SetSize = new System.Numerics.Vector2(1240, 760);
        ContentsContainer.AddChild(_panel);
        _panel.Margin = new Thickness(8);

        _panel.OnUnloadOne += (proto, empty) => OnUnloadOne?.Invoke(proto, empty);
        _panel.OnUnloadTurret += turret => OnUnloadTurret?.Invoke(turret);
        _panel.OnFeedTurret += turret => OnFeedTurret?.Invoke(turret);
        _panel.OnFeedAll += () => OnFeedAll?.Invoke();
        _panel.OnSetProfile += (turret, mode, ammo) => OnSetProfile?.Invoke(turret, mode, ammo);
    }

    public void SetSource(EntityUid owner)
    {
        _panel.SetSource(owner);
    }

    public void UpdateState(AmmoLoaderBoundUserInterfaceState state)
    {
        _panel.UpdateState(state);
    }
}
