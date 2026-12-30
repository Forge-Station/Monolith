using Content.Shared.Damage;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Random;

namespace Content.Server._Forge.Leviathans;

internal static class LeviathanVitals
{
    /// <summary>
    /// Bell-shaped roll in [min, max]: mean of three uniform rolls. Same mean as a flat roll,
    /// but near-min and near-max extremes become practically impossible.
    /// </summary>
    public static int RollBell(IRobustRandom random, int min, int max)
    {
        min = Math.Max(1, min);
        max = Math.Max(min, max);
        var sum = 0L;
        for (var i = 0; i < 3; i++)
            sum += random.Next(min, max + 1);

        return (int) (sum / 3);
    }

    public static int RollHealth(IEntityManager entMan, MobThresholdSystem thresholds, IRobustRandom random, EntityUid uid, int min, int max)
    {
        var hp = RollBell(random, min, max);
        ApplyHealth(entMan, thresholds, uid, hp);
        return hp;
    }

    public static void ApplyHealth(IEntityManager entMan, MobThresholdSystem thresholds, EntityUid uid, int hp)
    {
        if (!entMan.TryGetComponent<MobThresholdsComponent>(uid, out var mobThresholds)
            || !entMan.HasComponent<MobStateComponent>(uid)
            || !entMan.HasComponent<DamageableComponent>(uid))
        {
            return;
        }

        hp = Math.Max(1, hp);
        var crit = Math.Max(1, (int) (hp * 0.92f));
        if (crit >= hp)
            crit = hp;
        thresholds.SetMobStateThreshold(uid, crit, MobState.Critical, mobThresholds);
        thresholds.SetMobStateThreshold(uid, hp, MobState.Dead, mobThresholds);
    }
}
