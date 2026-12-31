using Content.Shared._WF.RMCCore.Map;
using Content.Shared.Atmos;
using Content.Shared.CCVar;
using Content.Shared.DoAfter;
using Content.Shared.Interaction;
using Content.Shared.Jittering;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Events;
using Content.Shared.Movement.Systems;
using Content.Shared.Tools.Components;
using Robust.Shared.Configuration;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Timing;
using System.Diagnostics.CodeAnalysis;
using Robust.Shared.Audio.Systems;
using Content.Shared.Eye;
using Content.Shared.Destructible;
using Content.Shared.Popups;
using Content.Shared.Coordinates;
using Content.Shared.Actions.Events;
using Content.Shared.Actions;
using Content.Shared.Examine;
using Content.Shared.Hands;
using Content.Shared.Item;
using Content.Shared.Interaction.Events;
using Content.Shared.Mobs.Systems;

namespace Content.Shared._WF.RMCCore.Vents;
public abstract partial class SharedVentCrawlingSystem : EntitySystem
{
    [Dependency] private SharedDoAfterSystem _doafter = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private RMCMapSystem _rmcmap = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedJitteringSystem _jitter = default!;
    [Dependency] private SharedMoverController _mover = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedEyeSystem _eye = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private MobStateSystem _mob = default!;

    private bool _relativeMovement;
    public override void Initialize()
    {
        SubscribeLocalEvent<VentEntranceComponent, ExaminedEvent>(OnVentEntranceExamine);
        SubscribeLocalEvent<VentEntranceComponent, ActivateInWorldEvent>(OnVentEntranceInteract);
        SubscribeLocalEvent<VentEntranceComponent, VentEnterDoafterEvent>(OnVentEnterDoafter);

        SubscribeLocalEvent<VentExitComponent, VentExitDoafterEvent>(OnVentExitDoafter);

        SubscribeLocalEvent<VentCrawlableComponent, MapInitEvent>(OnVentDuctInit);
        SubscribeLocalEvent<VentCrawlableComponent, MoveEvent>(OnVentDuctMove);
        SubscribeLocalEvent<VentCrawlableComponent, AnchorStateChangedEvent>(OnVentAnchorChanged);
        // WOLFGATE: RMC empties destroyed containers through RMCStorageSystem, which isn't ported; destruction empties the vent instead
        SubscribeLocalEvent<VentCrawlableComponent, DestructionEventArgs>(OnVentDestroyed);

        SubscribeLocalEvent<VentCrawlingComponent, MoveInputEvent>(OnVentCrawlingInput);
        SubscribeLocalEvent<VentCrawlingComponent, ComponentInit>(OnVentCrawlingStart);
        SubscribeLocalEvent<VentCrawlingComponent, ComponentRemove>(OnVentCrawlingEnd);
        SubscribeLocalEvent<VentCrawlingComponent, DropAttemptEvent>(OnVentCrawlingCancel);
        SubscribeLocalEvent<VentCrawlingComponent, PickupAttemptEvent>(OnVentCrawlingCancel);
        SubscribeLocalEvent<VentCrawlingComponent, UseAttemptEvent>(OnVentCrawlingCancel);

        SubscribeLocalEvent<RMCTrayCrawlerComponent, GetVisMaskEvent>(OnTrayGetVis);

        Subs.CVar(_config, CCVars.RelativeMovement, v => _relativeMovement = v, true);
    }

    private void OnVentEntranceExamine(Entity<VentEntranceComponent> vent, ref ExaminedEvent args)
    {
        if (!TryComp<VentCrawlerComponent>(args.Examiner, out var crawler))
            return;

        if (TryComp<WeldableComponent>(vent, out var weld) && weld.IsWelded)
            return;

        args.PushMarkup(Loc.GetString(crawler.VentCrawlExamine));
    }

    private void OnTrayGetVis(Entity<RMCTrayCrawlerComponent> ent, ref GetVisMaskEvent args)
    {
        if(ent.Comp.Enabled)
            args.VisibilityMask |= (int)VisibilityFlags.Subfloor;
    }

