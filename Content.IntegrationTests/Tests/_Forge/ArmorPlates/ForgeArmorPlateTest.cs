#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Tests._Forge.ArmorTtk;
using Content.Server.Projectiles;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared._Forge.CCVars;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._WF.Wolfmed.Targeting;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.FixedPoint;
using Content.Shared.Projectiles;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;

namespace Content.IntegrationTests.Tests._Forge.ArmorPlates;

/// <summary>
/// The plate model through the live hit path: the plate takes a hit whole, what gets past it meets the suit's own armour,
/// Structural damage breaks plates, and the slot rules.
/// </summary>
[TestFixture]
[TestOf(typeof(ForgeArmorPlateSystem))]
public sealed class ForgeArmorPlateTest : GameTest
{
    private const string MediumSuit = "ClothingOuterHardsuitSecurity"; // -15% speed: medium
    private const string LightSuit = "ClothingOuterArmorBasic"; // no slowdown: light
    private const string HeavySuit = "ClothingOuterHardsuitViperGroupJuggernaut"; // -32.5% speed: heavy
    private const string ChestPlate = "ForgeArmorPlateSteelChestNormalT1"; // 225
    private const string Round = "Bullet9x19mmFMJ"; // 21 Piercing, AP 0.05

    [Test]
    public async Task SuitClassesFollowSpeedTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var plates = entities.System<ForgeArmorPlateSystem>();

