using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.AutoHelmet;

/// <summary>
/// A suit that throws its stowed helmet up when its wearer is hit in the head, in time for that very hit. An EMP that
/// takes the suit's electronics down stops it too.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ForgeAutoHelmetComponent : Component
{
    /// <summary>Time before the reflex works again.</summary>
    [DataField]
    public TimeSpan Cooldown = TimeSpan.FromSeconds(30);

    [ViewVariables]
    public TimeSpan ReadyAt;

    [DataField]
    public SoundSpecifier? Sound = new SoundPathSpecifier("/Audio/Mecha/mechmove03.ogg");
}