    private void OnVentDuctInit(Entity<VentCrawlableComponent> vent, ref MapInitEvent args)
    {
        if (_net.IsClient)
            return;

        vent.Comp.OriginalTravelDirection = vent.Comp.TravelDirection;
        if (vent.Comp.TravelDirection == PipeDirection.Fourway)
            return;

        vent.Comp.TravelDirection = vent.Comp.TravelDirection.RotatePipeDirection(Transform(vent).LocalRotation);
        Dirty(vent);
    }

    /// <summary>
    /// A grid split moved the vent to a new grid: turn its travel direction with the new grid's rotation.
    /// RT 298 removed ReAnchorEvent; this runs from the anchor event with <c>Reanchoring</c> set.
    /// </summary>
    private void OnVentReanchor(Entity<VentCrawlableComponent> vent)
    {
        if (_net.IsClient)
            return;

        if (vent.Comp.TravelDirection == PipeDirection.Fourway)
            return;

        vent.Comp.TravelDirection = vent.Comp.OriginalTravelDirection.RotatePipeDirection(Transform(vent).LocalRotation);
        Dirty(vent);
    }

    private void OnVentDuctMove(Entity<VentCrawlableComponent> vent, ref MoveEvent args)
    {
        if (vent.Comp.TravelDirection == PipeDirection.Fourway)
            return;

        vent.Comp.TravelDirection = vent.Comp.TravelDirection.RotatePipeDirection(args.NewRotation);
        Dirty(vent);
    }

    private void OnVentAnchorChanged(Entity<VentCrawlableComponent> vent, ref AnchorStateChangedEvent args)
    {
        // A reanchor (grid split) keeps the vent in place: crawlers stay inside, only the direction turns.
        if (args.Reanchoring)
        {
            if (args.Anchored)
                OnVentReanchor(vent);

            return;
        }

        EmptyVent(vent);
    }

    private void OnVentDestroyed(EntityUid vent, VentCrawlableComponent comp, DestructionEventArgs args)
    {
        EmptyVent(vent);
    }

    private void EmptyVent(EntityUid vent)
    {
        if (!TryComp<VentCrawlableComponent>(vent, out var ventComp))
            return;

        var container = _container.EnsureContainer<Container>(vent, ventComp.ContainerId);

        var ents = _container.EmptyContainer(container, true);
        foreach (var en in ents)
        {
            RemoveVentCrawling(en);
        }
    }

    private bool TryGetVent(EntityUid vent, [NotNullWhen(true)] out VentCrawlableComponent? ventComp, [NotNullWhen(true)] out Container? container)
    {
        ventComp = null;
        container = null;

        if (!TryComp(vent, out ventComp) || !Transform(vent).Anchored)
            return false;

        //TODO fix multiple ents not fitting into the same pipe
        container = _container.EnsureContainer<Container>(vent, ventComp.ContainerId);

        return true;
    }

    private void OnVentEntranceInteract(Entity<VentEntranceComponent> vent, ref ActivateInWorldEvent args)
    {
        if (args.Handled)
            return;

        if (TryComp<WeldableComponent>(vent, out var weld) && weld.IsWelded)
        {
            _popup.PopupPredicted(Loc.GetString("rmc-vent-crawling-welded"), args.User, args.User, PopupType.SmallCaution);
            return;
        }

        if (!TryComp<VentCrawlerComponent>(args.User, out var crawl) || !TryGetVent(vent, out var comp, out var container))
            return;

        if ((comp.MaxEntities != null && container.ContainedEntities.Count > comp.MaxEntities))
        {
            _popup.PopupPredicted(Loc.GetString("rmc-vent-crawling-full"), args.User, args.User, PopupType.SmallCaution);
            return;
        }

        if (_container.IsEntityInContainer(args.User))
            return;

        var evn = new VentEnterAttemptEvent();

        RaiseLocalEvent(args.User, evn);

        if (evn.Cancelled)
            return;

        args.Handled = true;

        var ev = new VentEnterDoafterEvent();

        var doafter = new DoAfterArgs(EntityManager, args.User, crawl.VentEnterDelay, ev, vent, vent)
        {
            BreakOnMove = true,
            DuplicateCondition = DuplicateConditions.SameEvent,
        };

        _doafter.TryStartDoAfter(doafter);
        _jitter.AddJitter(vent, 5, 8);
    }

