using Content.Shared.Atmos;

namespace Content.Server.Atmos.EntitySystems;

public sealed partial class AtmosphereSystem
{
    /// <summary>
    /// Merges as much of a mixture into a receiver as keeps the receiver at or below a pressure, and puts the rest back
    /// where it came from.
    /// </summary>
    /// <param name="receiver">The mixture to fill.</param>
    /// <param name="giver">The gas already taken out of <paramref name="source"/>.</param>
    /// <param name="source">Where the gas that did not fit goes back to.</param>
    /// <param name="maxPressure">The pressure in kPa the receiver may not be pushed past.</param>
    /// <returns>How many moles the receiver took.</returns>
    public float MergeUpToPressure(GasMixture receiver, GasMixture giver, GasMixture source, float maxPressure)
    {
        var rest = giver.RemoveRatio(1f - FractionToReachPressure(receiver, giver, maxPressure));

        Merge(receiver, giver);
        Merge(source, rest);
        return giver.TotalMoles;
    }

    /// <summary>
    /// The share of a mixture that can be merged into a receiver before it goes past a pressure, from 0 to 1.
    /// Unlike a plain PV = nRT, this counts the heat: a little hot gas of a high heat capacity warms all the cold gas
    /// it lands in, and the pressure climbs far more than its own moles would raise it.
    /// </summary>
    public float FractionToReachPressure(GasMixture receiver, GasMixture giver, float maxPressure)
    {
        // With f the share merged, n moles, C heat capacity and T temperature, the mix ends up at
        //     n = n0 + f * n1,    T = (C0 * T0 + f * C1 * T1) / (C0 + f * C1)
        // and n * T = PV / R at the limit, which is a quadratic in f with at most one positive root.
        double limit = maxPressure * receiver.Volume / Atmospherics.R;
        double receiverMoles = receiver.TotalMoles;
        double giverMoles = giver.TotalMoles;

        if (giverMoles <= 0)
            return 1f;

        if (receiverMoles * receiver.Temperature >= limit)
            return 0f;

        double receiverCapacity = GetHeatCapacity(receiver);
        double giverCapacity = GetHeatCapacity(giver);
        var receiverEnergy = receiverCapacity * receiver.Temperature;
        var giverEnergy = giverCapacity * giver.Temperature;

        var a = giverMoles * giverEnergy;
        var b = receiverMoles * giverEnergy + giverMoles * receiverEnergy - limit * giverCapacity;
        var c = receiverMoles * receiverEnergy - limit * receiverCapacity;

        // All of it fits.
        if (a + b + c <= 0)
            return 1f;

        var root = Math.Sqrt(Math.Max(0, b * b - 4 * a * c));
        var fraction = b > 0 ? -2 * c / (b + root) : (root - b) / (2 * a);

        return (float) Math.Clamp(fraction, 0, 1);
    }
}
