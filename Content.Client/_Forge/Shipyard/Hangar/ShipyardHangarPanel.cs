using Content.Client.UserInterface.Controls;
using Content.Shared._Forge.Shipyard.Hangar;
using Content.Shared._NF.Bank;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;

namespace Content.Client._Forge.Shipyard.Hangar;

/// <summary>
/// Account hangar section of the shipyard console: stored vessels, store / deploy / download buttons.
/// </summary>
public sealed class ShipyardHangarPanel : BoxContainer
{
    public event Action? OnStore;
    public event Action<Guid>? OnRetrieve;
    public event Action<Guid>? OnExport;
    public event Action<NetEntity, string>? OnCompanyStore;
    public event Action<Guid>? OnCompanyRetrieve;
    public event Action? OnRefresh;

    private readonly Label _slotsLabel;
    private readonly BoxContainer _vessels;
    private readonly ConfirmButton _storeButton;
    private readonly Label _feeLabel;
    private readonly BoxContainer _company;
    private string _companyShipName = string.Empty;

    private ShipyardHangarStateMessage? _state;
    private bool _deedPresent;
    private bool _exporting;

    public ShipyardHangarPanel()
    {
        Orientation = LayoutOrientation.Vertical;
        HorizontalExpand = true;
        Margin = new Thickness(0, 4, 0, 2);

        var header = new BoxContainer { Orientation = LayoutOrientation.Horizontal };
        header.AddChild(new Label
        {
            Text = Loc.GetString("shipyard-hangar-title"),
            StyleClasses = { "LabelHeading" },
        });
        _slotsLabel = new Label
        {
            HorizontalExpand = true,
            HorizontalAlignment = HAlignment.Right,
        };
        header.AddChild(_slotsLabel);
        AddChild(header);

        _vessels = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
        };
        // No scroll container of its own: it measures as zero height. The console scrolls the whole panel.
        AddChild(_vessels);

        _feeLabel = new Label
        {
            HorizontalExpand = true,
            Visible = false,
        };
        AddChild(_feeLabel);

        _storeButton = new ConfirmButton
        {
            Text = Loc.GetString("shipyard-hangar-store-button"),
            ConfirmationText = Loc.GetString("shipyard-hangar-store-confirm-free"),
            ToolTip = Loc.GetString("shipyard-hangar-store-tooltip"),
            Disabled = true,
        };
        _storeButton.OnPressed += _ => OnStore?.Invoke();
        AddChild(_storeButton);

