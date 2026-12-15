using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests._WF.Wolfmed.Scenarios;
using Content.Server._WF.Wolfmed.Life;
using Content.Server._WF.Wolfmed.Consciousness;
using Content.Shared._Forge.CCVars;
using Content.Shared._WF.Wolfmed.CCVar;
using Content.Shared._WF.Wolfmed.Consciousness;
using Content.Shared.Damage;
using NUnit.Framework;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Wolfmed;

/// <summary>
/// Forge's radiation fixes: the failing marrow bleeds faster the higher the dose, and a heavy dose knocks the
/// patient out instead of only putting them down.
/// </summary>
[TestOf(typeof(WolfmedRadiationSystem))]
public sealed class ForgeRadiationTest : GameTest
{
    [Test]
    public async Task MarrowLossScalesAndHeavyDoseKnocksOutTest()
    {
        await OverrideCVar(Side.Server, WolfmedCVars.Consciousness, true);
        await OverrideCVar(Side.Server, WolfmedCVars.ConsciousnessHysteresis, 0.1f);
        await OverrideCVar(Side.Server, WolfmedCVars.RadiationMarrowBleed, 100f);
        await OverrideCVar(Side.Server, WolfmedCVars.RadiationMarrowRate, 0.1f);
        await OverrideCVar(Side.Server, WolfmedCVars.ConsciousnessRadiationDown, 80f);
        await OverrideCVar(Side.Server, ForgeCCVars.RadiationLossScales, true);
        await OverrideCVar(Side.Server, ForgeCCVars.RadiationOut, 300f);

        var map = await Pair.CreateTestMap();
        var s = new WolfmedScenario(SEntMan);
        var radiation = SEntMan.System<WolfmedRadiationSystem>();
        var damageable = SEntMan.System<DamageableSystem>();
        EntityUid failing = default, heavy = default;

        await Server.WaitPost(() =>
        {
            s.SetAir(map.MapUid, true);
            s.KeepGrid(map.Grid);
            failing = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            heavy = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
        });
        await RunSeconds(3);

        await Server.WaitAssertion(() =>
        {
            damageable.TryChangeDamage(failing, WolfmedScenario.Spec("Radiation", 100), ignoreResistances: true);
            damageable.TryChangeDamage(heavy, WolfmedScenario.Spec("Radiation", 400), ignoreResistances: true);
            s.Consciousness.Refresh(failing);
            s.Consciousness.Refresh(heavy);

            Assert.Multiple(() =>
            {
                Assert.That(radiation.GetMarrowLossRate(failing), Is.EqualTo(0.1f).Within(0.001f),
                    "at the bleed line the loss is the CVar rate.");
                Assert.That(radiation.GetMarrowLossRate(heavy), Is.EqualTo(0.4f).Within(0.01f),
                    "four times the line bleeds four times as fast.");
                Assert.That(s.State(failing), Is.EqualTo(WolfmedConsciousness.Downed));
                Assert.That(s.State(heavy), Is.EqualTo(WolfmedConsciousness.Unconscious),
                    "a dose past forge.wolfmed.rad_out did not knock the patient out.");
            });
        });

        await OverrideCVar(Side.Server, ForgeCCVars.RadiationLossScales, false);
        await Server.WaitAssertion(() =>
            Assert.That(radiation.GetMarrowLossRate(heavy), Is.EqualTo(0.1f).Within(0.001f),
                "with the scaling off the loss is flat again."));
    }

    /// <summary>
    /// A heavy dose clears faster past the toxic-coma line, and a toxic coma that lasts counts as dying: Succumb is
    /// offered.
    /// </summary>
    [Test]
    public async Task ToxinComaOffersSuccumbTest()
    {
        await OverrideCVar(Side.Server, WolfmedCVars.Consciousness, true);
        await OverrideCVar(Side.Server, WolfmedCVars.ToxinClearance, 0.1f);
        await OverrideCVar(Side.Server, WolfmedCVars.ConsciousnessToxinDown, 60f);
        await OverrideCVar(Side.Server, WolfmedCVars.ConsciousnessToxinOut, 120f);
        await OverrideCVar(Side.Server, ForgeCCVars.ToxinClearanceExcess, 10f);
        await OverrideCVar(Side.Server, ForgeCCVars.ToxinComaDyingSeconds, 2f);

        var map = await Pair.CreateTestMap();
        var s = new WolfmedScenario(SEntMan);
        var toxins = SEntMan.System<WolfmedToxinSystem>();
        var dying = SEntMan.System<WolfmedDyingActionsSystem>();
        EntityUid body = default;

        await Server.WaitPost(() =>
        {
            s.SetAir(map.MapUid, true);
            s.KeepGrid(map.Grid);
            body = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
        });
        await RunSeconds(2);

        await Server.WaitAssertion(() =>
        {
            SEntMan.System<DamageableSystem>().TryChangeDamage(body, WolfmedScenario.Spec("Poison", 400), ignoreResistances: true);
            s.Consciousness.Refresh(body);
            var load = toxins.GetLoad(body);
            Assert.That(toxins.GetClearanceRate(body), Is.EqualTo(0.1f * (1f + (load - 120f) / 10f)).Within(0.01f),
                "the excess past the coma line did not speed the liver up.");
            Assert.That(s.State(body), Is.EqualTo(WolfmedConsciousness.Unconscious));
            Assert.That(dying.IsDying(body), Is.False, "a fresh toxic coma is not dying yet.");
        });

        await RunSeconds(4);
        await Server.WaitAssertion(() =>
        {
            Assert.That(dying.IsDying(body), Is.True, "a lasting toxic coma does not count as dying.");
            Assert.That(SEntMan.HasComponent<WolfmedDyingActionsComponent>(body), Is.True, "Succumb was not offered.");
        });
    }
}
