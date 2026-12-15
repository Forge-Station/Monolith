#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests._Forge.ArmorTtk;
using Content.IntegrationTests.Tests._WF.Wolfmed.Scenarios;
using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Projectiles;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared._Forge.CCVars;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._WF.Wolfmed.Targeting;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Emp;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Content.Shared.Projectiles;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;

namespace Content.IntegrationTests.Tests._Forge.ArmorPlates;

/// <summary>
/// The special rounds of the armour rework: lasers heat a plate until Heat burns through, RIP spreads a quarter of a hit over
/// the neighbouring parts, rubber passes its blow on to stamina harder, fire burns the whole body, and an EMP knocks
/// out a suit's electronics.
/// </summary>
[TestFixture]
[TestOf(typeof(ForgeArmorPlateSystem))]
public sealed class ForgeSpecialAmmoTest : GameTest
{
    private const string HeavySuit = "ClothingOuterHardsuitViperGroupJuggernaut"; // heavy, 40%
    private const string MediumSuit = "ClothingOuterHardsuitSecurity"; // medium, 25%
    private const string HeavyPlate = "ForgeArmorPlateSteelChestHeavyT1"; // 240
    private const string Laser = "ForgeBulletLaserLow"; // 20 Heat, AP 0.1

    /// <summary>
    /// Each laser hit within five seconds of the last wears the plate 15% harder, up to x2; at x2 a quarter of the Heat
    /// burns through the intact plate. A plate left alone cools down.
    /// </summary>
    [Test]
    public async Task LaserHeatsThePlateTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var plates = entities.System<ForgeArmorPlateSystem>();
        var aim = entities.System<WolfmedAimScatterSystem>();

