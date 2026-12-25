using System.Diagnostics.CodeAnalysis;
using Content.Server._Forge.Genetics.Components;
using Content.Server.DeviceLinking.Systems;
using Content.Server.Power.EntitySystems;
using Content.Shared._Forge.Genetics;
using Content.Shared._Forge.Genetics.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Power;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;

namespace Content.Server._Forge.Genetics;

public sealed partial class GeneticsConsoleSystem : EntitySystem
{
    [Dependency] private DeviceLinkSystem _deviceLink = default!;
    [Dependency] private DnaModifierScannerSystem _scanner = default!;
    [Dependency] private GeneFoundrySystem _foundry = default!;
    [Dependency] private GeneOrderSystem _orders = default!;
    [Dependency] private GeneticsSystem _genetics = default!;
    [Dependency] private ItemSlotsSystem _itemSlots = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private PowerReceiverSystem _power = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GeneticsConsoleComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<GeneticsConsoleComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<GeneticsConsoleComponent, NewLinkEvent>(OnNewLink);
        SubscribeLocalEvent<GeneticsConsoleComponent, PortDisconnectedEvent>(OnPortDisconnected);
        SubscribeLocalEvent<GeneticsConsoleComponent, AnchorStateChangedEvent>(OnAnchor);
        SubscribeLocalEvent<GeneticsConsoleComponent, AfterActivatableUIOpenEvent>(OnUiOpen);
        SubscribeLocalEvent<GeneticsConsoleComponent, GeneticsConsoleActionMessage>(OnAction);
        SubscribeLocalEvent<GeneticsConsoleComponent, PowerChangedEvent>(OnPowerChanged);
        SubscribeLocalEvent<GeneticsConsoleComponent, EntInsertedIntoContainerMessage>(OnTubeInserted);
        SubscribeLocalEvent<GeneticsConsoleComponent, EntRemovedFromContainerMessage>(OnTubeRemoved);
        SubscribeLocalEvent<GeneticsConsoleComponent, InteractUsingEvent>(OnInteractUsing);
    }

    private void OnInteractUsing(Entity<GeneticsConsoleComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !TryComp<GeneCassetteComponent>(args.Used, out var cassette))
            return;

        args.Handled = true;
        if (!_power.IsPowered(ent))
        {
            _popup.PopupEntity(Loc.GetString("genetics-sequence-power"), ent, args.User);
            return;
        }

        _orders.TrySell(ent, (args.Used, cassette), out var message);
        _popup.PopupEntity(message, ent, args.User);
        UpdateUserInterface(ent);
    }

    private void OnInit(Entity<GeneticsConsoleComponent> ent, ref ComponentInit args)
    {
        _deviceLink.EnsureSourcePorts(ent, GeneticsConsoleComponent.ScannerPort, GeneticsConsoleComponent.ServerPort);
    }

    private void OnMapInit(Entity<GeneticsConsoleComponent> ent, ref MapInitEvent args)
    {
        RefreshLinks(ent);
        RecheckRange(ent);
        UpdateUserInterface(ent);
    }

    private void OnNewLink(Entity<GeneticsConsoleComponent> ent, ref NewLinkEvent args)
    {
        if (args.SourcePort != GeneticsConsoleComponent.ScannerPort &&
            args.SourcePort != GeneticsConsoleComponent.ServerPort)
            return;

        RefreshLinks(ent);
        RecheckRange(ent);
        UpdateUserInterface(ent);
    }

    private void OnPortDisconnected(Entity<GeneticsConsoleComponent> ent, ref PortDisconnectedEvent args)
    {
        if (args.Port != GeneticsConsoleComponent.ScannerPort &&
            args.Port != GeneticsConsoleComponent.ServerPort)
            return;

        RefreshLinks(ent);
        RecheckRange(ent);
        UpdateUserInterface(ent);
    }

    private void RefreshLinks(Entity<GeneticsConsoleComponent> ent)
    {
        if (ent.Comp.Scanner is { } previous
            && TryComp<DnaModifierScannerComponent>(previous, out var previousScanner)
            && previousScanner.ConnectedConsole == ent.Owner)
            previousScanner.ConnectedConsole = null;

        ent.Comp.Scanner = null;
        ent.Comp.Servers.Clear();

        if (!TryComp<DeviceLinkSourceComponent>(ent, out var source))
            return;

        foreach (var (sink, links) in source.LinkedPorts)
        {
            foreach (var (sourcePort, _) in links)
            {
                if (sourcePort == GeneticsConsoleComponent.ScannerPort
                    && TryComp<DnaModifierScannerComponent>(sink, out var scanner))
                {
                    ent.Comp.Scanner = sink;
                    scanner.ConnectedConsole = ent;
                }

                if (sourcePort == GeneticsConsoleComponent.ServerPort
                    && HasComp<GeneticsServerComponent>(sink))
                    ent.Comp.Servers.Add(sink);
            }
        }
    }

    private void OnAnchor(Entity<GeneticsConsoleComponent> ent, ref AnchorStateChangedEvent args)
    {
        RecheckRange(ent);
        UpdateUserInterface(ent);
    }

    private void OnUiOpen(Entity<GeneticsConsoleComponent> ent, ref AfterActivatableUIOpenEvent args)
    {
        UpdateUserInterface(ent);
    }

    private void OnPowerChanged(Entity<GeneticsConsoleComponent> ent, ref PowerChangedEvent args)
    {
        ReadTube(ent);
        UpdateUserInterface(ent);
    }

    private void OnTubeInserted(Entity<GeneticsConsoleComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID != GeneticsConsoleComponent.TubeSlot)
            return;

        ReadTube(ent);
        _popup.PopupEntity(ent.Comp.TubeVerdict, ent);
        UpdateUserInterface(ent);
    }

    private void OnTubeRemoved(Entity<GeneticsConsoleComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID != GeneticsConsoleComponent.TubeSlot || TerminatingOrDeleted(ent))
            return;

        ent.Comp.TubeVerdict = string.Empty;
        UpdateUserInterface(ent);
    }

    private bool TryGetTube(EntityUid uid, [NotNullWhen(true)] out GeneSampleComponent? sample)
    {
        sample = null;
        return _itemSlots.GetItemOrNull(uid, GeneticsConsoleComponent.TubeSlot) is { } tube
               && TryComp(tube, out sample);
    }

    private void ReadTube(Entity<GeneticsConsoleComponent> ent)
    {
        if (!TryGetTube(ent, out var sample))
        {
            ent.Comp.TubeVerdict = _itemSlots.GetItemOrNull(ent, GeneticsConsoleComponent.TubeSlot) == null
                ? string.Empty
                : Loc.GetString("genetics-sequence-empty");
            return;
        }

        ent.Comp.TubeVerdict = _power.IsPowered(ent)
            ? _foundry.ReadSample(ent, sample)
            : Loc.GetString("genetics-sequence-power");
    }

    private void PrintFragment(Entity<GeneticsConsoleComponent> ent, string geneId, EntityUid user)
    {
        if (!_genetics.IsGeneInRound(geneId) || !_genetics.IsDiscovered(ent, geneId))
            return;

        RecheckRange(ent);
        if (ent.Comp.Scanner is not { } scanner || !ent.Comp.ScannerInRange)
        {
            _popup.PopupEntity(Loc.GetString("genetics-console-print-no-scanner"), ent, user);
            return;
        }

        if (!_scanner.TryConsumeMutagen(scanner, ent.Comp.PrintCost))
        {
            _popup.PopupEntity(Loc.GetString("genetics-console-print-no-mutagen", ("cost", ent.Comp.PrintCost)), ent, user);
            return;
        }

        _hands.TryPickupAnyHand(user, _foundry.SpawnFragment(ent, geneId));
        _popup.PopupEntity(Loc.GetString("genetics-console-print-done"), ent, user);
    }

    private void OnAction(Entity<GeneticsConsoleComponent> ent, ref GeneticsConsoleActionMessage args)
    {
        if (!_power.IsPowered(ent))
            return;

        switch (args.Action)
        {
            case GeneticsConsoleAction.Eject:
                if (ent.Comp.Scanner is { } scanner)
                    _scanner.EjectBody(scanner);
                break;
            case GeneticsConsoleAction.Deactivate:
                if (!TryGetOccupant(ent, out var occupant) || !_genetics.TryEnsureCanModifyGenes(occupant))
                    break;
                if (args.GeneId != null)
                    _genetics.TryDeactivateGene(occupant, args.GeneId);
                break;
            case GeneticsConsoleAction.Print:
                if (args.GeneId != null)
                    PrintFragment(ent, args.GeneId, args.Actor);
                break;
        }

        UpdateUserInterface(ent);
    }

    private bool TryGetOccupant(Entity<GeneticsConsoleComponent> ent, out EntityUid occupant)
    {
        occupant = default;
        RecheckRange(ent);
        if (ent.Comp.Scanner is not { } scannerUid || !ent.Comp.ScannerInRange)
            return false;

        if (!TryComp<DnaModifierScannerComponent>(scannerUid, out var scanner))
            return false;

        var contained = _scanner.GetOccupant(scanner);
        if (contained == null)
            return false;

        occupant = contained.Value;
        return true;
    }

    public void RecheckRange(EntityUid uid, GeneticsConsoleComponent? console = null)
    {
        if (!Resolve(uid, ref console, false))
            return;

        RecheckRange((uid, console));
    }

    private void RecheckRange(Entity<GeneticsConsoleComponent> ent)
    {
        if (ent.Comp.Scanner is not { } scanner)
        {
            ent.Comp.ScannerInRange = false;
            return;
        }

        var consoleXform = Transform(ent);
        var scannerXform = Transform(scanner);
        ent.Comp.ScannerInRange = consoleXform.Coordinates.TryDistance(EntityManager, scannerXform.Coordinates, out var dist)
                                  && dist <= ent.Comp.MaxDistance;
    }

    public void UpdateUserInterface(EntityUid uid, GeneticsConsoleComponent? console = null)
    {
        if (!Resolve(uid, ref console, false))
            return;

        RecheckRange((uid, console));

        var state = new GeneticsConsoleBoundUserInterfaceState
        {
            Powered = _power.IsPowered(uid),
            ScannerConnected = console.Scanner != null,
            ScannerInRange = console.ScannerInRange,
            ServerConnected = console.Servers.Count > 0,
        };

        if (TryGetOccupant((uid, console), out var occupant))
        {
            state.OccupantPresent = true;
            state.Occupant = GetNetEntity(occupant);
            state.OccupantCritical = !_genetics.CanModifyGenes(occupant);
            state.OccupantName = Identity.Name(occupant, EntityManager);
            state.UniqueDna = _genetics.GetUniqueDna(occupant);

            if (TryComp<GenomeComponent>(occupant, out var genome))
            {
                _genetics.RecalculateInstability(genome);
                state.Instability = genome.Instability;
                state.InstabilityThreshold = genome.InstabilityThreshold;
            }
        }

        if (console.Scanner is { } scanner && _scanner.TryGetMutagen(scanner, out var mutagen, out var mutagenMax))
        {
            state.Mutagen = mutagen.Float();
            state.MutagenMax = mutagenMax.Float();
        }

        state.PrintCost = console.PrintCost.Float();
        state.TubeVerdict = console.TubeVerdict;
        if (TryGetTube(uid, out var sample))
            state.Sample = _foundry.DescribeSample(uid, sample);

        state.Progress = _genetics.GetBranchProgress(uid);
        state.HybridHints = _genetics.GetHybridHints(uid);
        state.Discoveries = _genetics.GetDiscoveryJournal(uid);
        state.Orders = _orders.DescribeOrders();

        _ui.SetUiState(uid, GeneticsConsoleUiKey.Key, state);
    }
}
