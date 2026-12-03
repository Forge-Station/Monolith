using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Loadouts;

/// <summary>
/// The Forge loadout screen for one fixed role, without the role list: the round setup opens it for the job the
/// player has already chosen. The changes go to the given <paramref name="loadout"/>; the caller saves it on close.
/// </summary>
public sealed class ForgeJobLoadoutWindow : DefaultWindow
{
    private readonly ForgeLoadoutPanel _panel;
    private readonly HumanoidCharacterProfile _profile;
    private readonly RoleLoadout _loadout;
    private readonly IPrototypeManager _prototypes;

    /// <summary>True once the player changed something.</summary>
    public bool Changed { get; private set; }

    public ForgeJobLoadoutWindow(
        HumanoidCharacterProfile profile,
        RoleLoadout loadout,
        JobPrototype job,
        ICommonSession session,
        IDependencyCollection collection)
    {
        _profile = profile;
        _loadout = loadout;
        _prototypes = collection.Resolve<IPrototypeManager>();
        MinSize = new System.Numerics.Vector2(1320, 780);

        _panel = new ForgeLoadoutPanel(profile, job, session, collection, _ => loadout, _ => null, singleRole: true);
        _panel.OnNameChanged += (_, name) =>
        {
            _loadout.EntityName = name;
            Changed = true;
        };
        _panel.OnLoadoutPressed += (_, group, item) =>
        {
            Changed |= _loadout.AddLoadout(group, item, _prototypes);
            _panel.Refresh(_profile, _loadout);
        };
        _panel.OnLoadoutUnpressed += (_, group, item) =>
        {
            Changed |= _loadout.RemoveLoadout(group, item, _prototypes);
            _panel.Refresh(_profile, _loadout);
        };
        _panel.OnSaveRequested += Close;

        Contents.AddChild(_panel);
        _panel.Refresh(_profile, _loadout);
    }

    protected override void Opened()
    {
        base.Opened();
        _panel.Refresh(_profile, _loadout);
    }
}
