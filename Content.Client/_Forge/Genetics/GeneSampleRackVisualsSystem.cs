using System.Diagnostics.CodeAnalysis;
using Content.Shared._Forge.Genetics;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Storage;
using Robust.Client.GameObjects;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Genetics;

/// <summary>
/// Shows one glass layer per vial in the rack, and a liquid layer tinted by whatever reagent is in that vial.
/// </summary>
public sealed class GeneSampleRackVisualsSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GeneSampleRackVisualsComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<GeneSampleRackVisualsComponent, EntInsertedIntoContainerMessage>(OnInserted);
        SubscribeLocalEvent<GeneSampleRackVisualsComponent, EntRemovedFromContainerMessage>(OnRemoved);
        SubscribeLocalEvent<RefillableSolutionComponent, SolutionChangedEvent>(OnSolutionChanged);
    }

    private void OnStartup(Entity<GeneSampleRackVisualsComponent> ent, ref ComponentStartup args)
    {
        UpdateRack(ent);
    }

    private void OnInserted(Entity<GeneSampleRackVisualsComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID != StorageComponent.ContainerId)
            return;

        UpdateRack(ent);
    }

    private void OnRemoved(Entity<GeneSampleRackVisualsComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID != StorageComponent.ContainerId)
            return;

        UpdateRack(ent);
    }

    private void OnSolutionChanged(Entity<RefillableSolutionComponent> ent, ref SolutionChangedEvent args)
    {
        var parent = Transform(ent).ParentUid;
        if (!TryComp<GeneSampleRackVisualsComponent>(parent, out var rack))
            return;

        UpdateRack((parent, rack));
    }

    private void UpdateRack(Entity<GeneSampleRackVisualsComponent> rack)
    {
        if (!TryComp<StorageComponent>(rack, out var storage) || storage.Container == null)
            return;

        if (!TryComp<SpriteComponent>(rack, out var sprite))
            return;

        var items = storage.Container.ContainedEntities;
        for (var i = 0; i < GeneSampleRackVisualsComponent.Slots; i++)
        {
            var slot = i + 1;
            var occupied = i < items.Count;
            SetVisible(rack, sprite, $"glass-{slot}", occupied);

            var showLiquid = false;
            var color = Color.White;
            if (occupied
                && TryGetLiquid(items[i], out var solution)
                && solution.Volume > 0)
            {
                showLiquid = true;
                color = solution.GetColor(_prototypes);
            }

            if (!_sprite.LayerMapTryGet((rack, sprite), $"liquid-{slot}", out var liquid, false))
                continue;

            _sprite.LayerSetVisible((rack, sprite), liquid, showLiquid);
            if (showLiquid)
                _sprite.LayerSetColor((rack, sprite), liquid, color);
        }
    }

    /// <summary>
    /// Ordinary vials and genetics tubes keep their liquid under different names.
    /// </summary>
    private bool TryGetLiquid(EntityUid vial, [NotNullWhen(true)] out Solution? solution)
    {
        return _solutions.TryGetSolution(vial, "beaker", out _, out solution)
               || _solutions.TryGetSolution(vial, "sample", out _, out solution);
    }

    private void SetVisible(EntityUid uid, SpriteComponent sprite, string layer, bool visible)
    {
        if (!_sprite.LayerMapTryGet((uid, sprite), layer, out var index, false))
            return;

        _sprite.LayerSetVisible((uid, sprite), index, visible);
    }
}
