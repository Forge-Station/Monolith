using Content.Server._Forge.Genetics.Components;
using Content.Server.DeviceLinking.Systems;
using Content.Server.Power.EntitySystems;
using Content.Shared._Forge.Genetics;
using Content.Shared._Forge.Genetics.Components;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.IdentityManagement;
using Content.Shared.Power;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;

namespace Content.Server._Forge.Genetics;

public sealed partial class GeneticsConsoleSystem : EntitySystem
{
    [Dependency] private DeviceLinkSystem _deviceLink = default!;
    [Dependency] private DnaModifierScannerSystem _scanner = default!;
    [Dependency] private GeneticsSystem _genetics = default!;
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
        UpdateUserInterface(ent);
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
                    _genetics.TryDeactivateGene(occupant, args.GeneId, requireAssembled: true);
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
        };

        if (TryGetOccupant((uid, console), out var occupant))
        {
            state.OccupantPresent = true;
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

        state.Discoveries = _genetics.GetDiscoveryJournal(uid);

        _ui.SetUiState(uid, GeneticsConsoleUiKey.Key, state);
    }
}
