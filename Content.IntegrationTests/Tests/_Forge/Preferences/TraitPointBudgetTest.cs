using System.Collections.Generic;
using Content.Shared.Preferences;
using Content.Shared.Traits;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Preferences;

/// <summary>A perk selection that fits the category budget stays selected, even when a costly perk is stored first.</summary>
[TestFixture]
public sealed class TraitPointBudgetTest
{
    [Test]
    public async Task CostlyPerkPaidForByNegativeTraitsSurvivesValidation()
    {
        await using var pair = await PoolManager.GetServerClient();
        var proto = pair.Server.ResolveDependency<IPrototypeManager>();

        await pair.Server.WaitAssertion(() =>
        {
            var profile = HumanoidCharacterProfile.DefaultWithSpecies("Human");
            var drones = new ProtoId<TraitPrototype>("NaniteRepairDrones");
            var redshirt = new ProtoId<TraitPrototype>("Redshirt");
            var vigor = new ProtoId<TraitPrototype>("Vigor");
            var tenacity = new ProtoId<TraitPrototype>("Tenacity");

            Assert.That(proto.Index(drones).Cost, Is.GreaterThan(proto.Index<TraitCategoryPrototype>("Physical").MaxTraitPoints),
                "The reported perk costs more than the Physical budget, so it only fits together with a refund.");

            var paidFor = new List<ProtoId<TraitPrototype>> { drones, redshirt };
            Assert.That(profile.GetValidTraits(paidFor, proto), Is.EquivalentTo(paidFor),
                "Spending the Physical budget down with a costly perk and a refund must keep both traits.");

            var refundFirst = new List<ProtoId<TraitPrototype>> { redshirt, drones };
            Assert.That(profile.GetValidTraits(refundFirst, proto), Is.EquivalentTo(refundFirst));

            var filled = new List<ProtoId<TraitPrototype>> { vigor };
            Assert.That(profile.GetValidTraits(filled, proto), Is.EquivalentTo(filled),
                "A selection that spends the budget exactly to the limit must stay selected.");

            var overBudget = profile.GetValidTraits(new List<ProtoId<TraitPrototype>> { vigor, tenacity }, proto);
            var spent = 0;
            foreach (var trait in overBudget)
                spent += proto.Index(trait).Cost;
            Assert.That(spent, Is.LessThanOrEqualTo(proto.Index<TraitCategoryPrototype>("Physical").MaxTraitPoints),
                "A selection over the category budget is still trimmed.");
            Assert.That(overBudget, Is.Not.Empty);
        });

        await pair.CleanReturnAsync();
    }
}
