using Content.Server._Forge.Genetics.Components;
using Content.Shared._Forge.Genetics.Components;
using Content.Shared.ActionBlocker;
using Content.Shared.Body.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Climbing.Systems;
using Content.Shared.Destructible;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.DragDrop;
using Content.Shared.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.MedicalScanner;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Events;
using Content.Shared.Movement.Pulling.Components;
using Content.Server.Power.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Power;
using Content.Shared.Standing;
using Content.Shared.Stunnable;
using Content.Shared.Verbs;
using Robust.Server.Containers;
using Robust.Shared.Containers;
using static Content.Shared.MedicalScanner.SharedMedicalScannerComponent;

namespace Content.Server._Forge.Genetics;

public sealed partial class DnaModifierScannerSystem : EntitySystem
{
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private ClimbSystem _climb = default!;
    [Dependency] private ContainerSystem _containers = default!;
    [Dependency] private DeviceLinkSystem _deviceLink = default!;
    [Dependency] private GeneticsConsoleSystem _console = default!;
    [Dependency] private GeneticsSystem _genetics = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedSolutionContainerSystem _solution = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private StandingStateSystem _standing = default!;

    private const float UpdateRate = 1f;
    private float _updateDif;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DnaModifierScannerComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<DnaModifierScannerComponent, ContainerRelayMovementEntityEvent>(OnRelayMovement);
        SubscribeLocalEvent<DnaModifierScannerComponent, GetVerbsEvent<InteractionVerb>>(OnInsertVerb);
        SubscribeLocalEvent<DnaModifierScannerComponent, GetVerbsEvent<AlternativeVerb>>(OnAltVerbs);
        SubscribeLocalEvent<DnaModifierScannerComponent, DestructionEventArgs>(OnDestroyed);
        // Insert must win over Climbable vaulting when dropping a body onto the scanner.
        SubscribeLocalEvent<DnaModifierScannerComponent, DragDropTargetEvent>(OnDragDrop, before: [typeof(ClimbSystem)]);
        SubscribeLocalEvent<DnaModifierScannerComponent, CanDropTargetEvent>(OnCanDrop, before: [typeof(ClimbSystem)]);
        SubscribeLocalEvent<DnaModifierScannerComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<DnaModifierScannerComponent, PortDisconnectedEvent>(OnPortDisconnected);
        SubscribeLocalEvent<DnaModifierScannerComponent, PowerChangedEvent>(OnPowerChanged);
        SubscribeLocalEvent<DnaModifierScannerComponent, SolutionTransferAttemptEvent>(OnTransferAttempt);
        SubscribeLocalEvent<DnaModifierScannerComponent, SolutionTransferredEvent>(OnTransferred);
        SubscribeLocalEvent<DnaModifierScannerComponent, SolutionChangedEvent>(OnSolutionChanged);
        SubscribeLocalEvent<DnaModifierScannerComponent, EntInsertedIntoContainerMessage>(OnEntInserted);
        SubscribeLocalEvent<DnaModifierScannerComponent, EntRemovedFromContainerMessage>(OnEntRemoved);
    }

    private void OnInit(Entity<DnaModifierScannerComponent> ent, ref ComponentInit args)
    {
        ent.Comp.BodyContainer = _containers.EnsureContainer<ContainerSlot>(ent, DnaModifierScannerComponent.ContainerId);
        _deviceLink.EnsureSinkPorts(ent, DnaModifierScannerComponent.ScannerPort);
    }

    private void OnCanDrop(Entity<DnaModifierScannerComponent> ent, ref CanDropTargetEvent args)
    {
        if (IsOccupied(ent.Comp) || !CanInsert(args.Dragged))
            return;

        args.CanDrop = true;
        args.Handled = true;
    }

    public bool CanInsert(EntityUid target)
    {
        return HasComp<BodyComponent>(target) && _genetics.CanMutate(target);
    }

    private void OnRelayMovement(Entity<DnaModifierScannerComponent> ent, ref ContainerRelayMovementEntityEvent args)
    {
        if (!_blocker.CanInteract(args.Entity, ent))
            return;

        EjectBody(ent);
    }

    private void OnInsertVerb(Entity<DnaModifierScannerComponent> ent, ref GetVerbsEvent<InteractionVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || IsOccupied(ent.Comp))
            return;

        EntityUid? toInsert = null;
        if (args.Using != null && CanInsert(args.Using.Value))
            toInsert = args.Using.Value;
        else if (TryComp<PullerComponent>(args.User, out var puller)
                 && puller.Pulling is { } pulled
                 && CanInsert(pulled))
            toInsert = pulled;

        if (toInsert == null)
            return;

        var insertUid = toInsert.Value;
        var name = MetaData(insertUid).EntityName;
        args.Verbs.Add(new InteractionVerb
        {
            Act = () => InsertBody(ent, insertUid),
            Category = VerbCategory.Insert,
            Text = name,
        });
    }

    private void OnAltVerbs(Entity<DnaModifierScannerComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        if (IsOccupied(ent.Comp))
        {
            args.Verbs.Add(new AlternativeVerb
            {
                Act = () => EjectBody(ent),
                Category = VerbCategory.Eject,
                Text = Loc.GetString("medical-scanner-verb-noun-occupant"),
                Priority = 1,
            });
        }

        if (!IsOccupied(ent.Comp) && CanInsert(args.User) && _blocker.CanMove(args.User))
        {
            var user = args.User;
            args.Verbs.Add(new AlternativeVerb
            {
                Act = () => InsertBody(ent, user),
                Text = Loc.GetString("medical-scanner-verb-enter"),
            });
        }
    }

    private void OnDestroyed(Entity<DnaModifierScannerComponent> ent, ref DestructionEventArgs args)
    {
        EjectBody(ent);
    }

    private void OnDragDrop(Entity<DnaModifierScannerComponent> ent, ref DragDropTargetEvent args)
    {
        if (args.Handled || IsOccupied(ent.Comp) || !CanInsert(args.Dragged))
            return;

        InsertBody(ent, args.Dragged);
        args.Handled = true;
    }

    private void OnInteractUsing(Entity<DnaModifierScannerComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || IsOccupied(ent.Comp) || !CanInsert(args.Used))
            return;

        InsertBody(ent, args.Used);
        args.Handled = true;
    }

    private void OnEntInserted(Entity<DnaModifierScannerComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID != DnaModifierScannerComponent.ContainerId)
            return;

        // The capsule holds the body upright behind the glass.
        EnsureComp<InsideDnaModifierComponent>(args.Entity);
        _standing.Stand(args.Entity, force: true);
        UpdateAppearance(ent);
        if (ent.Comp.ConnectedConsole != null)
            _console.UpdateUserInterface(ent.Comp.ConnectedConsole.Value);
    }

    private void OnEntRemoved(Entity<DnaModifierScannerComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID != DnaModifierScannerComponent.ContainerId)
            return;

        if (!TerminatingOrDeleted(args.Entity))
        {
            RemComp<InsideDnaModifierComponent>(args.Entity);
            if (HasComp<KnockedDownComponent>(args.Entity) || _mobState.IsIncapacitated(args.Entity))
                _standing.Down(args.Entity);
        }

        if (TerminatingOrDeleted(ent))
            return;

        UpdateAppearance(ent);
        if (ent.Comp.ConnectedConsole != null)
            _console.UpdateUserInterface(ent.Comp.ConnectedConsole.Value);
    }

    private void OnPortDisconnected(Entity<DnaModifierScannerComponent> ent, ref PortDisconnectedEvent args)
    {
        ent.Comp.ConnectedConsole = null;
    }

    private void OnPowerChanged(Entity<DnaModifierScannerComponent> ent, ref PowerChangedEvent args)
    {
        UpdateAppearance(ent);
    }

    private void OnTransferAttempt(Entity<DnaModifierScannerComponent> ent, ref SolutionTransferAttemptEvent args)
    {
        if (args.To != ent.Owner)
            return;

        if (!_solution.TryGetDrainableSolution(args.From, out _, out var source))
            return;

        if (source.GetTotalPrototypeQuantity(ent.Comp.MutagenReagent) <= FixedPoint2.Zero)
            args.Cancel(Loc.GetString("genetics-scanner-need-mutagen"));
    }

    private void OnTransferred(Entity<DnaModifierScannerComponent> ent, ref SolutionTransferredEvent args)
    {
        if (args.To != ent.Owner)
            return;

        if (!_solution.TryGetSolution(ent.Owner, DnaModifierScannerComponent.MutagenSolution, out var soln, out var solution))
            return;

        for (var i = solution.Contents.Count - 1; i >= 0; i--)
        {
            var reagent = solution.Contents[i];
            if (reagent.Reagent.Prototype == ent.Comp.MutagenReagent)
                continue;

            _solution.RemoveReagent(soln.Value, reagent.Reagent, reagent.Quantity);
        }
    }

    private void OnSolutionChanged(Entity<DnaModifierScannerComponent> ent, ref SolutionChangedEvent args)
    {
        if (args.Solution.Comp.Id != DnaModifierScannerComponent.MutagenSolution)
            return;

        if (ent.Comp.ConnectedConsole != null)
            _console.UpdateUserInterface(ent.Comp.ConnectedConsole.Value);
    }

    public bool TryGetMutagen(EntityUid uid, out FixedPoint2 quantity, out FixedPoint2 max, DnaModifierScannerComponent? scanner = null)
    {
        quantity = FixedPoint2.Zero;
        max = FixedPoint2.Zero;
        if (!Resolve(uid, ref scanner, false))
            return false;

        if (!_solution.TryGetSolution(uid, DnaModifierScannerComponent.MutagenSolution, out _, out var solution))
            return false;

        quantity = solution.GetTotalPrototypeQuantity(scanner.MutagenReagent);
        max = solution.MaxVolume;
        return true;
    }

    public bool TryConsumeMutagen(EntityUid uid, FixedPoint2 amount, DnaModifierScannerComponent? scanner = null)
    {
        if (!Resolve(uid, ref scanner, false))
            return false;

        if (amount <= FixedPoint2.Zero)
            return true;

        if (!_solution.TryGetSolution(uid, DnaModifierScannerComponent.MutagenSolution, out var soln, out var solution))
            return false;

        if (solution.GetTotalPrototypeQuantity(scanner.MutagenReagent) < amount)
            return false;

        return _solution.RemoveReagent(soln.Value, scanner.MutagenReagent.ToString(), amount) > FixedPoint2.Zero;
    }

    public static bool IsOccupied(DnaModifierScannerComponent scanner)
    {
        return scanner.BodyContainer.ContainedEntity != null;
    }

    public EntityUid? GetOccupant(DnaModifierScannerComponent scanner)
    {
        return scanner.BodyContainer.ContainedEntity;
    }

    public void InsertBody(EntityUid uid, EntityUid toInsert, DnaModifierScannerComponent? scanner = null)
    {
        if (!Resolve(uid, ref scanner))
            return;

        if (scanner.BodyContainer.ContainedEntity != null || !CanInsert(toInsert))
        {
            if (scanner.BodyContainer.ContainedEntity == null && _genetics.IsSteel(toInsert))
                _popup.PopupEntity(Loc.GetString("genetics-steel-no-mutate"), toInsert);
            return;
        }

        _containers.Insert(toInsert, scanner.BodyContainer);
        if (!HasComp<GenomeComponent>(toInsert))
            EnsureComp<GenomeComponent>(toInsert);
        UpdateAppearance((uid, scanner));
        if (scanner.ConnectedConsole != null)
            _console.UpdateUserInterface(scanner.ConnectedConsole.Value);
    }

    public void EjectBody(EntityUid uid, DnaModifierScannerComponent? scanner = null)
    {
        if (!Resolve(uid, ref scanner))
            return;

        if (scanner.BodyContainer.ContainedEntity is not { Valid: true } contained)
            return;

        _containers.Remove(contained, scanner.BodyContainer);
        _climb.ForciblySetClimbing(contained, uid);
        UpdateAppearance((uid, scanner));
        if (scanner.ConnectedConsole != null)
            _console.UpdateUserInterface(scanner.ConnectedConsole.Value);
    }

    private MedicalScannerStatus GetStatus(Entity<DnaModifierScannerComponent> ent)
    {
        if (!this.IsPowered(ent, EntityManager))
            return MedicalScannerStatus.Off;

        var body = ent.Comp.BodyContainer.ContainedEntity;
        if (body == null)
            return MedicalScannerStatus.Open;

        if (!TryComp<MobStateComponent>(body.Value, out var state))
            return MedicalScannerStatus.Yellow;

        if (_mobState.IsAlive(body.Value, state))
            return MedicalScannerStatus.Green;
        if (_mobState.IsCritical(body.Value, state))
            return MedicalScannerStatus.Red;
        if (_mobState.IsDead(body.Value, state))
            return MedicalScannerStatus.Death;

        return MedicalScannerStatus.Yellow;
    }

    private void UpdateAppearance(Entity<DnaModifierScannerComponent> ent)
    {
        _appearance.SetData(ent, MedicalScannerVisuals.Status, GetStatus(ent));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        _updateDif += frameTime;
        if (_updateDif < UpdateRate)
            return;

        _updateDif -= UpdateRate;
        var query = EntityQueryEnumerator<DnaModifierScannerComponent>();
        while (query.MoveNext(out var uid, out var scanner))
            UpdateAppearance((uid, scanner));
    }
}
