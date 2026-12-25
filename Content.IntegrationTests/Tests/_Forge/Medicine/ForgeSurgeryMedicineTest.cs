#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Server._WF.Wolfmed.Life;
using Content.Shared._Forge.Medicine;
using Content.Shared._Onyx.Body.Systems;
using Content.Shared._Onyx.Wounds;
using Content.Shared._WF.Wolfmed.Body;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Buckle;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.EntityEffects;
using Content.Shared.FixedPoint;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Medicine;

/// <summary>The five surgical reagents, driven on a real body from their own prototypes.</summary>
[TestFixture]
[TestOf(typeof(ForgeMedicineSystem))]
public sealed class ForgeSurgeryMedicineTest : GameTest
{
    [Test]
    public async Task RegenerinClosesOnlySmallWoundsTest()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var wounds = SEntMan.System<WoundSystem>();
            var body = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            var small = wounds.CreateOrMergeWound(Part(body, BodyPartType.Arm), "WFWolfmedGunshotWound", 3)!.Value;
            var large = wounds.CreateOrMergeWound(Part(body, BodyPartType.Leg), "WFWolfmedGunshotWound", 40)!.Value;

            Metabolise(body, "ForgeRegenerin", 12);
            Assert.Multiple(() =>
            {
                Assert.That(SEntMan.TryGetComponent(small, out WoundComponent? closed) && closed.State != WoundState.Healed,
                    Is.False, "12 ticks of 0.25 close a wound of 3.");
                Assert.That(SEntMan.GetComponent<WoundComponent>(large).Severity, Is.EqualTo(FixedPoint2.New(40)));
            });
        });
    }

    [Test]
    public async Task CoagulinHoldsAndLetsGoTest()
    {
        var map = await Pair.CreateTestMap();
        EntityUid body = default;
        await Server.WaitAssertion(() =>
        {
            var life = SEntMan.System<WolfmedLifeSystem>();
            body = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            SEntMan.System<WoundSystem>().CreateOrMergeWound(Part(body, BodyPartType.Torso), "InternalBleedingWound", 20);
            Assert.That(life.GetBleedRate(body), Is.GreaterThan(0f));

            // A unit a tick: ten units hold for five minutes, and no dose holds for more than ten.
            Metabolise(body, "ForgeCoagulin", 10);
            var hold = SEntMan.GetComponent<ForgeInternalBleedHoldComponent>(body);
            Assert.That((hold.Until - SGameTiming.CurTime).TotalSeconds, Is.EqualTo(300).Within(1));
            Metabolise(body, "ForgeCoagulin", 15);
            Assert.That((hold.Until - SGameTiming.CurTime).TotalSeconds, Is.EqualTo(600).Within(1));
            Assert.That(life.GetBleedRate(body), Is.Zero);
            Assert.That(life.GetInternalBleedRate(body), Is.GreaterThan(0f), "the wound itself is not cured.");
            hold.Until = SGameTiming.CurTime + System.TimeSpan.FromSeconds(1);
        });
        await RunSeconds(2);
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.System<WolfmedLifeSystem>().GetBleedRate(body), Is.GreaterThan(0f), "the bleed comes back."));
    }

    [Test]
    public async Task OrganostatStopsAtHalfTest()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var health = SEntMan.System<OrganHealthSystem>();
            var body = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            var organs = SEntMan.System<SharedBodySystem>().GetBodyOrgans(body).ToArray();
            var liver = Organ(organs, "liver");
            var brain = Organ(organs, "brain");
            health.SetHealth(liver, 5);
            health.SetHealth(brain, 5);

            Metabolise(body, "ForgeOrganostat", 10);
            Assert.That(liver.Comp.Health.Float(), Is.EqualTo(6f).Within(0.01f));
            Metabolise(body, "ForgeOrganostat", 500);
            Assert.Multiple(() =>
            {
                Assert.That(liver.Comp.Health, Is.EqualTo(liver.Comp.MaxHealth * 0.5f));
                Assert.That(brain.Comp.Health, Is.EqualTo(FixedPoint2.New(5)), "the brain is the surgeon's.");
            });
        });
    }

    [Test]
    public async Task CerebrinFadesAConcussionTest()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var body = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            var wound = SEntMan.System<WoundSystem>()
                .CreateOrMergeWound(Part(body, BodyPartType.Head), "WFWolfmedConcussionWound", 20)!.Value;
            Metabolise(body, "ForgeCerebrin", 40);
            Assert.That(SEntMan.GetComponent<WoundComponent>(wound).Severity, Is.LessThan(FixedPoint2.New(16)));
        });
    }

    [Test]
    public async Task StabilizerWorksOnlyOnTheTableTest()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var medicine = SEntMan.System<ForgeMedicineSystem>();
            var body = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            Metabolise(body, "ForgeSurgicalStabilizer", 1);
            Assert.That(medicine.GetSurgerySpeed(body), Is.EqualTo(1f));
            Assert.That(medicine.GetSurgerySpeed(body, true), Is.EqualTo(1.5f));

            var table = SEntMan.SpawnEntity("OperatingTable", map.GridCoords);
            Assert.That(SEntMan.System<SharedBuckleSystem>().TryBuckle(body, body, table), Is.True);
            Assert.That(medicine.GetSurgerySpeed(body), Is.EqualTo(1.5f));

            var pain = new ModifyPainGainEvent(1f);
            SEntMan.EventBus.RaiseLocalEvent(body, ref pain);
            Assert.That(pain.Multiplier, Is.LessThanOrEqualTo(0.4f).Within(0.001f));
        });
    }

    private EntityUid Part(EntityUid body, BodyPartType type) =>
        SEntMan.System<SharedBodySystem>().GetBodyChildren(body).First(part => part.Component.PartType == type).Id;

    private Entity<WolfmedOrganComponent> Organ(IEnumerable<(EntityUid Id, OrganComponent Component)> organs, string slot)
    {
        var id = organs.First(organ => organ.Component.SlotId == slot).Id;
        return (id, SEntMan.GetComponent<WolfmedOrganComponent>(id));
    }

    /// <summary>Runs the reagent's own effect, the first of its list, for a number of full metabolism ticks.</summary>
    private void Metabolise(EntityUid body, string reagent, int ticks)
    {
        var effect = SProtoMan.Index<ReagentPrototype>(reagent).Metabolisms!["Medicine"].Effects.First();
        for (var tick = 0; tick < ticks; tick++)
            effect.Effect(new EntityEffectReagentArgs(body, SEntMan, null, null, FixedPoint2.New(1), null, null, FixedPoint2.New(1)));
    }
}
