using System.Numerics;
using Content.Client.UserInterface.Controls;
using Content.Shared._WG.Contracts;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client._WG.Contracts;

/// <summary>The contract pickup console window: lists remote courier cargo ready for the viewer's crew on this station.</summary>
public sealed class WGContractPickupWindow : FancyWindow
{
    [Dependency] private IGameTiming _timing = default!;

    public event Action<int>? OnClaim;

    private readonly Label _header;
    private readonly Label _count;
    private readonly BoxContainer _list;
    private readonly List<(Label Label, TimeSpan Deadline)> _clocks = new();
    private TimeSpan _nextTick;

    public WGContractPickupWindow()
    {
        IoCManager.InjectDependencies(this);
        Title = Loc.GetString("wg-contract-pickup-title");
        SetSize = new Vector2(640, 420);
        MinSize = new Vector2(480, 280);

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(8),
        };
        ContentsContainer.AddChild(root);

        var top = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 6),
        };
        _header = new Label
        {
            HorizontalExpand = true,
            FontColorOverride = WGContractStyle.Bright,
            ClipText = true,
        };
        _count = new Label
        {
            HorizontalAlignment = HAlignment.Right,
            FontColorOverride = WGContractStyle.Dim,
        };
        top.AddChild(_header);
        top.AddChild(_count);
        root.AddChild(top);

        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        _list = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            Margin = new Thickness(6),
        };
        scroll.AddChild(_list);
        var panel = WGContractStyle.Background(WGContractStyle.Panel, scroll);
        panel.VerticalExpand = true;
        root.AddChild(panel);
    }

    public void UpdateState(WGContractPickupState state)
    {
        _header.Text = Loc.GetString("wg-contract-pickup-station", ("station", state.StationName));
        _count.Text = Loc.GetString("wg-contract-pickup-ready-count", ("count", state.Contracts.Count));

        _list.RemoveAllChildren();
        _clocks.Clear();

        if (!state.CanHold)
        {
            AddEmptyMessage(Loc.GetString("wg-contract-board-no-character"));
            return;
        }

        if (state.Contracts.Count == 0)
        {
            AddEmptyMessage(Loc.GetString("wg-contract-pickup-empty"));
            return;
        }

        foreach (var entry in state.Contracts)
        {
            _list.AddChild(BuildCard(entry));
        }

        UpdateClocks();
    }

    private void AddEmptyMessage(string text)
    {
        _list.AddChild(new Label
        {
            Text = text,
            FontColorOverride = WGContractStyle.Dim,
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(8, 16),
        });
    }

    private Control BuildCard(WGContractPickupEntry entry)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(8, 6),
        };

        var info = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            Margin = new Thickness(0, 0, 8, 0),
        };
        info.AddChild(WGContractStyle.Label(entry.Title, WGContractStyle.Bright));

        var meta = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        meta.AddChild(WGContractStyle.Label(entry.Contractor, entry.ContractorColor));
        meta.AddChild(WGContractStyle.Label("  ·  " + Loc.GetString("wg-contract-pickup-destination", ("destination", entry.Destination)), WGContractStyle.Dim));
        if (entry.Holder is { } holder)
            meta.AddChild(WGContractStyle.Label("  ·  " + Loc.GetString("wg-contract-row-holder", ("holder", holder)), WGContractStyle.Accent));
        info.AddChild(meta);

        var cargo = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(0, 2, 0, 0),
        };
        cargo.AddChild(WGContractStyle.Label(Loc.GetString("wg-contract-pickup-cargo", ("package", entry.PackageName), ("count", entry.Count)), WGContractStyle.Accent));
        var clock = WGContractStyle.Label(string.Empty, WGContractStyle.Warn);
        clock.Margin = new Thickness(12, 0, 0, 0);
        cargo.AddChild(clock);
        _clocks.Add((clock, entry.Deadline));
        info.AddChild(cargo);

        row.AddChild(info);

        var claim = new Button
        {
            Text = Loc.GetString("wg-contract-pickup-claim", ("count", entry.Count)),
            MinWidth = 140,
            MinHeight = 32,
            VerticalAlignment = VAlignment.Center,
        };
        var contractId = entry.Id;
        claim.OnPressed += _ => OnClaim?.Invoke(contractId);
        row.AddChild(claim);

        var card = WGContractStyle.Background(WGContractStyle.Card, row);
        card.Margin = new Thickness(0, 0, 0, 4);
        return card;
    }

    private void UpdateClocks()
    {
        foreach (var (label, deadline) in _clocks)
        {
            label.Text = Loc.GetString("wg-contract-time-left", ("time", WGContractStyle.Clock(deadline - _timing.CurTime)));
        }
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        if (_timing.RealTime < _nextTick)
            return;

        _nextTick = _timing.RealTime + TimeSpan.FromSeconds(1);
        UpdateClocks();
    }
}
