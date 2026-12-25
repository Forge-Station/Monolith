#nullable enable
using System.Collections.Generic;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared._Mono.PersonalShield;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Content.Shared.Item.ItemToggle;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.ArmorPlates;

/// <summary>
/// A suit guards the head only with its helmet on, a reflex helmet goes up in time for the hit, and a personal shield
/// stops rounds until an anti-materiel one comes.
/// </summary>
[TestFixture]
[TestOf(typeof(ForgeSuitCoverageSystem))]
public sealed class ForgeSuitCoverageTest : GameTest
{
    [Test]
    public async Task HeadNeedsTheHelmetTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var toggleable = entities.System<ToggleableClothingSystem>();

        await Server.WaitAssertion(() =>
        {
            var naked = entities.SpawnEntity("MobHuman", map.GridCoords);
            var (open, _) = Dressed(entities, map, "ClothingOuterHardsuitSecurity");
            var (closed, suit) = Dressed(entities, map, "ClothingOuterHardsuitSecurity");
            Assert.That(toggleable.TryRaiseHelmet(closed, suit), Is.True);

            var bare = Hit(entities, naked, TargetBodyPart.Head);
            Assert.Multiple(() =>
            {
                Assert.That(Hit(entities, open, TargetBodyPart.Head), Is.EqualTo(bare).Within(0.05f), "a stowed helmet guards nothing.");
                Assert.That(Hit(entities, closed, TargetBodyPart.Head), Is.LessThan(bare * 0.7f), "the helmet brings the suit's armour.");
                Assert.That(Hit(entities, open, TargetBodyPart.Torso), Is.LessThan(bare), "the torso is guarded either way.");
            });
        });
    }

    [Test]
    public async Task ReflexHelmetCatchesTheHitTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var toggleable = entities.System<ToggleableClothingSystem>();

        await Server.WaitAssertion(() =>
        {
            var naked = entities.SpawnEntity("MobHuman", map.GridCoords);
            var (wearer, suit) = Dressed(entities, map, "ClothingOuterHardsuitTSFMCHeavyJuggernaut");
            var bare = Hit(entities, naked, TargetBodyPart.Head);
            Hit(entities, wearer, TargetBodyPart.Torso);
            Assert.That(toggleable.TryGetHeadPiece(suit, out var worn) && !worn, Is.True, "a hit to the torso leaves the helmet alone.");

            var dealt = Hit(entities, wearer, TargetBodyPart.Head);
            Assert.That(toggleable.TryGetHeadPiece(suit, out worn) && worn, Is.True, "the helmet did not go up.");
            Assert.That(dealt, Is.LessThan(bare * 0.5f), "the helmet came too late for the hit.");
        });
    }

    [Test]
    public async Task ShieldStopsRoundsTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        EntityUid wearer = default;
        EntityUid suit = default;

        await Server.WaitAssertion(() =>
        {
            (wearer, suit) = Dressed(entities, map, "ClothingOuterHardsuitTSFMCEnergyShield");
            Assert.That(entities.System<ItemToggleSystem>().TryActivate(suit, wearer, predicted: false), Is.True);
        });
        await RunSeconds(3);
        await Server.WaitAssertion(() =>
        {
            var shield = entities.GetComponent<PersonalShieldComponent>(suit);
            Assert.That(shield.IsUp, Is.True);
            var charge = shield.Runtime.Charge;
            Assert.That(Hit(entities, wearer, TargetBodyPart.Torso), Is.Zero, "the round went through the shield.");
            Assert.That(shield.Runtime.Charge, Is.LessThan(charge));
            Assert.That(Hit(entities, wearer, TargetBodyPart.Torso, 1f), Is.GreaterThan(0f), "an anti-materiel round pierces the shield.");
        });
    }

    private static (EntityUid Wearer, EntityUid Suit) Dressed(IEntityManager entities, TestMapData map, string id)
    {
        var wearer = entities.SpawnEntity("MobHuman", map.GridCoords);
        var suit = entities.SpawnEntity(id, map.GridCoords);
        Assert.That(entities.System<InventorySystem>().TryEquip(wearer, suit, "outerClothing", silent: true, force: true), Is.True);
        return (wearer, suit);
    }

    /// <summary>Deals 40 Piercing to a part and returns what landed.</summary>
    private static float Hit(IEntityManager entities, EntityUid body, TargetBodyPart part, float penetration = 0f)
    {
        var damage = new DamageSpecifier();
        damage.DamageDict["Piercing"] = FixedPoint2.New(40);
        var dealt = entities.System<DamageableSystem>()
            .TryChangeDamage(body, damage, origin: body, armorPenetration: penetration, targetPart: part);
        return dealt?.DamageDict.GetValueOrDefault("Piercing").Float() ?? 0f;
    }
}
