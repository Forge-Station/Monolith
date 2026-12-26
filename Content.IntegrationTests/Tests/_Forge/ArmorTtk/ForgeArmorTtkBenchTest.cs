#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Server._WF.Wolfmed.Consciousness;
using Content.Server._WF.Wolfmed.Life;
using Content.Server.Projectiles;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._WF.Wolfmed.Consciousness;
using Content.Shared._WF.Wolfmed.Targeting;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Systems;
using Content.Shared.Projectiles;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;

namespace Content.IntegrationTests.Tests._Forge.ArmorTtk;

/// <summary>
/// TTK bench for the armour rework: fires real rounds through <see cref="ProjectileSystem.ProjectileCollide"/> at a
/// fresh human in each armour setup, aimed at the torso, until the target goes down, and reports the minimum, median
/// and maximum hits over several trials. Every hit takes the full live path: deflection, Wolfmed aim scatter and
/// routing, Mono plates, suit armour.
/// </summary>
/// <remarks>
/// The full matrix is <see cref="ExplicitAttribute"/>: run it on demand with
/// <c>-- "NUnit.Where=test =~ 'ForgeArmorTtkBench'"</c> and read the tables in the test output.
/// It only measures; the smoke test is what guards the bench itself in CI.
/// </remarks>
[TestFixture]
public sealed class ForgeArmorTtkBenchTest : GameTest
{
    /// <summary>Hits after which a trial gives up and counts as not downed.</summary>
    private const int MaxHits = 150;

    /// <summary>Game time between hits, ticked through the Wolfmed life loop so bleeding and pain move between shots.</summary>
    private const float ShotInterval = 0.5f;

    private const int Trials = 10;

    /// <summary>The gun every round is fired from, so aim scatter depends on the round alone.</summary>
    private const string Gun = "WeaponPistolMk58";

    private static readonly string[] Rounds =
    [
        "Bullet9x19mmFMJ",
        "Bullet45_ACPFMJ",
        "Bullet57x28mmFMJ",
        "Bullet357_magnumFMJ",
        "Bullet556x45mmFMJ",
        "Bullet762x39mmFMJ",
        "Bullet762x51mmFMJ",
        "Bullet8x65mmSKR",
        "Bullet556x45mmHP",
        "Bullet556x45mmRIP",
        "Bullet9x19mmPlasteelAP",
        "Bullet556x45mmPlasteelAP",
        "Bullet762x51mmPlasteelAP",
        "Bullet357_magnumAP",
        "Pellet12_gaugeSlug",
        "Bullet127x99mm",
        "ForgeBulletLaserLow",
        "ForgeBulletLaserHeavy",
    ];

    private const string LightSuit = "ClothingOuterArmorBasic"; // no slowdown: light
    private const string MediumSuit = "ClothingOuterHardsuitSecurity"; // -15%: medium
    private const string HeavySuit = "ClothingOuterHardsuitViperGroupJuggernaut"; // -32.5%: heavy

    /// <summary>A label, the outer suit (null for none), and the plates put into its zone slots.</summary>
    private static readonly (string Name, string? Suit, (ForgePlateZone Zone, string Plate)[] Plates)[] Setups =
    [
        ("none", null, []),
        ("light", LightSuit, []),
        ("light+plate", LightSuit, [(ForgePlateZone.Chest, "ForgeArmorPlateSteelChestLightT1")]),
        ("medium", MediumSuit, []),
        ("medium+plates", MediumSuit, Plates("Steel", "Normal")),
        ("medium+ceramic", MediumSuit, Plates("Ceramic", "Normal")),
        ("heavy", HeavySuit, []),
        ("heavy+plates", HeavySuit, Plates("Steel", "Heavy")),
    ];

