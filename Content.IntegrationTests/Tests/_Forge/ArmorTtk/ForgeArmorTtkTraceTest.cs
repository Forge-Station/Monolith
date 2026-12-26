#nullable enable
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Server._WF.Wolfmed.Consciousness;
using Content.Server._WF.Wolfmed.Life;
using Content.Server.Projectiles;
using Content.Shared._Onyx.Wounds;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._WF.Wolfmed.Consciousness;
using Content.Shared._WF.Wolfmed.Targeting;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Projectiles;
using Robust.Shared.GameObjects;
using Robust.Shared.Physics.Components;

namespace Content.IntegrationTests.Tests._Forge.ArmorTtk;

/// <summary>
/// Hit-by-hit trace of what a naked human's consciousness reads while rounds land in the torso: which input puts
/// it down, and why the time to Out barely moves with the calibre. Measurement, run on demand.
/// </summary>
[TestFixture]
public sealed class ForgeArmorTtkTraceTest : GameTest
{
    [Test, Explicit("Measurement, not a check: run on demand.")]
    [TestCase("Bullet9x19mmFMJ")]
    [TestCase("Bullet127x99mm")]
    [TestCase("ForgeBulletLaserHeavy")]
    public async Task TraceTorsoHits(string round)
    {
        await Server.WaitIdleAsync();
        var entities = Server.EntMan;
        var map = await Pair.CreateTestMap();
        var log = new StringBuilder($"{round}, torso, 0.5 s between hits\n");

        await Server.WaitPost(() =>
        {
            entities.System<WolfmedAimScatterSystem>().ForcedRoll = 0f;
            var projectiles = entities.System<ProjectileSystem>();
            var life = entities.System<WolfmedLifeSystem>();
            var consciousness = entities.System<WolfmedConsciousnessSystem>();
            var pain = entities.System<PainSystem>();
            var body = entities.System<SharedBodySystem>();

            var shooter = entities.SpawnEntity("MobHuman", map.GridCoords);
            entities.GetComponent<TargetingComponent>(shooter).Target = TargetBodyPart.Torso;
            var gun = entities.SpawnEntity("WeaponPistolMk58", map.GridCoords);
            var target = entities.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(5, 0)));
            var torso = body.GetBodyChildren(target).First(p => p.Component.PartType == BodyPartType.Torso).Id;

            for (var hit = 1; hit <= 40; hit++)
            {
                var bullet = entities.SpawnEntity(round, map.GridCoords.Offset(new Vector2(4, 0)));
                var projectile = entities.GetComponent<ProjectileComponent>(bullet);
                projectile.Weapon = gun;
                projectiles.SetShooter(bullet, projectile, shooter);
                projectiles.ProjectileCollide((bullet, projectile, entities.GetComponent<PhysicsComponent>(bullet)), target);
                if (!entities.Deleted(bullet))
                    entities.DeleteEntity(bullet);

                life.Tick(target, 0.5f);
                consciousness.Refresh(target);
                var c = entities.GetComponent<WolfmedConsciousnessComponent>(target);
                var torsoDamage = entities.GetComponent<DamageableComponent>(torso).TotalDamage;
                var bodyPain = entities.TryGetComponent(target, out PainComponent? bp) ? pain.GetPain((target, bp)).Float() : -1f;
                var torsoPain = entities.TryGetComponent(torso, out PainComponent? tp) ? pain.GetPain((torso, tp)).Float() : -1f;
                log.AppendLine($"hit {hit,2}: {c.State,-11} cause {c.Cause,-10} bodyPain {bodyPain,6:0.0} " +
                               $"summed {consciousness.GetUncappedPain(target),6:0.0} torsoPain {torsoPain,6:0.0} " +
                               $"cap {(bp?.SoftPainCap.Float() ?? 0),5:0} blood {c.BloodFraction:0.000} torsoDmg {torsoDamage}");
                if (c.State == WolfmedConsciousness.Unconscious)
                    break;
            }

            entities.System<WolfmedAimScatterSystem>().ForcedRoll = null;
        });

        TestContext.Out.WriteLine(log.ToString());
    }
}
