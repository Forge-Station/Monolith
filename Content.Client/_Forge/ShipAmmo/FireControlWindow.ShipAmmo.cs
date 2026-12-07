using Content.Shared._Forge.ShipAmmo;
using Content.Shared._Lua.AmmoLoader;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._Mono.FireControl.UI;

// Forge: the ammo tab of the gunnery console. It shows the ammo loader anchored on the same ship.
public sealed partial class FireControlWindow
{
    private ShipAmmoPanelHost? _forgeAmmo;
    private Control? _forgeBody;

    public event Action? ForgeAmmoOpened;
    public event Action? ForgeAmmoClosed;
    public event Action<NetEntity, ShipAmmoFeedMode, EntProtoId?>? ForgeSetProfile;
    public event Action<NetEntity>? ForgeFeedTurret;
    public event Action<NetEntity>? ForgeUnloadTurret;
    public event Action? ForgeFeedAll;

    /// <summary>Adds the ammo tab. Runs after the combat console layout has been composed.</summary>
    public void ForgeInitAmmoTab()
    {
        if (ContentsContainer.ChildCount == 0)
            return;

        _forgeBody = ContentsContainer.GetChild(0);

        _forgeAmmo = new ShipAmmoPanelHost { Visible = false };
        _forgeAmmo.OnBack += () => ForgeShowAmmo(false);
        _forgeAmmo.Panel.OnFeedTurret += turret => ForgeFeedTurret?.Invoke(turret);
        _forgeAmmo.Panel.OnUnloadTurret += turret => ForgeUnloadTurret?.Invoke(turret);
        _forgeAmmo.Panel.OnFeedAll += () => ForgeFeedAll?.Invoke();
        _forgeAmmo.Panel.OnSetProfile += (turret, mode, ammo) => ForgeSetProfile?.Invoke(turret, mode, ammo);
        ContentsContainer.AddChild(_forgeAmmo);

        var open = new Button
        {
            Text = Loc.GetString("ship-ammo-console-tab"),
            MinWidth = 96,
        };
        open.OnPressed += _ => ForgeShowAmmo(true);

        // The last row of the console body holds the radar toggles. The tab button goes there.
        if (_forgeBody is BoxContainer box && box.ChildCount > 0 && box.GetChild(box.ChildCount - 1) is BoxContainer footer)
            footer.AddChild(open);
        else if (_forgeBody is BoxContainer fallback)
            fallback.AddChild(open);
    }

    private void ForgeShowAmmo(bool show)
    {
        if (_forgeAmmo == null || _forgeBody == null)
            return;

        _forgeAmmo.Visible = show;
        _forgeBody.Visible = !show;

        if (show)
            ForgeAmmoOpened?.Invoke();
        else
            ForgeAmmoClosed?.Invoke();
    }

    public void ForgeSetAmmoSource(EntityUid console)
    {
        _forgeAmmo?.Panel.SetSource(console);
    }

    public void ForgeUpdateAmmo(AmmoLoaderBoundUserInterfaceState? state)
    {
        _forgeAmmo?.Update(state);
    }
}

/// <summary>Overview panel with a back button and a notice for a ship that has no loader.</summary>
public sealed class ShipAmmoPanelHost : BoxContainer
{
    public readonly Content.Client._Forge.ShipAmmo.ShipAmmoPanel Panel = new(storageActions: false);
    private readonly Label _noLoader;

    public event Action? OnBack;

    public ShipAmmoPanelHost()
    {
        Orientation = LayoutOrientation.Vertical;
        HorizontalExpand = true;
        VerticalExpand = true;
        Margin = new Thickness(6);
        SeparationOverride = 6;

        var top = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        var back = new Button { Text = Loc.GetString("ship-ammo-console-back"), MinWidth = 140 };
        back.OnPressed += _ => OnBack?.Invoke();
        top.AddChild(back);
        _noLoader = new Label
        {
            Text = Loc.GetString("ship-ammo-console-no-loader"),
            FontColorOverride = Content.Client._Forge.ShipAmmo.ShipAmmoTheme.Warn,
            VerticalAlignment = VAlignment.Center,
            Visible = false,
        };
        top.AddChild(_noLoader);
        AddChild(top);
        AddChild(Panel);
    }

    public void Update(AmmoLoaderBoundUserInterfaceState? state)
    {
        _noLoader.Visible = state == null;
        Panel.Visible = state != null;
        if (state != null)
            Panel.UpdateState(state);
    }
}
