#nullable enable
using System.Linq;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Forge.Wolfmed;
using Content.Server._WF.Wolfmed.Consciousness;
using Content.Shared._Forge.CCVars;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._WF.Wolfmed.CCVar;
using Content.Shared._WF.Wolfmed.Consciousness;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.FixedPoint;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Wolfmed;

/// <summary>Torso and head damage past the trauma lines downs, then knocks out; limbs never do.</summary>
[TestFixture]
[TestOf(typeof(ForgeTraumaticShockSystem))]
public sealed class ForgeTraumaticShockTest : GameTest
{
    [Test]
    public async Task TorsoDamageDownsThenKnocksOutTest()
    {
        await OverrideCVar(Side.Server, WolfmedCVars.Consciousness, true);
        await OverrideCVar(Side.Server, ForgeCCVars.TraumaDown, 60f);
        await OverrideCVar(Side.Server, ForgeCCVars.TraumaOut, 100f);

        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var consciousness = entities.System<WolfmedConsciousnessSystem>();
        var trauma = entities.System<ForgeTraumaticShockSystem>();

        await Server.WaitAssertion(() =>
        {
            var body = entities.SpawnEntity("MobHuman", map.GridCoords);
            var limb = entities.SpawnEntity("MobHuman", map.GridCoords);
            var torso = entities.System<SharedBodySystem>().GetBodyChildren(body)
                .First(p => p.Component.PartType == BodyPartType.Torso).Id;
            var damageable = entities.System<DamageableSystem>();

            void SetTorso(float amount)
            {
                var spec = new DamageSpecifier();
                spec.DamageDict["Piercing"] = FixedPoint2.New(amount);
                damageable.SetDamage(torso, entities.GetComponent<DamageableComponent>(torso), spec);
                consciousness.Refresh(body);
            }

            WolfmedConsciousnessComponent State(Robust.Shared.GameObjects.EntityUid uid) =>
                entities.GetComponent<WolfmedConsciousnessComponent>(uid);

            SetTorso(65f);
            Assert.That(trauma.GetTrauma(body), Is.EqualTo(65f).Within(0.01f));
            Assert.Multiple(() =>
            {
                Assert.That(State(body).State, Is.EqualTo(WolfmedConsciousness.Downed));
                Assert.That(State(body).Cause, Is.EqualTo(WolfmedCause.TraumaticShock));
            });

            SetTorso(105f);
            Assert.Multiple(() =>
            {
                Assert.That(State(body).State, Is.EqualTo(WolfmedConsciousness.Unconscious));
                Assert.That(State(body).Cause, Is.EqualTo(WolfmedCause.TraumaticShock));
            });

            SetTorso(0f);
            Assert.That(State(body).Cause, Is.Not.EqualTo(WolfmedCause.TraumaticShock), "treating the torso does not lift it.");

            // An arm full of holes never counts.
            var arm = entities.System<SharedBodySystem>().GetBodyChildren(limb)
                .First(p => p.Component.PartType == BodyPartType.Arm).Id;
            var spec = new DamageSpecifier();
            spec.DamageDict["Piercing"] = FixedPoint2.New(150);
            damageable.SetDamage(arm, entities.GetComponent<DamageableComponent>(arm), spec);
            consciousness.Refresh(limb);
            Assert.That(trauma.GetTrauma(limb), Is.Zero);
            Assert.That(State(limb).Cause, Is.Not.EqualTo(WolfmedCause.TraumaticShock));
        });
    }
}
