#nullable enable
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Server.Projectiles;
using Content.Shared._Forge.ArmorAbsorb;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._WF.Wolfmed.Targeting;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Content.Shared.Projectiles;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;

namespace Content.IntegrationTests.Tests._Forge.ArmorAbsorb;

/// <summary>
/// An absorbing layer stops a round at or under its threshold and lets a heavier one through; the threshold is the
/// suit's own.
/// </summary>
[TestFixture]
[TestOf(typeof(ForgeArmorAbsorbSystem))]
public sealed class ForgeArmorAbsorbTest : GameTest
{
    private const string Suit = "ClothingOuterArmorBasic";
    private const string Round = "Bullet9x19mmFMJ"; // 21 Piercing, AP 0.05

    [TestCase(24, true)]
    [TestCase(18, false)]
    public async Task LightRoundsStickTest(int threshold, bool stopped)
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var aim = entities.System<WolfmedAimScatterSystem>();

        await Server.WaitAssertion(() =>
        {
            aim.ForcedRoll = 0f;
            var target = entities.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(5, 0)));
            var suit = entities.SpawnEntity(Suit, map.GridCoords);
            entities.AddComponent(suit, new ForgeArmorAbsorbComponent { Threshold = threshold });
            Assert.That(entities.System<InventorySystem>().TryEquip(target, suit, "outerClothing", true, true), Is.True);

            Fire(entities, map.GridCoords, target);
            aim.ForcedRoll = null;

            var piercing = entities.GetComponent<DamageableComponent>(target).Damage.DamageDict
                .GetValueOrDefault("Piercing");
            if (stopped)
                Assert.That(piercing, Is.EqualTo(FixedPoint2.Zero), "a round under the threshold went through.");
            else
                Assert.That(piercing, Is.GreaterThan(FixedPoint2.Zero), "a round over the threshold was stopped.");
        });
    }

    private static void Fire(IEntityManager entities, EntityCoordinates coords, EntityUid target)
    {
        var shooter = entities.SpawnEntity("MobHuman", coords);
        entities.GetComponent<TargetingComponent>(shooter).Target = TargetBodyPart.Torso;
        var gun = entities.SpawnEntity("WeaponPistolMk58", coords);
        var bullet = entities.SpawnEntity(Round, coords);
        var projectile = entities.GetComponent<ProjectileComponent>(bullet);
        projectile.Weapon = gun;
        var projectiles = entities.System<ProjectileSystem>();
        projectiles.SetShooter(bullet, projectile, shooter);
        projectiles.ProjectileCollide((bullet, projectile, entities.GetComponent<PhysicsComponent>(bullet)), target);
    }
}