    private void OnVentEnterDoafter(Entity<VentEntranceComponent> vent, ref VentEnterDoafterEvent args)
    {
        RemCompDeferred<JitteringComponent>(vent);
        if (args.Handled || args.Cancelled)
            return;

        if (TryComp<WeldableComponent>(vent, out var weld) && weld.IsWelded)
        {
            _popup.PopupPredicted(Loc.GetString("rmc-vent-crawling-welded"), args.User, args.User, PopupType.SmallCaution);
            return;
        }

        if (!TryGetVent(vent, out var comp, out var container))
            return;

        if (comp.MaxEntities != null && container.ContainedEntities.Count > comp.MaxEntities)
        {
            _popup.PopupPredicted(Loc.GetString("rmc-vent-crawling-full"), args.User, args.User, PopupType.SmallCaution);
            return;
        }

        var evn = new VentEnterAttemptEvent();

        RaiseLocalEvent(args.User, evn);

        if (evn.Cancelled)
            return;

        args.Handled = true;

        _audio.PlayPredicted(vent.Comp.EnterSound, vent, args.User);

        _container.Insert(args.User, container);
        EnsureComp<VentCrawlingComponent>(args.User);

        if (TryComp<RMCTrayCrawlerComponent>(args.User, out var scanner))
        {
            scanner.Enabled = true;
            Dirty(args.User, scanner);
            _eye.RefreshVisibilityMask(args.User);
            EnsureComp<VentSightComponent>(args.User);
        }

    }

    private void OnVentExitDoafter(Entity<VentExitComponent> vent, ref VentExitDoafterEvent args)
    {
        RemCompDeferred<JitteringComponent>(vent);
        if (args.Handled || args.Cancelled)
            return;

        if (!TryGetVent(vent, out var comp, out var container))
            return;

        if (_rmcmap.IsTileBlocked(vent.Owner.ToCoordinates()))
            return;

        args.Handled = true;

        _container.Remove(args.User, container);
        _audio.PlayPredicted(vent.Comp.ExitSound, vent, args.User);

        RemoveVentCrawling(args.User);

        _transform.AttachToGridOrMap(args.User);
    }

    private void RemoveVentCrawling(EntityUid ent)
    {
        RemCompDeferred<VentCrawlingComponent>(ent);
        if (TryComp<RMCTrayCrawlerComponent>(ent, out var scanner))
        {
            scanner.Enabled = false;
            Dirty(ent, scanner);
            _eye.RefreshVisibilityMask(ent);
            RemComp<VentSightComponent>(ent);
        }
    }

    // WOLFGATE: SharedMoverController.DirVecForButtons is protected here; same mapping, diagonals always allowed.
    private static System.Numerics.Vector2 DirVecForButtons(MoveButtons buttons)
    {
        var x = 0;
        x -= (buttons & MoveButtons.Left) != 0 ? 1 : 0;
        x += (buttons & MoveButtons.Right) != 0 ? 1 : 0;

        var y = 0;
        y -= (buttons & MoveButtons.Down) != 0 ? 1 : 0;
        y += (buttons & MoveButtons.Up) != 0 ? 1 : 0;

        var vec = new System.Numerics.Vector2(x, y);
        return vec.LengthSquared() > 1.0e-6 ? System.Numerics.Vector2.Normalize(vec) : vec;
    }

    private void OnVentCrawlingInput(Entity<VentCrawlingComponent> ent, ref MoveInputEvent args)
    {
        if (!TryComp<InputMoverComponent>(ent, out var input))
            return;

        var buttons = SharedMoverController.GetNormalizedMovement(input.HeldMoveButtons);

        var vectors = DirVecForButtons(buttons);

        if (vectors == System.Numerics.Vector2.Zero)
        {
            ent.Comp.TravelDirection = null;
            return;
        }

        var rotation = _mover.GetParentGridAngle(input);
        var wishDir = _relativeMovement ? rotation.RotateVec(vectors) : vectors;

        ent.Comp.TravelDirection = wishDir.GetDir().IsCardinal() ? wishDir.GetDir() : null;

        Dirty(ent);
    }

