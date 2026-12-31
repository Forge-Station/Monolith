using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Leviathans;

/// <summary>
/// An item that turns into a wall-mounted entity when used on a wall.
/// </summary>
[RegisterComponent]
[Access(typeof(WallTrophySystem))]
public sealed partial class WallTrophyComponent : Component
{
    [DataField(required: true)]
    public EntProtoId Mounted;

    [DataField]
    public SoundSpecifier? Sound = new SoundPathSpecifier("/Audio/Items/screwdriver2.ogg");
}