    /// <summary>T1 plates of one material and kind on the chest, arms and legs.</summary>
    private static (ForgePlateZone, string)[] Plates(string material, string kind) =>
    [
        (ForgePlateZone.Chest, $"ForgeArmorPlate{material}Chest{kind}T1"),
        (ForgePlateZone.Arms, $"ForgeArmorPlate{material}Limb{kind}T1"),
        (ForgePlateZone.Legs, $"ForgeArmorPlate{material}Limb{kind}T1"),
    ];

    /// <summary>One trial: hits until downed and until unconscious or dead, null when it never happened.</summary>
    private readonly record struct Trial(int? Downed, int? Out);

    /// <summary>The whole matrix, once with live aim scatter and once with every round landing where aimed.</summary>
    [Test, Explicit("Measurement, not a check: run on demand.")]
    [TestCase(true)]
    [TestCase(false)]
    public async Task ForgeArmorTtkBenchTest_Matrix(bool scatter)
    {
        var results = await Measure(Rounds, Setups, Trials, scatter);
        TestContext.Out.WriteLine(Report(results, scatter));
    }

    /// <summary>Guards the bench: a pistol round through the live path downs a naked human in a sane number of hits.</summary>
    [Test]
    public async Task ForgeArmorTtkBenchTest_Smoke()
    {
        var results = await Measure(["Bullet9x19mmFMJ"], [("none", null, [])], 1, scatter: false);
        var trial = results[("Bullet9x19mmFMJ", "none")].Single();

        Assert.That(trial.Out, Is.Not.Null, $"9x19 FMJ never put a naked human under in {MaxHits} hits.");
        Assert.That(trial.Out, Is.InRange(2, 40));
    }

    private async Task<Dictionary<(string Round, string Setup), List<Trial>>> Measure(
        IReadOnlyList<string> rounds,
        IReadOnlyList<(string Name, string? Suit, (ForgePlateZone Zone, string Plate)[] Plates)> setups,
        int trials,
        bool scatter)
    {
        await Server.WaitIdleAsync();
        var entities = Server.EntMan;
        var map = await Pair.CreateTestMap();
        var results = new Dictionary<(string, string), List<Trial>>();

        var aim = entities.System<WolfmedAimScatterSystem>();
        await Server.WaitPost(() => aim.ForcedRoll = scatter ? null : 0f);

        try
        {
            foreach (var round in rounds)
            {
                foreach (var setup in setups)
                {
                    var list = new List<Trial>(trials);
                    for (var i = 0; i < trials; i++)
                    {
                        Trial trial = default;
                        await Server.WaitPost(() => trial = RunTrial(entities, map.GridCoords, round, setup.Suit, setup.Plates));
                        list.Add(trial);
                    }

                    results[(round, setup.Name)] = list;
                }
            }
        }
        finally
        {
            await Server.WaitPost(() => aim.ForcedRoll = null);
        }

        return results;
    }

    private static Trial RunTrial(IEntityManager entities, EntityCoordinates coords, string round, string? suit,
        (ForgePlateZone Zone, string Plate)[] plates)
    {
        var projectiles = entities.System<ProjectileSystem>();
        var life = entities.System<WolfmedLifeSystem>();
        var consciousness = entities.System<WolfmedConsciousnessSystem>();
        var mobState = entities.System<MobStateSystem>();

        var shooter = entities.SpawnEntity("MobHuman", coords);
        entities.GetComponent<TargetingComponent>(shooter).Target = TargetBodyPart.Torso;
        var gun = entities.SpawnEntity(Gun, coords);
        var target = entities.SpawnEntity("MobHuman", coords.Offset(new Vector2(5, 0)));
        var spawned = new List<EntityUid> { shooter, gun, target };

        if (suit != null)
            Dress(entities, target, suit, plates);

        int? downed = null;
        int? @out = null;
        try
        {
            for (var hit = 1; hit <= MaxHits; hit++)
            {
                var bullet = entities.SpawnEntity(round, coords.Offset(new Vector2(4, 0)));
                var projectile = entities.GetComponent<ProjectileComponent>(bullet);
                projectile.Weapon = gun;
                projectiles.SetShooter(bullet, projectile, shooter);
                projectiles.ProjectileCollide((bullet, projectile, entities.GetComponent<PhysicsComponent>(bullet)), target);
                if (!entities.Deleted(bullet))
                    entities.DeleteEntity(bullet);

                if (entities.Deleted(target))
                {
                    downed ??= hit;
                    @out = hit;
                    break;
                }

                life.Tick(target, ShotInterval);
                consciousness.Refresh(target);

                var state = entities.GetComponent<WolfmedConsciousnessComponent>(target).State;
                if (state != WolfmedConsciousness.Up)
                    downed ??= hit;

                if (state == WolfmedConsciousness.Unconscious || mobState.IsDead(target))
                {
                    @out = hit;
                    break;
                }
            }
        }
        finally
        {
            foreach (var uid in spawned)
            {
                if (!entities.Deleted(uid))
                    entities.DeleteEntity(uid);
            }
        }

        return new Trial(downed, @out);
    }