    public bool AreVentsConnectedInDirection(Entity<VentCrawlableComponent> sourceVent, Entity<VentCrawlableComponent> destinationVent, PipeDirection direction)
    {
        //Share the same layer Id, just in case someone wants to make stacked vents
        if (sourceVent.Comp.LayerId != destinationVent.Comp.LayerId)
            return false;

        //First vent doesn't contain direction at all
        if (!sourceVent.Comp.TravelDirection.HasDirection(direction))
            return false;

        //Second vent doesn't connect from this side
        if (!destinationVent.Comp.TravelDirection.HasDirection(direction.GetOpposite()))
            return false;

        //They connect from this direction
        return true;
    }

    private void OnVentCrawlingStart(Entity<VentCrawlingComponent> ent, ref ComponentInit args)
    {
        var actions = _actions.GetActions(ent);
        foreach (var action in actions)
        {
            _actions.SetEnabled(action.Id, false);
        }
    }

    private void OnVentCrawlingEnd(Entity<VentCrawlingComponent> ent, ref ComponentRemove args)
    {
        var actions = _actions.GetActions(ent);
        foreach (var action in actions)
        {
            _actions.SetEnabled(action.Id, true);
        }
    }

    private void OnVentCrawlingCancel<T>(Entity<VentCrawlingComponent> ent, ref T args) where T : CancellableEntityEventArgs
    {
        args.Cancel();
    }

    public override void Update(float frameTime)
    {
        var time = _timing.CurTime;

        var query = EntityQueryEnumerator<VentCrawlingComponent, VentCrawlerComponent>();

        while (query.MoveNext(out var uid, out var crawling, out var crawler))
        {
            if (time < crawling.NextVentMoveTime)
                continue;

            if (crawling.TravelDirection == null)
                continue;

            if (!_mob.IsAlive(uid))
                continue;

            if (!_container.TryGetContainingContainer(uid, out var container) || !TryComp<VentCrawlableComponent>(container.Owner, out var vent))
                continue;

            var queryAnchor = _rmcmap.GetAnchoredEntitiesEnumerator(container.Owner, crawling.TravelDirection.Value);
            var travelled = false;

            while (queryAnchor.MoveNext(out var uidDes))
            {
                if (!TryGetVent(uidDes, out var ventDes, out var containerDes))
                    continue;

                if (!AreVentsConnectedInDirection((container.Owner, vent), (uidDes, ventDes),
                    PipeDirectionHelpers.ToPipeDirection(crawling.TravelDirection.Value)))
                    continue;

                if ((ventDes.MaxEntities != null && containerDes.ContainedEntities.Count > ventDes.MaxEntities))
                {
                    _popup.PopupPredicted(Loc.GetString("rmc-vent-crawling-full"), uid, uid, PopupType.SmallCaution);
                    continue;
                }

                _container.Insert(uid, containerDes);
                crawling.NextVentMoveTime = time + crawler.VentCrawlDelay;
                travelled = true;

                if (time >= crawling.NextVentCrawlSound)
                {
                    _audio.PlayPredicted(ventDes.TravelSound, uidDes, uid);
                    crawling.NextVentCrawlSound = time + crawler.VentCrawlSoundDelay;
                    _popup.PopupPredictedCoordinates(Loc.GetString("rmc-vent-crawling-moving"), _transform.GetMoverCoordinates(uid), uid, PopupType.SmallCaution);
                }

                Dirty(uid, crawling);
                break;
            }

            if (travelled)
                continue;

            if (HasComp<VentExitComponent>(container.Owner) &&
                vent.TravelDirection.HasDirection(PipeDirectionHelpers.ToPipeDirection(crawling.TravelDirection.Value)))
            {
                if (TryComp<WeldableComponent>(container.Owner, out var weld) && weld.IsWelded)
                {
                    _popup.PopupPredicted(Loc.GetString("rmc-vent-crawling-welded"), uid, uid, PopupType.SmallCaution);
                    continue;
                }

                if (_rmcmap.IsTileBlocked(container.Owner.ToCoordinates()))
                    continue;

                var ev = new VentExitDoafterEvent();

                var doafter = new DoAfterArgs(EntityManager, uid, crawler.VentExitDelay, ev, container.Owner, container.Owner)
                {
                    BreakOnMove = true,
                    DuplicateCondition = DuplicateConditions.SameEvent,
                    CancelDuplicate = false,
                    BlockDuplicate = true,
                    RequireCanInteract = false
                };

                _doafter.TryStartDoAfter(doafter);
                _jitter.AddJitter(container.Owner, 5, 8);
            }
        }
    }
}
