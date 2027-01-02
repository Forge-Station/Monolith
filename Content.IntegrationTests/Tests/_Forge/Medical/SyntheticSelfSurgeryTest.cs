#nullable enable
using System.Linq;
using Content.IntegrationTests.Pair;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Server.Atmos.Components;
using Content.Server.Station.Systems;
using Content.Server.Temperature.Components;
using Content.Shared._Onyx.Wounds;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._WG.Biotype;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Preferences;
using Content.Shared.Standing;
using Content.Shared.Verbs;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests._Forge.Medical;

/// <summary>Machines may operate on themselves; flesh may not while surgery.can_operate_on_self is off.</summary>
[TestFixture]
public sealed class SyntheticSelfSurgeryTest : WolfmedGameTest
{
    private const string Surgery = "WGSurgeryReplaceServo";
    private const string Step = "WGSurgeryStepReplaceServo";
    private const string Wound = "WGWolfmedServoDamageWound";

    public override PoolSettings PoolSettings => PsDisconnected;

    /// <summary>The whole way a player goes: lie down, coil in hand, open the window on oneself, finish the step.</summary>
    [TestCase("IPC", WGBiotype.Default)]
    [TestCase("Protogen", WGBiotype.Default)]
    [TestCase("Human", WGBiotype.Synthetic)]
    public async Task SyntheticOperatesOnSelf(string species, WGBiotype biotype)
    {
        var map = await CreateTestMap();
        EntityUid body = default, leg = default;

        await Server.WaitAssertion(() =>
        {
            body = SpawnPatient(species, biotype, map.GridCoords);
            leg = SEntMan.System<SharedBodySystem>().GetBodyChildrenOfType(body, BodyPartType.Leg).First().Id;
            Assert.That(SEntMan.System<WoundSystem>().CreateOrMergeWound(leg, Wound, FixedPoint2.New(20)), Is.Not.Null);
            Assert.That(TryOpenOnSelf(body), Is.True, "A synthetic cannot open surgery on itself.");

            SEntMan.EventBus.RaiseLocalEvent(body, new SurgeryStepChosenBuiMsg(SEntMan.GetNetEntity(leg), Surgery, Step, false)
            {
                UiKey = SurgeryUIKey.Key,
                Actor = body,
                Entity = SEntMan.GetNetEntity(body),
            });
        });

        // Six seconds, four times as long on oneself, longer still with a bare coil.
        await RunSeconds(60);

        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.System<WoundSystem>().GetWounds(leg).Select(wound => wound.Comp.Prototype.Id),
                Has.None.EqualTo(Wound), "The step on oneself did not finish."));
    }

    [Test]
    public async Task OrganicDoesNot()
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var body = SpawnPatient("Human", WGBiotype.Organic, map.GridCoords);
            Assert.That(TryOpenOnSelf(body), Is.False);
        });
    }

    private EntityUid SpawnPatient(string species, WGBiotype biotype, Robust.Shared.Map.EntityCoordinates coordinates)
    {
        var profile = HumanoidCharacterProfile.RandomWithSpecies(species).WithBiotype(biotype);
        var body = SEntMan.System<StationSpawningSystem>().SpawnPlayerMob(coordinates, job: null, profile, station: null);
        // The test map is vacuum.
        SEntMan.RemoveComponent<BarotraumaComponent>(body);
        SEntMan.RemoveComponent<TemperatureComponent>(body);

        Assert.That(SEntMan.System<StandingStateSystem>().Down(body, dropHeldItems: false), Is.True);
        var coil = SEntMan.SpawnEntity("CableApcStack", coordinates);
        Assert.That(SEntMan.System<SharedHandsSystem>().TryPickupAnyHand(body, coil, checkActionBlocker: false), Is.True);
        return body;
    }

    private bool TryOpenOnSelf(EntityUid body)
    {
        var text = Loc.GetString("surgery-verb-text");
        var verb = SEntMan.System<SharedVerbSystem>().GetLocalVerbs(body, body, typeof(UtilityVerb))
            .FirstOrDefault(v => v.Text == text);
        Assert.That(verb, Is.Not.Null, "The coil offers no surgery on oneself.");
        verb!.Act!();
        return SEntMan.System<SharedUserInterfaceSystem>().IsUiOpen(body, SurgeryUIKey.Key, body);
    }
}