    /// <summary>Puts the plates into the suit's zone slots, then the suit on the target.</summary>
    public static void Dress(IEntityManager entities, EntityUid target, string suit, (ForgePlateZone Zone, string Plate)[] plates)
    {
        var coords = entities.GetComponent<TransformComponent>(target).Coordinates;
        var item = entities.SpawnEntity(suit, coords);
        var plateSystem = entities.System<ForgeArmorPlateSystem>();
        var carrier = entities.GetComponent<ForgePlateCarrierComponent>(item);

        foreach (var (zone, plate) in plates)
        {
            var plateUid = entities.SpawnEntity(plate, coords);
            var plateComp = entities.GetComponent<ForgeArmorPlateComponent>(plateUid);
            Assert.That(plateSystem.InsertBlocker((item, carrier), (plateUid, plateComp), zone), Is.Null,
                $"{plate} does not fit the {zone} slot of {suit}.");
            var slot = entities.System<SharedContainerSystem>().GetContainer(item, ForgeArmorPlateSystem.ContainerId(zone));
            Assert.That(entities.System<SharedContainerSystem>().Insert(plateUid, slot), $"{plate} did not go into {suit}.");
        }

        Assert.That(entities.System<InventorySystem>().TryEquip(target, item, "outerClothing", silent: true, force: true),
            $"could not put {suit} on the target.");
    }

    private static string Report(Dictionary<(string Round, string Setup), List<Trial>> results, bool scatter)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"TTK bench, aim scatter {(scatter ? "on" : "off")}, {Trials} trials, aimed at the torso, " +
                      "Forge plates T1, " +
                      $"{ShotInterval}s between hits, cap {MaxHits}.");
        sb.AppendLine("Cell: hits to unconscious or dead, min / median / max; (d N) median hits to downed; '-' never.");
        sb.AppendLine();

        var setups = Setups.Select(s => s.Name).ToArray();
        sb.Append("| Round |");
        foreach (var setup in setups)
            sb.Append($" {setup} |");
        sb.AppendLine();
        sb.Append("|---|");
        foreach (var _ in setups)
            sb.Append("---|");
        sb.AppendLine();

        foreach (var round in Rounds)
        {
            sb.Append($"| {round} |");
            foreach (var setup in setups)
            {
                if (!results.TryGetValue((round, setup), out var trials))
                {
                    sb.Append(" |");
                    continue;
                }

                var outs = trials.Select(t => t.Out ?? MaxHits + 1).OrderBy(n => n).ToList();
                var downs = trials.Select(t => t.Downed ?? MaxHits + 1).OrderBy(n => n).ToList();
                sb.Append($" {Format(outs[0])} / {Format(Median(outs))} / {Format(outs[^1])} (d {Format(Median(downs))}) |");
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static int Median(List<int> sorted) => sorted[sorted.Count / 2];

    private static string Format(int hits) => hits > MaxHits ? "-" : hits.ToString();
}