        await Server.WaitAssertion(() =>
        {
            Entity<ForgePlateCarrierComponent> Carrier(string id)
            {
                var uid = entities.SpawnEntity(id, map.GridCoords);
                return (uid, entities.GetComponent<ForgePlateCarrierComponent>(uid));
            }

            var light = Carrier(LightSuit);
            var medium = Carrier(MediumSuit);
            var heavy = Carrier(HeavySuit);
            var helmet = Carrier("ClothingHeadHelmetBasic");

            Assert.Multiple(() =>
            {
                Assert.That(plates.GetClass(light), Is.EqualTo(ForgeSuitClass.Light));
                Assert.That(plates.GetClass(medium), Is.EqualTo(ForgeSuitClass.Medium));
                Assert.That(plates.GetClass(heavy), Is.EqualTo(ForgeSuitClass.Heavy));
                Assert.That(plates.GetZones(light), Is.EquivalentTo(new[] { ForgePlateZone.Chest }));
                Assert.That(plates.GetZones(heavy),
                    Is.EquivalentTo(new[] { ForgePlateZone.Chest, ForgePlateZone.Arms, ForgePlateZone.Legs }));
                Assert.That(plates.GetZones(helmet), Is.EquivalentTo(new[] { ForgePlateZone.Head }));
            });
        });
    }

    [Test]
    public async Task SlotRulesTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var plates = entities.System<ForgeArmorPlateSystem>();

        await Server.WaitAssertion(() =>
        {
            Entity<ForgePlateCarrierComponent> Carrier(string id)
            {
                var uid = entities.SpawnEntity(id, map.GridCoords);
                return (uid, entities.GetComponent<ForgePlateCarrierComponent>(uid));
            }

            Entity<ForgeArmorPlateComponent> Plate(string id)
            {
                var uid = entities.SpawnEntity(id, map.GridCoords);
                return (uid, entities.GetComponent<ForgeArmorPlateComponent>(uid));
            }

            var light = Carrier(LightSuit);
            var medium = Carrier(MediumSuit);
            var heavy = Carrier(HeavySuit);
            var helmet = Carrier("ClothingHeadHelmetBasic");

            Assert.Multiple(() =>
            {
                Assert.That(plates.InsertBlocker(light, Plate("ForgeArmorPlateSteelChestLightT1"), ForgePlateZone.Chest), Is.Null);
                Assert.That(plates.InsertBlocker(light, Plate(ChestPlate), ForgePlateZone.Chest),
                    Is.EqualTo("forge-plate-popup-too-heavy"), "a light suit carries light plates only.");
                Assert.That(plates.InsertBlocker(light, Plate("ForgeArmorPlateSteelLimbLightT1"), ForgePlateZone.Arms),
                    Is.EqualTo("forge-plate-popup-no-zone"), "a light suit leaves the limbs open.");
                Assert.That(plates.InsertBlocker(medium, Plate(ChestPlate), ForgePlateZone.Chest), Is.Null);
                Assert.That(plates.InsertBlocker(medium, Plate("ForgeArmorPlateSteelChestHeavyT1"), ForgePlateZone.Chest),
                    Is.EqualTo("forge-plate-popup-too-heavy"));
                Assert.That(plates.InsertBlocker(heavy, Plate("ForgeArmorPlateSteelChestHeavyT1"), ForgePlateZone.Chest), Is.Null);
                Assert.That(plates.InsertBlocker(heavy, Plate(ChestPlate), ForgePlateZone.Arms),
                    Is.EqualTo("forge-plate-popup-wrong-size"), "a chest plate does not fit a limb slot.");
                Assert.That(plates.InsertBlocker(helmet, Plate("ForgeArmorPlateSteelHeadHeavyT1"), ForgePlateZone.Head), Is.Null);
                Assert.That(plates.InsertBlocker(helmet, Plate(ChestPlate), ForgePlateZone.Head),
                    Is.EqualTo("forge-plate-popup-wrong-size"), "a chest plate does not fit a helmet.");
            });
        });
    }

    /// <summary>The formula on its own: the plate's hold, round multiplier, material, overflow, bypass and Structural.</summary>
    [Test]
    public async Task FormulaTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var plates = entities.System<ForgeArmorPlateSystem>();

        await Server.WaitAssertion(() =>
        {
            var plateUid = entities.SpawnEntity(ChestPlate, map.GridCoords);
            var plate = (plateUid, entities.GetComponent<ForgeArmorPlateComponent>(plateUid));
            var ceramicUid = entities.SpawnEntity("ForgeArmorPlateCeramicChestNormalT1", map.GridCoords);
            var ceramic = (ceramicUid, entities.GetComponent<ForgeArmorPlateComponent>(ceramicUid));

            // 30 Piercing on a normal plate: it wears by all 30 and stops 80%.
            var held = plates.Resolve(plate, Spec("Piercing", 30), 0f, null);
            // The same hit against a plate with 5 left: it stops 80% of a sixth.
            plate.Item2.Durability = 5f;
            var overflow = plates.Resolve(plate, Spec("Piercing", 30), 0f, null);
            plate.Item2.Durability = plate.Item2.MaxDurability;
            // AP 0.4 wears the plate x1.4; a laser wears ceramic x1.5.
            var piercing = plates.Resolve(plate, Spec("Piercing", 30), 0.4f, null);
            var laser = plates.Resolve(ceramic, Spec("Heat", 30), 0f, null);
            // A bypassing round: 25% straight to the body, the plate is asked for the rest.
            var apRound = entities.SpawnEntity("Bullet357_magnumAP", map.GridCoords);
            var ap = plates.Resolve(plate, Spec("Piercing", 40), 0f, apRound);

            // An anti-materiel round: 25% bypasses, and (60 + 50 + 450 / 4) x 2 = 445 breaks a 225 plate at once.
            var antiMateriel = plates.Resolve(plate, Spec("Piercing", 80), 1f, entities.SpawnEntity("Bullet145x114mm", map.GridCoords));

            Assert.Multiple(() =>
            {
                Assert.That(held.PlateDamage, Is.EqualTo(30f).Within(0.01f));
                Assert.That(held.Body.DamageDict["Piercing"].Float(), Is.EqualTo(6f).Within(0.05f));
                Assert.That(held.Held, Is.EqualTo(24f).Within(0.01f));

                Assert.That(plates.StructuralWear(500f), Is.EqualTo(162.5f).Within(0.01f));
                Assert.That(antiMateriel.PlateDamage, Is.EqualTo(225f).Within(0.01f));
                Assert.That(antiMateriel.Body.DamageDict["Piercing"].Float(), Is.EqualTo(80f - 60f * 0.8f * 225f / 445f).Within(0.05f));

                Assert.That(overflow.PlateDamage, Is.EqualTo(5f).Within(0.01f));
                Assert.That(overflow.Body.DamageDict["Piercing"].Float(), Is.EqualTo(26f).Within(0.05f));

                Assert.That(piercing.PlateDamage, Is.EqualTo(30f * 1.4f).Within(0.01f));
                Assert.That(laser.PlateDamage, Is.EqualTo(30f * 1.5f).Within(0.01f));

                Assert.That(ap.Body.DamageDict["Piercing"].Float(), Is.EqualTo(16f).Within(0.05f));
                Assert.That(ap.PlateDamage, Is.EqualTo(30f).Within(0.01f));
            });
        });
    }

    /// <summary>A real round: the plate wears by all of it and stops 80%, the suit cuts the rest, the wearer loses stamina.</summary>
    [Test]
    public async Task PlateHoldsARoundTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var aim = entities.System<WolfmedAimScatterSystem>();

        await Server.WaitAssertion(() =>
        {
            aim.ForcedRoll = 0f;
            var naked = Target(entities, map.GridCoords, 0);
            var bare = Target(entities, map.GridCoords, 2);
            ForgeArmorTtkBenchTest.Dress(entities, bare, MediumSuit, []);
            var plated = Target(entities, map.GridCoords, 4);
            ForgeArmorTtkBenchTest.Dress(entities, plated, MediumSuit, [(ForgePlateZone.Chest, ChestPlate)]);

            Fire(entities, map.GridCoords, naked, Round);
            Fire(entities, map.GridCoords, bare, Round);
            Fire(entities, map.GridCoords, plated, Round);
            aim.ForcedRoll = null;

            var plate = PlateOf(entities, plated);
            Assert.Multiple(() =>
            {
                Assert.That(Damage(entities, naked, "Piercing"), Is.GreaterThan(FixedPoint2.Zero));
                Assert.That(Damage(entities, bare, "Piercing").Float(),
                    Is.EqualTo(Damage(entities, naked, "Piercing").Float() * MathF.Pow(0.55f, 0.95f)).Within(0.1f),
                    "without a plate the suit's own armour takes the round.");
                Assert.That(Damage(entities, plated, "Piercing").Float(),
                    Is.EqualTo(Damage(entities, bare, "Piercing").Float() * 0.2f).Within(0.1f),
                    "an intact normal plate lets a fifth through to the suit.");
                Assert.That(plate.MaxDurability - plate.Durability, Is.EqualTo(21f * 1.05f).Within(0.01f));
                Assert.That(entities.GetComponent<StaminaComponent>(plated).StaminaDamage, Is.GreaterThan(0f),
                    "the plate's hold costs the wearer stamina.");
            });
        });
    }

    /// <summary>A plate that runs out breaks, and the rest of the hit reaches the body.</summary>
    [Test]
    public async Task PlateBreaksAndOverflowsTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var aim = entities.System<WolfmedAimScatterSystem>();
        EntityUid plated = default;
        EntityUid plateUid = default;

        await Server.WaitAssertion(() =>
        {
            aim.ForcedRoll = 0f;
            plated = Target(entities, map.GridCoords, 0);
            ForgeArmorTtkBenchTest.Dress(entities, plated, MediumSuit, [(ForgePlateZone.Chest, ChestPlate)]);
            var plate = PlateOf(entities, plated);
            plateUid = plate.Owner;
            plate.Durability = 1f;

            Fire(entities, map.GridCoords, plated, Round);
            aim.ForcedRoll = null;

            Assert.That(Damage(entities, plated, "Piercing"), Is.GreaterThan(FixedPoint2.Zero),
                "what the plate could not hold reaches the body.");
        });

        await Server.WaitRunTicks(2);
        await Server.WaitAssertion(() =>
            Assert.That(entities.Deleted(plateUid), "a plate at zero durability is destroyed."));
    }

    /// <summary>With the plate model off, suit coefficients armour the body again and plates are not worn.</summary>
    [Test]
    public async Task ModelOffRestoresSuitArmourTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var config = Server.ResolveDependency<IConfigurationManager>();
        var aim = entities.System<WolfmedAimScatterSystem>();

        await Server.WaitPost(() => config.SetCVar(ForgeCCVars.ArmorPlateModel, false));
        try
        {
            await Server.WaitAssertion(() =>
            {
                aim.ForcedRoll = 0f;
                var naked = Target(entities, map.GridCoords, 0);
                var plated = Target(entities, map.GridCoords, 2);
                ForgeArmorTtkBenchTest.Dress(entities, plated, MediumSuit, [(ForgePlateZone.Chest, ChestPlate)]);

                Fire(entities, map.GridCoords, naked, Round);
                Fire(entities, map.GridCoords, plated, Round);
                aim.ForcedRoll = null;

                var plate = PlateOf(entities, plated);
                Assert.Multiple(() =>
                {
                    Assert.That(plate.Durability, Is.EqualTo(plate.MaxDurability), "the plate is not worn.");
                    Assert.That(Damage(entities, plated, "Piercing"), Is.LessThan(Damage(entities, naked, "Piercing")),
                        "the suit's coefficient armours the body.");
                });
            });
        }
        finally
        {
            await Server.WaitPost(() =>
            {
                config.SetCVar(ForgeCCVars.ArmorPlateModel, true);
                aim.ForcedRoll = null;
            });
        }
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
        Assert.That(entities.System<Content.Shared.Inventory.InventorySystem>()
            .TryGetSlotEntity(wearer, "outerClothing", out var suit), Is.True);
        var carrier = entities.GetComponent<ForgePlateCarrierComponent>(suit!.Value);
        Assert.That(plates.TryGetPlate((suit.Value, carrier), ForgePlateZone.Chest, out var plate), Is.True);
        return plate.Comp;
    }

    private static FixedPoint2 Damage(IEntityManager entities, EntityUid body, string type) =>
        entities.GetComponent<DamageableComponent>(body).Damage.DamageDict.GetValueOrDefault(type);

    private static DamageSpecifier Spec(string type, float amount)
    {
        var spec = new DamageSpecifier();
        spec.DamageDict[type] = FixedPoint2.New(amount);
        return spec;
    }
}
