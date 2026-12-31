using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Atmos.Piping.Binary.Components;
using Content.Server.Atmos.Portable;
using Content.Server.Medical.Components;
using Content.Server.Research.Disk;
using Content.Server.Storage.Components;
using Content.Server._NF.Atmos.Components;
using Content.Shared._FarHorizons.Power.Generation.FissionGenerator;
using Content.Shared._Funkystation.Atmos.Components;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Disposal.Components;
using Content.Shared.Research.Components;
using Content.Shared.Research.TechnologyDisk.Components;
using Robust.Shared.Containers;

namespace Content.Server._Forge.Persistence;

/// <summary>
/// What may not carry over from one round to the next: research, technology and company disks, and any gas outside a
/// canister. Applied when something saved is loaded, so it also covers what was saved before a rule was added.
/// </summary>
/// <remarks>
/// The disks are also on the blacklists of the company vault and the safety deposit boxes; keep those in step with
/// <see cref="IsForbidden"/>.
/// </remarks>
public sealed class RoundPersistenceSystem : EntitySystem
{
    [Dependency] private AtmosphereSystem _atmosphere = default!;
    [Dependency] private SharedContainerSystem _container = default!;

    /// <summary>Whether this entity itself may not be kept between rounds.</summary>
    public bool IsForbidden(EntityUid uid)
    {
        return HasComp<DisciplinesDiskComponent>(uid) ||
               HasComp<ResearchDiskComponent>(uid) ||
               HasComp<TechnologyDiskComponent>(uid);
    }

    /// <summary>Whether this entity or anything inside it may not be kept between rounds.</summary>
    public bool HasForbidden(EntityUid uid)
    {
        if (IsForbidden(uid))
            return true;

        var children = Transform(uid).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (HasForbidden(child))
                return true;
        }

        return false;
    }

    /// <summary>A ship out of a hangar: no disks, not even in its research servers, and only ordinary air.</summary>
    public void CleanShip(EntityUid grid)
    {
        CleanContents(grid);
        _atmosphere.FillWithFreshAir(grid);
    }

    /// <summary>A stored item just loaded. Returns false when the item itself was forbidden and is gone.</summary>
    public bool CleanItem(EntityUid item)
    {
        if (IsForbidden(item))
        {
            Del(item);
            return false;
        }

        EmptyGas(item);
        CleanContents(item);
        return true;
    }

    private void CleanContents(EntityUid root)
    {
        var forbidden = new List<EntityUid>();
        var pending = new Stack<EntityUid>();
        pending.Push(root);

        while (pending.TryPop(out var parent))
        {
            var children = Transform(parent).ChildEnumerator;
            while (children.MoveNext(out var child))
            {
                if (IsForbidden(child))
                {
                    forbidden.Add(child);
                    continue;
                }

                EmptyGas(child);
                pending.Push(child);
            }
        }

        foreach (var uid in forbidden)
        {
            // Taken out first, so a research server drops what the disk unlocked.
            _container.TryRemoveFromContainer(uid, force: true);
            Del(uid);
        }
    }

    /// <summary>Pipes need nothing here: their gas belongs to the pipe net, which is not saved.</summary>
    private void EmptyGas(EntityUid uid)
    {
        if (TryComp(uid, out GasTankComponent? tank))
            Empty(tank.Air);
        if (TryComp(uid, out GasMixtureHolderComponent? holder))
            Empty(holder.Air);
        if (TryComp(uid, out GasPortComponent? port))
            Empty(port.Buffer);
        if (TryComp(uid, out PortableScrubberComponent? scrubber))
            Empty(scrubber.Air);
        if (TryComp(uid, out GasSalePointComponent? sale))
            Empty(sale.GasStorage);
        if (TryComp(uid, out CrystallizerComponent? crystallizer))
            Empty(crystallizer.CrystallizerGasMixture);
        if (TryComp(uid, out NuclearReactorComponent? reactor))
            Empty(reactor.AirContents);
        if (TryComp(uid, out ReactorPartComponent? part))
            Empty(part.AirContents);
        if (TryComp(uid, out EntityStorageComponent? storage))
            Empty(storage.Air);
        if (TryComp(uid, out DisposalUnitComponent? disposal))
            Empty(disposal.Air);
        if (TryComp(uid, out CryoPodAirComponent? cryo))
            Empty(cryo.Air);
    }

    private static void Empty(GasMixture? mixture)
    {
        if (mixture is { Immutable: false })
            mixture.Clear();
    }
}