        await Server.WaitAssertion(() =>
        {
            aim.ForcedRoll = 0f;
            var target = Target(entities, map.GridCoords, 0);
            ForgeArmorTtkBenchTest.Dress(entities, target, HeavySuit, [(ForgePlateZone.Chest, HeavyPlate)]);
            var plate = PlateOf(entities, target);

            // 20 Heat x (1 - 0.4) x 1.1 for AP 0.1 = 13.2 on a cool plate.
            var before = plate.Durability;
            Fire(entities, map.GridCoords, target, Laser);
            var first = before - plate.Durability;
            before = plate.Durability;
            Fire(entities, map.GridCoords, target, Laser);
            var second = before - plate.Durability;

            for (var i = 0; i < 6; i++)
                Fire(entities, map.GridCoords, target, Laser);

            Assert.Multiple(() =>
            {
                Assert.That(first, Is.EqualTo(13.2f).Within(0.01f));
                Assert.That(second, Is.EqualTo(13.2f * 1.15f).Within(0.01f), "the second hit did not burn harder.");
                Assert.That(plates.BurnFactor(plate), Is.EqualTo(ForgeArmorPlateSystem.BurnMax).Within(0.001f));
                Assert.That(plate.Durability, Is.GreaterThan(0f), "the heavy plate should still stand.");
                Assert.That(Damage(entities, target, "Heat"), Is.GreaterThan(FixedPoint2.Zero),
                    "at full heat a share of the Heat burns through the intact plate.");
            });

            plate.BurnResetAt = TimeSpan.Zero;
            Assert.That(plates.BurnFactor(plate), Is.EqualTo(1f), "a plate left alone cools down.");
            aim.ForcedRoll = null;
        });
    }

    /// <summary>A RIP round keeps three quarters of its damage on the struck part and shares the rest over the parts next to it.</summary>
    [Test]
    public async Task RipSplitsOverNeighboursTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var aim = entities.System<WolfmedAimScatterSystem>();
        EntityUid target = default;

        await Server.WaitAssertion(() =>
        {
            aim.ForcedRoll = 0f;
            target = Target(entities, map.GridCoords, 0);
            Fire(entities, map.GridCoords, target, "Bullet556x45mmRIP");
        });

        await Server.WaitRunTicks(3);
        await Server.WaitAssertion(() =>
        {
            aim.ForcedRoll = null;
            var torso = PartDamage(entities, target, BodyPartType.Torso, BodyPartSymmetry.None);
            var arm = PartDamage(entities, target, BodyPartType.Arm, BodyPartSymmetry.Left);
            var leg = PartDamage(entities, target, BodyPartType.Leg, BodyPartSymmetry.Right);
            var head = PartDamage(entities, target, BodyPartType.Head, BodyPartSymmetry.None);
            Assert.Multiple(() =>
            {
                Assert.That(torso, Is.GreaterThan(0f));
                Assert.That(arm, Is.GreaterThan(0f), "the arm next to the torso took no share.");
                Assert.That(leg, Is.GreaterThan(0f), "the leg next to the torso took no share.");
                Assert.That(head, Is.GreaterThan(0f), "the head next to the torso took no share.");
                Assert.That(arm, Is.LessThan(torso), "a neighbour's share should be smaller than the struck part's.");
            });
        });
    }

    /// <summary>A plate passes a rubber round's blow on to the wearer's stamina twice as hard.</summary>
    [Test]
    public async Task RubberDoublesPlateStaminaTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var aim = entities.System<WolfmedAimScatterSystem>();

        await Server.WaitAssertion(() =>
        {
            aim.ForcedRoll = 0f;
            // The same suit on both, so its own stamina resistance cancels out: only the plate's share differs.
            var naked = Target(entities, map.GridCoords, 0);
            ForgeArmorTtkBenchTest.Dress(entities, naked, MediumSuit, []);
            var plated = Target(entities, map.GridCoords, 2);
            ForgeArmorTtkBenchTest.Dress(entities, plated, MediumSuit, [(ForgePlateZone.Chest, "ForgeArmorPlateSteelChestNormalT1")]);
            Fire(entities, map.GridCoords, naked, "Bullet556x45mmRubber");
            Fire(entities, map.GridCoords, plated, "Bullet556x45mmRubber");
            aim.ForcedRoll = null;

            var nakedStamina = entities.GetComponent<StaminaComponent>(naked).StaminaDamage;
            var platedStamina = entities.GetComponent<StaminaComponent>(plated).StaminaDamage;
            // 4 Blunt x 0.75 held, x0.3 for a normal plate, x2 for rubber.
            Assert.That(platedStamina - nakedStamina, Is.EqualTo(4f * 0.75f * 0.3f * 2f).Within(0.05f));
        });
    }

    /// <summary>A burning body takes its fire damage on every part, not on one part a tick.</summary>
    [Test]
    public async Task FireBurnsTheWholeBodyTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var flammable = entities.System<FlammableSystem>();
        var scenario = new WolfmedScenario(entities);
        EntityUid target = default;

        await Server.WaitAssertion(() =>
        {
            // Fire needs air to burn.
            scenario.SetAir(map.MapUid, true);
            scenario.KeepGrid(map.Grid);
            target = Target(entities, map.GridCoords, 0);
            var comp = entities.GetComponent<FlammableComponent>(target);
            flammable.AdjustFireStacks(target, 3f, comp, ignite: true);
        });

        await RunSeconds(3);
        await Server.WaitAssertion(() =>
        {
            var body = entities.System<SharedBodySystem>();
            var burnt = body.GetBodyChildren(target)
                .Where(part => entities.HasComponent<DamageableComponent>(part.Id))
                .Select(part => entities.GetComponent<DamageableComponent>(part.Id).Damage.DamageDict
                    .GetValueOrDefault("Heat").Float())
                .ToList();
            Assert.That(burnt, Is.Not.Empty);
            Assert.That(burnt, Has.All.GreaterThan(0f), "fire left a part of the body untouched.");
        });
    }

    /// <summary>An EMP leaves the plate alone but takes the suit's electronics down for the CVar's seconds.</summary>
    [Test]
    public async Task EmpKnocksSuitElectronicsOutTest()
    {
        await OverrideCVar(Side.Server, ForgeCCVars.ArmorSuitEmpSeconds, 1f);
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var emp = entities.System<SharedEmpSystem>();
        var suitEmp = entities.System<ForgeSuitEmpSystem>();
        EntityUid suit = default;

        await Server.WaitAssertion(() =>
        {
            suit = entities.SpawnEntity(MediumSuit, map.GridCoords);
            Assert.That(suitEmp.IsOffline(suit), Is.False);
            emp.DoEmpEffects(suit, 1000f, TimeSpan.Zero);
            Assert.That(suitEmp.IsOffline(suit), Is.True, "the EMP did not take the suit's electronics down.");
        });

        await RunSeconds(2);
        await Server.WaitAssertion(() =>
            Assert.That(suitEmp.IsOffline(suit), Is.False, "the suit's electronics never came back."));
    }

    private static EntityUid Target(IEntityManager entities, EntityCoordinates coords, int row) =>
        entities.SpawnEntity("MobHuman", coords.Offset(new Vector2(5, row * 2)));

    private static void Fire(IEntityManager entities, EntityCoordinates coords, EntityUid target, string round)
    {
        var shooter = entities.SpawnEntity("MobHuman", coords);
        entities.GetComponent<TargetingComponent>(shooter).Target = TargetBodyPart.Torso;
        var gun = entities.SpawnEntity("WeaponPistolMk58", coords);
        var bullet = entities.SpawnEntity(round, coords);
        var projectile = entities.GetComponent<ProjectileComponent>(bullet);
        projectile.Weapon = gun;
        var projectiles = entities.System<ProjectileSystem>();
        projectiles.SetShooter(bullet, projectile, shooter);
        projectiles.ProjectileCollide((bullet, projectile, entities.GetComponent<PhysicsComponent>(bullet)), target);
    }

    private static ForgeArmorPlateComponent PlateOf(IEntityManager entities, EntityUid wearer)
    {
        var plates = entities.System<ForgeArmorPlateSystem>();
        Assert.That(entities.System<InventorySystem>().TryGetSlotEntity(wearer, "outerClothing", out var suit), Is.True);
        var carrier = entities.GetComponent<ForgePlateCarrierComponent>(suit!.Value);
        Assert.That(plates.TryGetPlate((suit.Value, carrier), ForgePlateZone.Chest, out var plate), Is.True);
        return plate.Comp;
    }

    private static FixedPoint2 Damage(IEntityManager entities, EntityUid body, string type) =>
        entities.GetComponent<DamageableComponent>(body).Damage.DamageDict.GetValueOrDefault(type);

    private static float PartDamage(IEntityManager entities, EntityUid body, BodyPartType type, BodyPartSymmetry symmetry)
    {
        var part = entities.System<SharedBodySystem>().GetBodyChildren(body)
            .First(p => p.Component.PartType == type && p.Component.Symmetry == symmetry).Id;
        return entities.GetComponent<DamageableComponent>(part).Damage.GetTotal().Float();
    }
}
