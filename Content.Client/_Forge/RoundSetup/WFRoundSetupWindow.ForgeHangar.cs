using System.Linq;
using Content.Client._Forge.RoundSetup;
using Content.Shared._WF.RoundSetup;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._WF.RoundSetup;

/// <summary>
/// Forge: the "My hangar" page of Crew Setup. Lists the vessels in the player's account hangar, previews the
/// stored grid and creates a ship crew that launches it. The ship page of such a crew previews the same grid.
/// </summary>
public sealed partial class WFRoundSetupWindow
{
    private ForgeHangarCrewClientSystem? _forgeHangar;
    private Guid? _forgeHangarSelected;

    private static string ForgeText(string key, params (string, object)[] args) =>
        Loc.GetString($"forge-hangar-crew-{key}", args);

    private ForgeHangarCrewClientSystem ForgeHangar()
    {
        if (_forgeHangar != null)
            return _forgeHangar;

        _forgeHangar = _entities.System<ForgeHangarCrewClientSystem>();
        _forgeHangar.Changed += ForgeHangarChanged;
        OnClose += () =>
        {
            if (_forgeHangar != null)
                _forgeHangar.Changed -= ForgeHangarChanged;
            _forgeHangar = null;
        };
        return _forgeHangar;
    }

    private void ForgeHangarChanged() => _deferredRefresh = true;

    private void OpenForgeHangar()
    {
        _forgeHangarSelected = null;
        ForgeHangar().RequestList();
        Navigate(SetupView.ForgeHangar);
    }

    private Button ForgeHangarButton(WFRoundSetupState state)
    {
        var button = new Button
        {
            Name = "RoundSetupForgeHangar",
            Text = ForgeText("open"),
            ToolTip = ForgeText("open-help"),
            MinHeight = 40,
            HorizontalExpand = true,
            Disabled = !state.CanJoin,
        };
        ForgeStyled(button);
        button.OnPressed += _ => OpenForgeHangar();
        return button;
    }

    /// <summary>Matches the caption style of the window's own buttons.</summary>
    private static Button ForgeStyled(Button button)
    {
        button.Label.Visible = false;
        var caption = PlainDescription(button.Text ?? string.Empty);
        caption.MouseFilter = MouseFilterMode.Ignore;
        button.AddChild(caption);
        return button;
    }

    private void BuildForgeHangar(WFRoundSetupState state)
    {
        var hangar = ForgeHangar();
        _pageScroll.Visible = false;
        _shipPage.Visible = true;

        var details = Column(8);
        details.AddChild(Button("back-create", OpenCreate));
        var heading = PlainDescription(ForgeText("title"));
        heading.StyleClasses.Add("WFRoundSetupHeading");
        details.AddChild(heading);
        details.AddChild(PlainDescription(ForgeText("help")));

        var preview = GetShipPreview();
        var vessels = hangar.Vessels;
        if (!hangar.Enabled)
        {
            details.AddChild(PlainDescription(ForgeText("disabled")));
            preview.ShowMessage("wf-ship-preview-no-vessel");
            AddShipPreviewLayout(details, preview);
            return;
        }

        if (vessels == null)
        {
            details.AddChild(PlainDescription(ForgeText("loading")));
            preview.ShowMessage("wf-ship-preview-loading");
            AddShipPreviewLayout(details, preview);
            return;
        }

        if (vessels.Count == 0)
        {
            details.AddChild(PlainDescription(ForgeText("empty")));
            preview.ShowMessage("wf-ship-preview-no-vessel");
            AddShipPreviewLayout(details, preview);
            return;
        }

        var selected = vessels.FirstOrDefault(vessel => vessel.VesselId == _forgeHangarSelected) ?? vessels[0];
        _forgeHangarSelected = selected.VesselId;

        foreach (var vessel in vessels)
        {
            var row = new Button
            {
                Text = ForgeText("entry", ("name", vessel.Name), ("design", vessel.DesignName)),
                ToolTip = ForgeText("entry-help", ("character", vessel.CharacterName)),
                ToggleMode = true,
                Pressed = vessel == selected,
                MinHeight = 36,
                HorizontalExpand = true,
                ClipText = true,
            };
            var id = vessel.VesselId;
            row.OnPressed += _ =>
            {
                _forgeHangarSelected = id;
                Redraw();
            };
            details.AddChild(row);
        }

        details.AddChild(PlainDescription(ForgeText("selected",
            ("name", selected.Name), ("design", selected.DesignName), ("character", selected.CharacterName))));

        var crewName = new LineEdit
        {
            Text = _newTitle,
            PlaceHolder = selected.Name,
            HorizontalExpand = true,
            ToolTip = Text("crew-title-help"),
        };
        crewName.OnTextChanged += _ => _newTitle = crewName.Text;
        details.AddChild(crewName);

        var launch = new Button
        {
            Name = "RoundSetupForgeHangarLaunch",
            Text = ForgeText("launch"),
            ToolTip = state.CanJoin ? ForgeText("launch-help") : Text("disabled-join"),
            MinHeight = 40,
            HorizontalExpand = true,
            Disabled = !state.CanJoin || state.OwnLobby != null,
        };
        ForgeStyled(launch);
        var vesselId = selected.VesselId;
        launch.OnPressed += _ =>
        {
            _message.Visible = false;
            _refreshAfterRequest = true;
            hangar.Create(vesselId, _newTitle, _newDescription);
        };
        details.AddChild(launch);

        if (hangar.TryGetGrid(selected.VesselId, out var name, out var yaml))
            preview.SetGridText("forge-hangar-" + selected.VesselId, yaml, name);
        else
            preview.ShowMessage("wf-ship-preview-loading");

        AddShipPreviewLayout(details, preview);
    }

    /// <summary>A crew launching a hangar vessel previews the stored grid, not a fresh copy of the design.</summary>
    private void ApplyForgeHangarPreview(WFRoundSetupLobby lobby, RoundSetupShipPreview preview)
    {
        if (!lobby.Hangar || lobby.Started)
            return;

        if (ForgeHangar().TryGetLobbyGrid(lobby.Id, out var vessel, out var name, out var yaml))
            preview.SetGridText("forge-hangar-" + vessel, yaml, name);
        else
            preview.ShowMessage("wf-ship-preview-loading");
    }
}
