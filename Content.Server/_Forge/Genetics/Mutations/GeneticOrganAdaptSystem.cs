using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._Forge.Genetics.Mutations;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Atmos.EntitySystems;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.FixedPoint;
using Content.Shared.Popups;
using Robust.Shared.Containers;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Genetics.Mutations;

public sealed partial class GeneticOrganAdaptSystem : EntitySystem
{
    public const string AirSacContainerId = "genetic-air-sac";

    [Dependency] private AtmosphereSystem _atmosphere = default!;
    [Dependency] private BloodstreamSystem _bloodstream = default!;
    [Dependency] private SharedGasTankSystem _gasTank = default!;
    [Dependency] private SharedInternalsSystem _internals = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;
    [Dependency] private SharedContainerSystem _containers = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GeneticOrganAdaptComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<GeneticOrganAdaptComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnStartup(Entity<GeneticOrganAdaptComponent> ent, ref ComponentStartup args)
    {
        if (!HasComp<PressureImmunityComponent>(ent.Owner))
        {
            EnsureComp<PressureImmunityComponent>(ent.Owner);
            ent.Comp.AddedPressureImmunity = true;
        }

        if (TryComp<BloodstreamComponent>(ent.Owner, out var blood))
        {
            ent.Comp.OriginalBloodMaxVolume = blood.BloodMaxVolume;
            ScaleBlood((ent.Owner, blood), FixedPoint2.New(blood.BloodMaxVolume.Float() * ent.Comp.BloodVolumeFactor));
        }

        // The internals only see a tank held directly by the body, so the sac never goes into a bag.
        var sac = Spawn(ent.Comp.AirSacPrototype, Transform(ent.Owner).Coordinates);
        var container = _containers.EnsureContainer<ContainerSlot>(ent.Owner, AirSacContainerId);
        if (!_containers.Insert(sac, container))
        {
            QueueDel(sac);
            _popup.PopupEntity(Loc.GetString("gene-organ-adapt-sac-fail"), ent.Owner, ent.Owner, PopupType.SmallCaution);
            return;
        }

        ent.Comp.AirSacEntity = sac;
        ent.Comp.FullMoles = CompOrNull<GasTankComponent>(sac)?.Air.GetMoles(Gas.Oxygen) ?? 0f;
        _popup.PopupEntity(Loc.GetString("gene-organ-adapt-activate"), ent.Owner, ent.Owner);
    }

    /// <summary>
    /// Changes how much blood the body holds and keeps how full it is.
    /// </summary>
    private void ScaleBlood(Entity<BloodstreamComponent> ent, FixedPoint2 volume)
    {
        if (!_solutions.ResolveSolution(ent.Owner, ent.Comp.BloodSolutionName, ref ent.Comp.BloodSolution, out var solution))
        {
            ent.Comp.BloodMaxVolume = volume;
            return;
        }

        var old = ent.Comp.BloodMaxVolume.Float();
        var target = old <= 0f ? solution.Volume : FixedPoint2.New(solution.Volume.Float() / old * volume.Float());
        ent.Comp.BloodMaxVolume = volume;

        if (target < solution.Volume)
            _solutions.SplitSolution(ent.Comp.BloodSolution.Value, solution.Volume - target);

        _solutions.SetCapacity(ent.Comp.BloodSolution.Value, volume);

        if (target > solution.Volume)
            _bloodstream.TryModifyBloodLevel(ent.Owner, target - solution.Volume, ent.Comp);
    }

    private void OnShutdown(Entity<GeneticOrganAdaptComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        if (ent.Comp.AddedPressureImmunity)
            RemComp<PressureImmunityComponent>(ent.Owner);

        if (ent.Comp.OriginalBloodMaxVolume is { } original &&
            TryComp<BloodstreamComponent>(ent.Owner, out var blood))
            ScaleBlood((ent.Owner, blood), original);

        if (ent.Comp.AirSacEntity is { } sac && Exists(sac))
        {
            if (TryComp<InternalsComponent>(ent.Owner, out var internals))
                _internals.DisconnectBreathTool((ent.Owner, internals), sac, forced: true);

            _containers.TryRemoveFromContainer(sac, force: true);
            QueueDel(sac);
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<GeneticOrganAdaptComponent>();
        while (query.MoveNext(out var uid, out var adapt))
        {
            if (adapt.NextCheck > _timing.CurTime)
                continue;

            adapt.NextCheck = _timing.CurTime + adapt.CheckInterval;
            if (adapt.AirSacEntity is { } sac
                && TryComp<InternalsComponent>(uid, out var internals)
                && TryComp<GasTankComponent>(sac, out var tank))
                UpdateSac((uid, adapt), (sac, tank), internals);
        }
    }

    /// <summary>
    /// Opens the sac where there is nothing to breathe, unless the owner already breathes from a tank of their own.
    /// </summary>
    private void UpdateSac(Entity<GeneticOrganAdaptComponent> ent, Entity<GasTankComponent> sac, InternalsComponent internals)
    {
        var pressure = _atmosphere.GetContainingMixture(ent.Owner)?.Pressure ?? 0f;
        if (pressure < ent.Comp.OpenPressure)
        {
            if (sac.Comp.IsConnected || internals.GasTankEntity != null)
                return;

            _internals.ConnectBreathTool((ent.Owner, internals), sac);
            _gasTank.ConnectToInternals(sac, ent.Owner);
            return;
        }

        if (sac.Comp.IsConnected)
            _gasTank.DisconnectFromInternals(sac, ent.Owner, forced: true);

        // Out of the way of a real mask while there is air around.
        _internals.DisconnectBreathTool((ent.Owner, internals), sac, forced: true);

        var missing = ent.Comp.FullMoles - sac.Comp.Air.GetMoles(Gas.Oxygen);
        if (missing <= 0f)
            return;

        var portion = ent.Comp.FullMoles * (float) (ent.Comp.CheckInterval.TotalSeconds / ent.Comp.RefillTime);
        sac.Comp.Air.AdjustMoles(Gas.Oxygen, MathF.Min(missing, portion));
    }
}
