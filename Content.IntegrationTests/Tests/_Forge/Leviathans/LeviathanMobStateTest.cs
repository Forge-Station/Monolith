#nullable enable
using System.Threading.Tasks;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.FixedPoint;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Leviathans;

[TestFixture]
public sealed class LeviathanMobStateTest
{
    /// <summary>
    /// A leviathan is alive right up to its death threshold and never enters critical.
    /// </summary>
    [Test]
    [TestCase("MobForgeVoidDrake")]
    [TestCase("MobForgeVoidWorm")]
    [TestCase("MobForgeVoidMedusa")]
    public async Task LeviathanDiesWithoutCritical(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var thresholds = server.System<MobThresholdSystem>();
            var mobState = server.System<MobStateSystem>();
            var damageable = server.System<DamageableSystem>();
            var slash = server.ProtoMan.Index<DamageTypePrototype>("Slash");

            var uid = entMan.SpawnEntity(prototype, map.MapCoords);
            var state = entMan.GetComponent<MobStateComponent>(uid);

            Assert.That(thresholds.TryGetThresholdForState(uid, MobState.Critical, out _), Is.False);
            Assert.That(thresholds.TryGetDeadThreshold(uid, out var dead), Is.True);

            mobState.ChangeMobState(uid, MobState.Critical);
            Assert.That(state.CurrentState, Is.EqualTo(MobState.Alive), "Nothing may force a leviathan into critical.");

            damageable.TryChangeDamage(uid, new DamageSpecifier(slash, dead!.Value - FixedPoint2.New(1)), true);
            Assert.That(state.CurrentState, Is.EqualTo(MobState.Alive), "Alive just below the death threshold.");

            damageable.TryChangeDamage(uid, new DamageSpecifier(slash, FixedPoint2.New(2)), true);
            Assert.That(state.CurrentState, Is.EqualTo(MobState.Dead), "Dead at the death threshold.");

            entMan.DeleteEntity(uid);
        });

        await pair.CleanReturnAsync();
    }
}
