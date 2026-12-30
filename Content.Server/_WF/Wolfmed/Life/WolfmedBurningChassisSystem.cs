using Content.Server._Goobstation.Temperature;
using Content.Server.Temperature.Components;
using Content.Server.Temperature.Systems;
using Content.Shared.Atmos.Components;
using Robust.Shared.Timing;

namespace Content.Server._WF.Wolfmed.Life;

/// <summary>Heats a burning body that dies of overheating, as fire did before Monolith#4831.</summary>
// A silicon takes no fire damage: a fire hurts it only by heating the chassis until it overheats. The tile fire
// port made a burning body heat the air and not itself, which left a burning chassis unharmed.
public sealed partial class WolfmedBurningChassisSystem : EntitySystem
{
    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        // Forge-Change: FlammableSystem.cs already applies 12500 * FireStacks heat/s (this fork does not have Monolith#4831).
        // Heating again here doubles burning IPC heat gain and halves shutdown/death times.
    }
}