        _company = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            Visible = false,
        };
        AddChild(_company);

        // Shown until the server says the hangar is off, so a slow reply never hides it.
    }

    public void SetDeedPresent(bool present)
    {
        _deedPresent = present;
        UpdateStoreButton();
    }

    /// <summary>
    /// Locks the download buttons while the client is writing a file.
    /// </summary>
    public void SetExporting(bool exporting)
    {
        _exporting = exporting;
        if (_state != null)
            Populate(_state);
    }

    public void UpdateHangar(ShipyardHangarStateMessage state)
    {
        _state = state;
        Visible = state.Enabled;
        Populate(state);
    }

    private void Populate(ShipyardHangarStateMessage state)
    {
        _vessels.RemoveAllChildren();
        _slotsLabel.Text = Loc.GetString("shipyard-hangar-slots",
            ("used", state.Vessels.Count),
            ("max", state.MaxSlots));

        if (state.Vessels.Count == 0)
            _vessels.AddChild(new Label { Text = Loc.GetString("shipyard-hangar-empty") });

        foreach (var vessel in state.Vessels)
        {
            var row = new BoxContainer
            {
                Orientation = LayoutOrientation.Horizontal,
                HorizontalExpand = true,
            };
            row.AddChild(new Label
            {
                Text = Loc.GetString("shipyard-hangar-vessel-entry",
                    ("name", vessel.Name),
                    ("design", vessel.DesignName)),
                ToolTip = Loc.GetString("shipyard-hangar-vessel-tooltip", ("character", vessel.CharacterName)),
                HorizontalExpand = true,
                ClipText = true,
            });

            if (state.CanExport)
            {
                var export = new Button
                {
                    Text = Loc.GetString("shipyard-hangar-export-button"),
                    ToolTip = Loc.GetString("shipyard-hangar-export-tooltip"),
                    Disabled = _exporting,
                };
                var id = vessel.VesselId;
                export.OnPressed += _ => OnExport?.Invoke(id);
                row.AddChild(export);
            }

            var retrieve = new Button { Text = Loc.GetString("shipyard-hangar-retrieve-button") };
            var vesselId = vessel.VesselId;
            retrieve.OnPressed += _ => OnRetrieve?.Invoke(vesselId);
            row.AddChild(retrieve);

            _vessels.AddChild(row);
        }

        UpdateStoreButton();
        PopulateCompany(state.Company);
    }

    private void PopulateCompany(CompanyHangarState? company)
    {
        _company.RemoveAllChildren();
        _company.Visible = company != null;
        if (company == null)
            return;

        // The company name gets a line of its own, or a long one is cut off by the slots and the button.
        var title = Loc.GetString("company-hangar-title", ("company", company.CompanyName));
        _company.AddChild(new Label
        {
            Text = title,
            ToolTip = title,
            MouseFilter = MouseFilterMode.Pass,
            StyleClasses = { "LabelKeyText" },
            Margin = new Thickness(0, 8, 0, 0),
            HorizontalExpand = true,
            ClipText = true,
        });
        var header = new BoxContainer { Orientation = LayoutOrientation.Horizontal };
        header.AddChild(new Label
        {
            Text = Loc.GetString("shipyard-hangar-slots", ("used", company.Vessels.Count), ("max", company.MaxSlots)),
            HorizontalExpand = true,
        });
        var refresh = new Button { Text = Loc.GetString("company-hangar-refresh") };
        refresh.OnPressed += _ => OnRefresh?.Invoke();
        header.AddChild(refresh);
        _company.AddChild(header);

        foreach (var vessel in company.Vessels)
        {
            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, HorizontalExpand = true };
            row.AddChild(new Label
            {
                Text = Loc.GetString("shipyard-hangar-vessel-entry", ("name", vessel.Name), ("design", vessel.DesignName)),
                ToolTip = Loc.GetString("shipyard-hangar-vessel-tooltip", ("character", vessel.CharacterName)),
                HorizontalExpand = true,
                ClipText = true,
            });
            var retrieve = new Button { Text = Loc.GetString("shipyard-hangar-retrieve-button") };
            var id = vessel.VesselId;
            retrieve.OnPressed += _ => OnCompanyRetrieve?.Invoke(id);
            row.AddChild(retrieve);
            _company.AddChild(row);
        }

        if (company.Hulls.Count == 0)
        {
            _company.AddChild(new Label { Text = Loc.GetString("company-hangar-no-hulls") });
            return;
        }

        var name = new LineEdit
        {
            PlaceHolder = Loc.GetString("company-hangar-name-placeholder"),
            Text = _companyShipName,
            HorizontalExpand = true,
        };
        name.OnTextChanged += args => _companyShipName = args.Text;
        _company.AddChild(name);

        foreach (var hull in company.Hulls)
        {
            var price = BankSystemExtensions.ToSpesoString(hull.Fee);
            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, HorizontalExpand = true };
            row.AddChild(new Label
            {
                Text = Loc.GetString("company-hangar-hull", ("name", hull.Name), ("cost", price)),
                HorizontalExpand = true,
                ClipText = true,
            });
            var store = new ConfirmButton
            {
                Text = Loc.GetString("shipyard-hangar-store-button"),
                ConfirmationText = Loc.GetString("company-hangar-store-confirm", ("cost", price)),
                Disabled = company.Vessels.Count >= company.MaxSlots,
            };
            var target = hull.Hull;
            store.OnPressed += _ => OnCompanyStore?.Invoke(target, _companyShipName);
            row.AddChild(store);
            _company.AddChild(row);
        }
    }

    private void UpdateStoreButton()
    {
        _storeButton.Disabled = !_deedPresent ||
                                _state == null ||
                                _state.StoreFee == null ||
                                _state.Vessels.Count >= _state.MaxSlots;

        var fee = _deedPresent ? _state?.StoreFee : null;
        _feeLabel.Visible = fee != null;
        if (fee is not { } cost)
        {
            _storeButton.ConfirmationText = Loc.GetString("shipyard-hangar-store-confirm-free");
            return;
        }

        var price = BankSystemExtensions.ToSpesoString(cost);
        _feeLabel.Text = Loc.GetString("shipyard-hangar-store-fee", ("cost", price));
        _storeButton.ConfirmationText = cost > 0
            ? Loc.GetString("shipyard-hangar-store-confirm", ("cost", price))
            : Loc.GetString("shipyard-hangar-store-confirm-free");
    }
}
