using Content.Shared.Interaction;
using Content.Shared.Tag;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Leviathans;

/// <summary>
/// Hangs a carried trophy on the wall it is used on, facing the user. Taking it down is a construction graph step.
/// </summary>
public sealed partial class WallTrophySystem : EntitySystem
{
    private static readonly ProtoId<TagPrototype> WallTag = "Wall";

    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TagSystem _tag = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WallTrophyComponent, AfterInteractEvent>(OnAfterInteract);
    }

    private void OnAfterInteract(Entity<WallTrophyComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } wall || !_tag.HasTag(wall, WallTag))
            return;

        var wallXform = Transform(wall);
        if (wallXform.GridUid is not { } grid)
            return;

        args.Handled = true;

        var toUser = _transform.GetWorldPosition(args.User) - _transform.GetWorldPosition(wall);
        var facing = (-_transform.GetWorldRotation(grid)).RotateVec(toUser).ToWorldAngle().GetCardinalDir();

        var mounted = Spawn(ent.Comp.Mounted, wallXform.Coordinates);
        _transform.SetLocalRotation(mounted, facing.ToAngle());
        _audio.PlayPvs(ent.Comp.Sound, mounted);
        QueueDel(ent);
    }
}
