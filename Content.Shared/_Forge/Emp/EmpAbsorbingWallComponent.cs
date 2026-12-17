using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Emp;

/// <summary>
/// Wall that drinks EMP pulses — reduces pulse energy and can cancel EmpAttempt behind it.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class EmpAbsorbingWallComponent : Component
{
    /// <summary>
    /// Fraction of remaining EMP energy this wall removes when inside the blast radius (0–1).
    /// </summary>
    [DataField]
    public float AbsorbFraction = 0.35f;

    /// <summary>
    /// Damage applied to the wall when it absorbs EMP energy.
    /// </summary>
    [DataField]
    public DamageSpecifier AbsorbDamage = new()
    {
        DamageDict =
        {
            ["Shock"] = 40,
            ["Structural"] = 80
        }
    };
}
