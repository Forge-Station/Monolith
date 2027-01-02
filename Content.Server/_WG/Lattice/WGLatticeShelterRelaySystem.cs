using System.Collections.Generic;
using Content.Server.Power.Components;
using Content.Shared._WG.Lattice;
using Content.Shared.Inventory.Events;
using Content.Shared.Power;

namespace Content.Server._WG.Lattice;

/// <summary>
/// Drift only looks for shelter on the ship and on the person. The stabiliser and the charm carry the numbers;
/// this copies them onto the grid while the machine is anchored and powered, and onto the wearer while the charm is on.
/// </summary>
public sealed class WGLatticeShelterRelaySystem : EntitySystem
{
    public override void Initialize()
    {
        SubscribeLocalEvent<WGLatticeShelterComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<WGLatticeShelterComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<WGLatticeShelterComponent, PowerChangedEvent>(OnPower);
        SubscribeLocalEvent<WGLatticeShelterComponent, AnchorStateChangedEvent>(OnAnchor);
        SubscribeLocalEvent<WGLatticeShelterComponent, GotEquippedEvent>(OnEquipped);
        SubscribeLocalEvent<WGLatticeShelterComponent, GotUnequippedEvent>(OnUnequipped);
    }

    private void OnStartup(EntityUid uid, WGLatticeShelterComponent component, ComponentStartup args)
    {
        if (HasComp<ApcPowerReceiverComponent>(uid))
            RefreshMachine(uid);
    }

    private void OnShutdown(EntityUid uid, WGLatticeShelterComponent component, ComponentShutdown args)
    {
        Clear(uid);
    }

    private void OnPower(EntityUid uid, WGLatticeShelterComponent component, ref PowerChangedEvent args)
    {
        RefreshMachine(uid);
    }

    private void OnAnchor(EntityUid uid, WGLatticeShelterComponent component, ref AnchorStateChangedEvent args)
    {
        if (HasComp<ApcPowerReceiverComponent>(uid))
            RefreshMachine(uid);
    }

    private void OnEquipped(EntityUid uid, WGLatticeShelterComponent component, GotEquippedEvent args)
    {
        if (!HasComp<ApcPowerReceiverComponent>(uid))
            SetTarget(uid, args.Equipee);
    }

    private void OnUnequipped(EntityUid uid, WGLatticeShelterComponent component, GotUnequippedEvent args)
    {
        if (!HasComp<ApcPowerReceiverComponent>(uid))
            Clear(uid);
    }

    private void RefreshMachine(EntityUid uid)
    {
        if (!TryComp<ApcPowerReceiverComponent>(uid, out var power))
            return;

        var xform = Transform(uid);
        var on = power.Powered && xform.Anchored && xform.GridUid is { } grid && grid != uid;
        SetTarget(uid, on ? xform.GridUid : null);
    }

    private void Clear(EntityUid source)
    {
        SetTarget(source, null);
    }

    private void SetTarget(EntityUid source, EntityUid? target)
    {
        if (!TryComp<WGLatticeShelterLinkComponent>(source, out var link))
        {
            if (target is not { } first)
                return;

            link = AddComp<WGLatticeShelterLinkComponent>(source);
            link.Target = first;
            Register(source, first);
            return;
        }

        if (link.Target == target)
            return;

        if (link.Target is { } old && !TerminatingOrDeleted(old))
            Unregister(source, old);

        if (target is not { } next)
        {
            RemComp<WGLatticeShelterLinkComponent>(source);
            return;
        }

        link.Target = next;
        Register(source, next);
    }

    private void Register(EntityUid source, EntityUid target)
    {
        var sources = EnsureComp<WGLatticeShelterSourcesComponent>(target);
        sources.Sources.Add(source);
        Recompute(target, sources);
    }

    private void Unregister(EntityUid source, EntityUid target)
    {
        if (!TryComp<WGLatticeShelterSourcesComponent>(target, out var sources))
            return;

        if (!sources.Sources.Remove(source))
            return;

        Recompute(target, sources);
    }

    /// <summary>
    /// The strongest working source wins. When the last one switches off, the copied shelter goes with it.
    /// </summary>
    private void Recompute(EntityUid target, WGLatticeShelterSourcesComponent sources)
    {
        sources.Sources.RemoveWhere(source => TerminatingOrDeleted(source) || !HasComp<WGLatticeShelterComponent>(source));
        if (sources.Sources.Count == 0)
        {
            RemComp<WGLatticeShelterComponent>(target);
            RemComp<WGLatticeShelterSourcesComponent>(target);
            return;
        }

        var shelter = 0f;
        var stops = false;
        foreach (var source in sources.Sources)
        {
            if (!TryComp<WGLatticeShelterComponent>(source, out var comp))
                continue;

            shelter = Math.Max(shelter, comp.Shelter);
            stops |= comp.StopsTaking;
        }

        var applied = EnsureComp<WGLatticeShelterComponent>(target);
        applied.Shelter = shelter;
        applied.StopsTaking = stops;
        Dirty(target, applied);
    }
}

/// <summary>On the stabiliser or charm: which ship or person currently carries its shelter.</summary>
[RegisterComponent]
public sealed partial class WGLatticeShelterLinkComponent : Component
{
    public EntityUid? Target;
}

/// <summary>On the ship or person: the machines and charms whose shelter was copied here.</summary>
[RegisterComponent]
public sealed partial class WGLatticeShelterSourcesComponent : Component
{
    public HashSet<EntityUid> Sources = new();
}
