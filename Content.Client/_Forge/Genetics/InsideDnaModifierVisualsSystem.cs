using System.Numerics;
using Content.Shared._CE.ZLevels.Core.Components;
using Content.Shared._Forge.Genetics.Components;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;

namespace Content.Client._Forge.Genetics;

public sealed partial class InsideDnaModifierVisualsSystem : EntitySystem
{
    /// <summary>
    /// Centre of the glass in dna_modifier.rsi, in tiles above the machine.
    /// </summary>
    private static readonly Vector2 GlassOffset = new(0f, 0.5f);

    [Dependency] private IOverlayManager _overlay = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<InsideDnaModifierComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<InsideDnaModifierComponent, ComponentRemove>(OnRemove);
        _overlay.AddOverlay(new DnaModifierBackOverlay(EntityManager, _sprite, _transform));
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlay.RemoveOverlay<DnaModifierBackOverlay>();
    }

    private void OnStartup(Entity<InsideDnaModifierComponent> ent, ref ComponentStartup args)
    {
        if (!TryComp<SpriteComponent>(ent, out var sprite))
            return;

        // A started Z body keeps its clean offset apart from the sprite, which may be mid-animation.
        ent.Comp.PreviousOffset = TryComp<CEZPhysicsComponent>(ent, out var zPhys) && zPhys.Running
            ? zPhys.SpriteOffsetDefault
            : sprite.Offset;
        SetOffset((ent.Owner, sprite), GlassOffset);
    }

    private void OnRemove(Entity<InsideDnaModifierComponent> ent, ref ComponentRemove args)
    {
        if (TryComp<SpriteComponent>(ent, out var sprite))
            SetOffset((ent.Owner, sprite), ent.Comp.PreviousOffset);
    }

    /// <summary>
    /// Z levels reset every sprite to its default offset each frame, so the default has to move too.
    /// </summary>
    private void SetOffset(Entity<SpriteComponent> ent, Vector2 offset)
    {
        if (TryComp<CEZPhysicsComponent>(ent, out var zPhys))
            zPhys.SpriteOffsetDefault = offset;

        _sprite.SetOffset(ent.AsNullable(), offset);
    }
}
