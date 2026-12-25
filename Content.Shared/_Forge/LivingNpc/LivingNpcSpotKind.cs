namespace Content.Shared._Forge.LivingNpc;

/// <summary>
/// What a <see cref="Components.LivingNpcSpotComponent"/> is for.
/// </summary>
public enum LivingNpcSpotKind : byte
{
    Work,
    Rest,
    Social,
    Patrol,

    /// <summary>Where officers see released prisoners off to. Nobody spends a shift there.</summary>
    Exit,
}
