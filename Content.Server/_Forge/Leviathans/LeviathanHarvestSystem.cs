using Content.Shared._Forge.Leviathans;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.DoAfter;
using Content.Shared.Devour.Components;
using Content.Shared.Examine;
using Content.Server.Kitchen.Components;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Storage;
using Content.Shared.Verbs;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server._Forge.Leviathans;

/// <summary>
/// Industrial multi-stage flensing of forge leviathan carcasses. Requires <see cref="LeviathanHarvesterComponent"/>.
/// </summary>
public sealed class LeviathanHarvestSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly ISharedAdminLogManager _adminLog = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LeviathanHarvesterComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<LeviathanHarvesterComponent, LeviathanHarvestDoAfterEvent>(OnDoAfter);
        SubscribeLocalEvent<LeviathanCarcassComponent, InteractUsingEvent>(OnCarcassInteractUsing);
        SubscribeLocalEvent<LeviathanCarcassComponent, GetVerbsEvent<InteractionVerb>>(OnGetVerbs);
        SubscribeLocalEvent<LeviathanCarcassComponent, ExaminedEvent>(OnExamined);
    }

    private void OnAfterInteract(Entity<LeviathanHarvesterComponent> tool, ref AfterInteractEvent args)
    {
        if (args.Handled || args.Target is not { } target || !args.CanReach)
            return;

        if (TryStartHarvest(tool, target, args.User))
            args.Handled = true;
    }

    private void OnCarcassInteractUsing(Entity<LeviathanCarcassComponent> carcass, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (HasComp<LeviathanHarvesterComponent>(args.Used))
            return;

        // Soft reject kitchen knives so players learn the industrial requirement.
        if (!HasComp<SharpComponent>(args.Used))
            return;

        _popup.PopupEntity(Loc.GetString("forge-leviathan-harvest-need-tool"), carcass, args.User);
        args.Handled = true;
    }

    private void OnGetVerbs(Entity<LeviathanCarcassComponent> carcass, ref GetVerbsEvent<InteractionVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || args.Using is not { } usingUid)
            return;

        if (!TryComp<LeviathanHarvesterComponent>(usingUid, out var harvester))
            return;

        var disabled = false;
        string? message = null;
        if (!CanHarvest(carcass, args.User, out var reason))
        {
            disabled = true;
            message = reason;
        }

        var tool = usingUid;
        var user = args.User;
        args.Verbs.Add(new InteractionVerb
        {
            Act = () =>
            {
                if (!disabled)
                    TryStartHarvest((tool, harvester), carcass, user);
            },
            Disabled = disabled,
            Message = message,
            Text = Loc.GetString("forge-leviathan-harvest-verb"),
            Icon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/cutlery.svg.192dpi.png")),
        });
    }

    private void OnExamined(Entity<LeviathanCarcassComponent> carcass, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        if (carcass.Comp.StageIndex >= carcass.Comp.Stages.Count)
        {
            args.PushMarkup(Loc.GetString("forge-leviathan-harvest-examine-done"));
            return;
        }

        var stage = carcass.Comp.Stages[carcass.Comp.StageIndex];
        args.PushMarkup(Loc.GetString("forge-leviathan-harvest-examine",
            ("step", carcass.Comp.StageIndex + 1),
            ("total", carcass.Comp.Stages.Count),
            ("name", Loc.GetString(stage.Name))));
    }

    private bool TryStartHarvest(Entity<LeviathanHarvesterComponent> tool, EntityUid target, EntityUid user)
    {
        if (!TryComp<LeviathanCarcassComponent>(target, out var carcass))
            return false;

        return TryStartHarvest(tool, (target, carcass), user);
    }

    private bool TryStartHarvest(Entity<LeviathanHarvesterComponent> tool, Entity<LeviathanCarcassComponent> carcass, EntityUid user)
    {
        if (!CanHarvest(carcass, user, out var reason))
        {
            _popup.PopupEntity(reason, carcass, user);
            return false;
        }

        if (carcass.Comp.StageIndex >= carcass.Comp.Stages.Count)
            return false;

        var stage = carcass.Comp.Stages[carcass.Comp.StageIndex];
        var delay = TimeSpan.FromSeconds(Math.Max(1f, stage.Delay * Math.Max(0.25f, tool.Comp.SpeedModifier)));

        var args = new DoAfterArgs(EntityManager, user, delay, new LeviathanHarvestDoAfterEvent(), tool, target: carcass, used: tool)
        {
            BreakOnDamage = true,
            BreakOnMove = true,
            NeedHand = true,
            DuplicateCondition = DuplicateConditions.SameTool,
        };

        if (!_doAfter.TryStartDoAfter(args, out var id))
            return false;

        carcass.Comp.ActiveDoAfter = id;
        _popup.PopupEntity(
            Loc.GetString("forge-leviathan-harvest-start", ("name", Loc.GetString(stage.Name)), ("target", carcass.Owner)),
            carcass,
            user);
        return true;
    }

    private void OnDoAfter(Entity<LeviathanHarvesterComponent> tool, ref LeviathanHarvestDoAfterEvent args)
    {
        if (args.Args.Target is not { } target || !TryComp<LeviathanCarcassComponent>(target, out var carcass))
            return;

        carcass.ActiveDoAfter = null;

        if (args.Cancelled)
            return;

        if (carcass.StageIndex >= carcass.Stages.Count)
            return;

        if (TryComp<MobStateComponent>(target, out var mob) && !_mobState.IsDead(target, mob))
        {
            _popup.PopupEntity(Loc.GetString("forge-leviathan-harvest-not-dead"), target, args.Args.User);
            return;
        }

        var stage = carcass.Stages[carcass.StageIndex];
        var coords = _transform.GetMapCoordinates(target);
        EntityUid last = default;
        foreach (var proto in EntitySpawnCollection.GetSpawns(stage.Spawned, _random))
            last = Spawn(proto, coords.Offset(_random.NextVector2(0.6f)));

        if (carcass.SoundComplete != null)
            _audio.PlayPvs(carcass.SoundComplete, target);

        _popup.PopupEntity(
            Loc.GetString("forge-leviathan-harvest-stage-done", ("name", Loc.GetString(stage.Name)), ("target", target)),
            last == default ? target : last,
            args.Args.User,
            PopupType.Medium);

        _adminLog.Add(LogType.Gib,
            $"{ToPrettyString(args.Args.User):user} harvested stage {carcass.StageIndex} ({stage.Name}) of {ToPrettyString(target):target} with {ToPrettyString(tool.Owner):tool}");

        carcass.StageIndex++;
        Dirty(target, carcass);

        if (carcass.StageIndex < carcass.Stages.Count)
            return;

        _popup.PopupEntity(Loc.GetString("forge-leviathan-harvest-finished", ("target", target)), target, args.Args.User, PopupType.LargeCaution);

        // Devoured victims / items must not vanish together with the carcass.
        if (TryComp<DevourerComponent>(target, out var devourer) && devourer.Stomach != null)
            _container.EmptyContainer(devourer.Stomach, destination: Transform(target).Coordinates);

        QueueDel(target);
    }

    private bool CanHarvest(Entity<LeviathanCarcassComponent> carcass, EntityUid user, out string reason)
    {
        reason = string.Empty;

        if (carcass.Comp.Stages.Count == 0)
        {
            reason = Loc.GetString("forge-leviathan-harvest-empty");
            return false;
        }

        if (carcass.Comp.StageIndex >= carcass.Comp.Stages.Count)
        {
            reason = Loc.GetString("forge-leviathan-harvest-examine-done");
            return false;
        }

        if (carcass.Comp.ActiveDoAfter is { } active && _doAfter.IsRunning(active))
        {
            reason = Loc.GetString("forge-leviathan-harvest-busy");
            return false;
        }

        if (TryComp<MobStateComponent>(carcass, out var mob) && !_mobState.IsDead(carcass, mob))
        {
            reason = Loc.GetString("forge-leviathan-harvest-not-dead");
            return false;
        }

        return true;
    }
}
