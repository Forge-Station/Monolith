#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Server._Forge.Pricing.Abstractions;
using Content.Server._Forge.Pricing.Systems;
using Content.Server._Mono.VendingMachine;
using Content.Server.Cargo.Systems;
using Content.Server.Power.Components;
using Content.Server.Stack;
using Content.Server.VendingMachines;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Pricing;
using Content.Shared._Forge.Pricing.Components;
using Content.Shared._Forge.Pricing.Vending;
using Content.Shared._Mono.VendingMachine;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Materials;
using Content.Shared.VendingMachines;
using Robust.Server.GameObjects;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Pricing;

[TestFixture]
public sealed class ForgeDynamicPricingTest
{
    private static readonly string WidgetId = "ForgeTestWidget";
    private static readonly string FallbackId = "ForgeTestFallbackOnly";
    private static readonly string MultiRecipeId = "ForgeTestMultiRecipeItem";
    private static readonly string AssemblyParentId = "ForgeTestAssemblyParent";
    private static readonly string CycleAId = "ForgeTestCycleA";
    private static readonly string CycleBId = "ForgeTestCycleB";
    private static readonly string EmbeddedReagentId = "ForgeTestEmbeddedReagentItem";
    private static readonly string ZeroStaticId = "ForgeTestZeroStatic";
    private static readonly string ForceRecipeId = "ForgeTestForceRecipeOnZero";
    private static readonly string FixedOverrideId = "ForgeTestFixedOverride";
    private static readonly string DisabledDynamicId = "ForgeTestDisabledDynamic";
    private static readonly string MaterialSheetId = "ForgeTestMaterialSheet";
    private static readonly string NonMaterialStackBoxId = "ForgeTestNonMaterialStackBox";
    private static readonly string RuleSingleId = "ForgeTestRuleSingle";
    private static readonly string RuleGroupAId = "ForgeTestRuleGroupA";
    private static readonly string RuleBlacklistedId = "ForgeTestRuleBlacklisted";
    private static readonly string ProfileBlacklistStaticId = "ForgeTestBlacklistStatic";

    [TestPrototypes]
    private const string TestPrototypes = @"
- type: material
  id: ForgeTestMatA
  name: forge test mat a
  icon: { sprite: Objects/Materials/Sheets/metal.rsi, state: steel }
  price: 2.0

- type: material
  id: ForgeTestMatB
  name: forge test mat b
  icon: { sprite: Objects/Materials/Sheets/metal.rsi, state: steel }
  price: 5.0

- type: reagent
  id: ForgeTestReagA
  name: reagent-name-iron
  desc: reagent-desc-iron
  physicalDesc: reagent-physical-desc-metallic
  pricePerUnit: 10.0

- type: entity
  id: ForgeTestMaterialSheet
  name: forge test material sheet
  components:
  - type: Material
  - type: PhysicalComposition
    materialComposition:
      ForgeTestMatA: 100
  - type: Stack
    stackType: ForgeTestMaterialStack
    count: 1

- type: stack
  id: ForgeTestMaterialStack
  spawn: ForgeTestMaterialSheet

- type: latheRecipe
  id: ForgeTestMaterialSheetRecipe
  result: ForgeTestMaterialSheet
  completetime: 1
  materials:
    ForgeTestMatA: 100

- type: entity
  id: ForgeTestWidget
  name: forge test widget
  components:
  - type: StaticPrice
    price: 9999

- type: latheRecipe
  id: ForgeTestWidgetRecipe
  result: ForgeTestWidget
  completetime: 1
  materials:
    ForgeTestMatA: 50

- type: entity
  id: ForgeTestFallbackOnly
  name: forge test fallback
  components:
  - type: StaticPrice
    price: 321

- type: entity
  id: ForgeTestMultiRecipeItem
  name: forge test multi recipe
  components:
  - type: StaticPrice
    price: 5000

- type: latheRecipe
  id: ForgeTestMultiExpensive
  result: ForgeTestMultiRecipeItem
  completetime: 1
  materials:
    ForgeTestMatB: 100

- type: latheRecipe
  id: ForgeTestMultiCheap
  result: ForgeTestMultiRecipeItem
  completetime: 1
  materials:
    ForgeTestMatA: 40

- type: entity
  id: ForgeTestAssemblyChild
  name: forge test assembly child
  components:
  - type: StaticPrice
    price: 777

- type: latheRecipe
  id: ForgeTestAssemblyChildRecipe
  result: ForgeTestAssemblyChild
  completetime: 1
  materials:
    ForgeTestMatA: 30

- type: entity
  id: ForgeTestAssemblyParent
  name: forge test assembly parent
  components:
  - type: StaticPrice
    price: 888

- type: latheRecipe
  id: ForgeTestAssemblyParentRecipe
  result: ForgeTestAssemblyParent
  completetime: 1
  materials:
    ForgeTestMatB: 10
  entities:
    ForgeTestAssemblyChild: 2

- type: entity
  id: ForgeTestCycleA
  name: forge test cycle a
  components:
  - type: StaticPrice
    price: 111

- type: entity
  id: ForgeTestCycleB
  name: forge test cycle b
  components:
  - type: StaticPrice
    price: 222

- type: latheRecipe
  id: ForgeTestCycleARecipe
  result: ForgeTestCycleA
  completetime: 1
  entities:
    ForgeTestCycleB: 1

- type: latheRecipe
  id: ForgeTestCycleBRecipe
  result: ForgeTestCycleB
  completetime: 1
  entities:
    ForgeTestCycleA: 1

- type: entity
  id: ForgeTestEmbeddedReagentItem
  name: forge test embedded reagent item
  components:
  - type: StaticPrice
    price: 500
  - type: SolutionContainerManager
    solutions:
      container:
        maxVol: 20
        reagents:
        - ReagentId: ForgeTestReagA
          Quantity: 5

- type: latheRecipe
  id: ForgeTestEmbeddedReagentRecipe
  result: ForgeTestEmbeddedReagentItem
  completetime: 1
  materials:
    ForgeTestMatA: 10
  reagents:
    ForgeTestReagA: 8

- type: entity
  id: ForgeTestZeroStatic
  name: forge test zero static
  components:
  - type: StaticPrice
    price: 0

- type: latheRecipe
  id: ForgeTestZeroStaticRecipe
  result: ForgeTestZeroStatic
  completetime: 1
  materials:
    ForgeTestMatA: 25

- type: entity
  id: ForgeTestForceRecipeOnZero
  name: forge test force recipe
  components:
  - type: StaticPrice
    price: 0
  - type: DynamicPrice
    mode: ForceRecipe
    costMultiplier: 2.0
    flatMarkup: 10.0

- type: latheRecipe
  id: ForgeTestForceRecipeOnZeroRecipe
  result: ForgeTestForceRecipeOnZero
  completetime: 1
  materials:
    ForgeTestMatA: 25

- type: entity
  id: ForgeTestFixedOverride
  name: forge test fixed override
  components:
  - type: StaticPrice
    price: 999
  - type: DynamicPrice
    mode: Fixed
    overridePrice: 444

- type: latheRecipe
  id: ForgeTestFixedOverrideRecipe
  result: ForgeTestFixedOverride
  completetime: 1
  materials:
    ForgeTestMatA: 10

- type: entity
  id: ForgeTestDisabledDynamic
  name: forge test disabled dynamic
  components:
  - type: StaticPrice
    price: 750
  - type: DynamicPrice
    mode: Disabled

- type: latheRecipe
  id: ForgeTestDisabledDynamicRecipe
  result: ForgeTestDisabledDynamic
  completetime: 1
  materials:
    ForgeTestMatA: 10

- type: entity
  id: ForgeTestNonMaterialStackItem
  name: forge test non-material stack item

- type: stack
  id: ForgeTestNonMaterialStack
  spawn: ForgeTestNonMaterialStackItem

- type: entity
  id: ForgeTestNonMaterialStackBox
  parent: ForgeTestNonMaterialStackItem
  components:
  - type: Stack
    stackType: ForgeTestNonMaterialStack
    count: 4

- type: latheRecipe
  id: ForgeTestNonMaterialStackRecipe
  result: ForgeTestNonMaterialStackBox
  completetime: 1
  materials:
    ForgeTestMatA: 20

- type: vendingMachineInventory
  id: ForgeTestVendingInventory
  startingInventory:
    ForgeTestWidget: 5
    ForgeTestFallbackOnly: 5

- type: entity
  id: ForgeTestVendor
  parent: VendingMachine
  name: forge test vendor
  components:
  - type: MarketModifier
    mod: 1
  - type: VendingMachine
    pack: ForgeTestVendingInventory
    offState: off
    brokenState: broken
    normalState: normal-unshaded
    requiresCash: true
  - type: ApcPowerReceiver
    needsPower: false

- type: Tag
  id: ForgeTestRuleTag

- type: Tag
  id: ForgeTestRuleExcludedTag

- type: latheCategory
  id: ForgeTestRuleCat
  name: lathe-category-parts

- type: entity
  id: ForgeTestRuleBase
  abstract: true
  name: forge test rule base
  components:
  - type: Item
    size: Large
  - type: DynamicPrice
    economyCategory: TestMilitary

- type: entity
  id: ForgeTestRuleSingle
  parent: ForgeTestRuleBase
  name: forge test rule single
  components:
  - type: Tag
    tags:
    - ForgeTestRuleTag

- type: entity
  id: ForgeTestRuleGroupA
  parent: ForgeTestRuleBase
  name: forge test rule group a
  components:
  - type: Tag
    tags:
    - ForgeTestRuleTag

- type: entity
  id: ForgeTestRuleBlacklisted
  parent: ForgeTestRuleBase
  name: forge test rule blacklisted
  components:
  - type: Tag
    tags:
    - ForgeTestRuleTag
    - ForgeTestRuleExcludedTag

- type: latheRecipe
  id: ForgeTestRuleSingleRecipe
  result: ForgeTestRuleSingle
  categories:
  - ForgeTestRuleCat
  completetime: 1
  materials:
    ForgeTestMatA: 50

- type: latheRecipe
  id: ForgeTestRuleGroupARecipe
  result: ForgeTestRuleGroupA
  categories:
  - ForgeTestRuleCat
  completetime: 1
  materials:
    ForgeTestMatA: 50

- type: latheRecipe
  id: ForgeTestRuleBlacklistedRecipe
  result: ForgeTestRuleBlacklisted
  categories:
  - ForgeTestRuleCat
  completetime: 1
  materials:
    ForgeTestMatA: 50

- type: dynamicPriceModifier
  id: ForgeTestGroupModifier
  order: 10
  whitelist:
    requireAll: true
    parents:
    - ForgeTestRuleBase
    components:
    - Item
    tags:
    - ForgeTestRuleTag
    sizes:
    - Large
    recipeCategories:
    - ForgeTestRuleCat
    economyCategories:
    - TestMilitary
  blacklist:
    tags:
    - ForgeTestRuleExcludedTag
  multiplier: 1.5

- type: dynamicPriceModifier
  id: ForgeTestSingleModifier
  order: 20
  sides:
  - Buy
  whitelist:
    prototypes:
    - ForgeTestRuleSingle
  flatDelta: 25
  maxPrice: 170

- type: dynamicPriceModifier
  id: ForgeTestOverrideModifier
  order: 5
  whitelist:
    prototypes:
    - ForgeTestRuleBlacklisted
  overridePrice: 333

- type: Tag
  id: ForgeTestProfileBlacklistTag

- type: entity
  id: ForgeTestBlacklistStatic
  name: forge test blacklist static
  components:
  - type: StaticPrice
    price: 777
  - type: Tag
    tags:
    - ForgeTestProfileBlacklistTag

- type: latheRecipe
  id: ForgeTestBlacklistStaticRecipe
  result: ForgeTestBlacklistStatic
  categories:
  - ForgeTestRuleCat
  completetime: 1
  materials:
    ForgeTestMatA: 50

- type: dynamicPricingProfile
  id: ForgeTestBlacklistProfile
  blacklist:
    requireAll: true
    tags:
    - ForgeTestProfileBlacklistTag
    recipeCategories:
    - ForgeTestRuleCat
";

    [Test]
    public async Task RecipeOverridesStaticPriceAndFallbackWorks()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var pricing = entMan.System<PricingSystem>();
        var dynamicPricing = entMan.System<ForgeDynamicPricingSystem>();

        await server.WaitAssertion(() =>
        {
            var widgetProto = protoMan.Index<EntityPrototype>(WidgetId);
            var fallbackProto = protoMan.Index<EntityPrototype>(FallbackId);

            // 50 ForgeTestMatA * 2.0 = 100.0 (overrides StaticPrice: 9999)
            Assert.That(pricing.GetEstimatedPrice(widgetProto), Is.EqualTo(100.0).Within(0.001));
            var widgetEnt = entMan.SpawnEntity("ForgeTestWidget", MapCoordinates.Nullspace);
            Assert.That(pricing.GetPrice(widgetEnt), Is.EqualTo(100.0).Within(0.001));
            entMan.DeleteEntity(widgetEnt);

            var inspection = dynamicPricing.InspectPrototypePrice(widgetProto, PricingContext.Appraise);
            Assert.That(inspection.Source, Is.EqualTo(DynamicPriceSource.Recipe));
            Assert.That(inspection.WinningRecipeId, Is.EqualTo("ForgeTestWidgetRecipe"));

            // Item without a recipe keeps StaticPrice fallback
            Assert.That(pricing.GetEstimatedPrice(fallbackProto), Is.EqualTo(321.0).Within(0.001));
            var fallbackInspect = dynamicPricing.InspectPrototypePrice(fallbackProto, PricingContext.Appraise);
            Assert.That(fallbackInspect.Source, Is.EqualTo(DynamicPriceSource.StaticFallback));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task MultipleRecipesPickMinimumCost()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var pricing = entMan.System<PricingSystem>();
        var dynamicPricing = entMan.System<ForgeDynamicPricingSystem>();

        await server.WaitAssertion(() =>
        {
            var proto = protoMan.Index<EntityPrototype>(MultiRecipeId);
            // Expensive = 100 * 5.0 = 500; Cheap = 40 * 2.0 = 80 -> picks 80
            Assert.That(pricing.GetEstimatedPrice(proto), Is.EqualTo(80.0).Within(0.001));

            var breakdown = dynamicPricing.InspectPrototypePrice(proto, PricingContext.Appraise);
            Assert.That(breakdown.WinningRecipeId, Is.EqualTo("ForgeTestMultiCheap"));
            Assert.That(breakdown.Ingredients.Count, Is.EqualTo(1));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RecursiveEntitiesAndCycleSafety()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var pricing = entMan.System<PricingSystem>();
        var dynamicPricing = entMan.System<ForgeDynamicPricingSystem>();

        await server.WaitAssertion(() =>
        {
            // Child = 30 * 2.0 = 60. Parent = (10 * 5.0) + 2 * 60 = 170
            var parentProto = protoMan.Index<EntityPrototype>(AssemblyParentId);
            Assert.That(pricing.GetEstimatedPrice(parentProto), Is.EqualTo(170.0).Within(0.001));

            // Cyclic recipes must not overflow or emit warnings, falling back to StaticPrice
            var cycleA = protoMan.Index<EntityPrototype>(CycleAId);
            var cycleB = protoMan.Index<EntityPrototype>(CycleBId);
            Assert.That(pricing.GetEstimatedPrice(cycleA), Is.EqualTo(111.0).Within(0.001));
            Assert.That(pricing.GetEstimatedPrice(cycleB), Is.EqualTo(222.0).Within(0.001));
            Assert.That(dynamicPricing.InspectPrototypePrice(cycleA, PricingContext.Appraise).Source,
                Is.EqualTo(DynamicPriceSource.StaticFallback));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ReagentRecipeDoesNotDoubleCountEmbeddedSolution()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var pricing = entMan.System<PricingSystem>();

        await server.WaitAssertion(() =>
        {
            // Recipe consumes MatA(10)*2 = 20 and ReagA(8)*10 = 80 -> total 100.
            // Output has 5u embedded ReagA (= 50), so recipe base slot only charges remaining 3u ReagA (= 30) + MatA (= 20) = 50.
            // PricingSystem.GetSolutionsPrice adds embedded 5u (= 50), total = 100 without double-counting.
            var proto = protoMan.Index<EntityPrototype>(EmbeddedReagentId);
            Assert.That(pricing.GetEstimatedPrice(proto), Is.EqualTo(100.0).Within(0.001));

            var ent = entMan.SpawnEntity("ForgeTestEmbeddedReagentItem", map.GridCoords);
            Assert.That(pricing.GetPrice(ent), Is.EqualTo(100.0).Within(0.001));
            entMan.DeleteEntity(ent);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DynamicPriceModesAndZeroStaticPrice()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var pricing = entMan.System<PricingSystem>();

        await server.WaitAssertion(() =>
        {
            // RespectZeroStaticPrice keeps 0 for Auto items with explicit StaticPrice: 0
            Assert.That(pricing.GetEstimatedPrice(protoMan.Index<EntityPrototype>(ZeroStaticId)),
                Is.EqualTo(0.0).Within(0.001));

            // ForceRecipe ignores StaticPrice: 0 and applies CostMultiplier(2.0) + FlatMarkup(10.0) -> (25 * 2.0) * 2 + 10 = 110
            Assert.That(pricing.GetEstimatedPrice(protoMan.Index<EntityPrototype>(ForceRecipeId)),
                Is.EqualTo(110.0).Within(0.001));

            // Fixed ignores recipe and uses OverridePrice: 444
            Assert.That(pricing.GetEstimatedPrice(protoMan.Index<EntityPrototype>(FixedOverrideId)),
                Is.EqualTo(444.0).Within(0.001));

            // Disabled ignores recipe and uses StaticPrice: 750
            Assert.That(pricing.GetEstimatedPrice(protoMan.Index<EntityPrototype>(DisabledDynamicId)),
                Is.EqualTo(750.0).Within(0.001));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task MaterialAndStackEntitiesNotDoubleCounted()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var pricing = entMan.System<PricingSystem>();
        var stackSys = entMan.System<StackSystem>();

        await server.WaitAssertion(() =>
        {
            // Material sheet has Material + PhysicalComposition(100 * 2.0 = 200) AND a LatheRecipe(100 * 2.0 = 200).
            // Must NOT double-count as 400!
            var matProto = protoMan.Index<EntityPrototype>(MaterialSheetId);
            Assert.That(pricing.GetEstimatedPrice(matProto), Is.EqualTo(200.0).Within(0.001));

            var matEnt = entMan.SpawnEntity("ForgeTestMaterialSheet", map.GridCoords);
            stackSys.SetCount(matEnt, 3);
            Assert.That(pricing.GetPrice(matEnt, false), Is.EqualTo(600.0).Within(0.001));
            entMan.DeleteEntity(matEnt);

            // Non-material stack of 4 from recipe (20 * 2.0 = 40 -> 10 per item) scales proportionally when split
            var stackBoxProto = protoMan.Index<EntityPrototype>(NonMaterialStackBoxId);
            Assert.That(pricing.GetEstimatedPrice(stackBoxProto), Is.EqualTo(40.0).Within(0.001));

            var stackEnt = entMan.SpawnEntity("ForgeTestNonMaterialStackBox", map.GridCoords);
            Assert.That(pricing.GetPrice(stackEnt, false), Is.EqualTo(40.0).Within(0.001));
            stackSys.SetCount(stackEnt, 2);
            Assert.That(pricing.GetPrice(stackEnt, false), Is.EqualTo(20.0).Within(0.001));
            entMan.DeleteEntity(stackEnt);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task LatheProductModifierAndVendingDiscountWorkWithDynamicPrice()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var pricing = entMan.System<PricingSystem>();
        var vendingPurchase = entMan.System<VendingMachinePurchaseSystem>();

        await server.WaitAssertion(() =>
        {
            var widget = entMan.SpawnEntity("ForgeTestWidget", map.GridCoords);
            Assert.That(pricing.GetPrice(widget), Is.EqualTo(100.0).Within(0.001));

            // Simulate lathe ProductValueModifier = 0.4 via DynamicPriceModifierComponent
            var mod = entMan.EnsureComponent<DynamicPriceModifierComponent>(widget);
            mod.Multiplier = 0.4;
            Assert.That(pricing.GetPrice(widget), Is.EqualTo(40.0).Within(0.001));
            entMan.DeleteEntity(widget);

            // Vending machine purchase on same grid gives 50% discount on dynamic price (100 -> 50)
            var vendor = entMan.SpawnEntity("ForgeTestVendor", map.GridCoords);
            var bought = entMan.SpawnEntity("ForgeTestWidget", map.GridCoords);
            vendingPurchase.MarkAsPurchased(bought, vendor, 100.0);

            Assert.That(pricing.GetPriceWithVendingDiscount(bought, map.Grid.Owner), Is.EqualTo(50.0).Within(0.001));
            Assert.That(vendingPurchase.GetVendingMachineDiscountPrice(bought, map.Grid.Owner), Is.EqualTo(50.0).Within(0.001));

            entMan.DeleteEntity(bought);
            entMan.DeleteEntity(vendor);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task EconomyProvidersModifiersAndVendingBuiSync()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var uiSys = entMan.System<UserInterfaceSystem>();
        var pricing = entMan.System<PricingSystem>();
        var dynamicPricing = entMan.System<ForgeDynamicPricingSystem>();
        var vending = entMan.System<VendingMachineSystem>();

        var resourceProvider = new TestResourceProvider();
        var priceModifier = new TestPriceModifier();

        try
        {
            await server.WaitAssertion(() =>
            {
                var widgetProto = protoMan.Index<EntityPrototype>(WidgetId);
                var matProto = protoMan.Index<EntityPrototype>(MaterialSheetId);
                var vendor = entMan.SpawnEntity("ForgeTestVendor", map.GridCoords);
                var vendComp = entMan.GetComponent<VendingMachineComponent>(vendor);
                var actor = entMan.SpawnEntity("MobHuman", map.GridCoords);

                uiSys.OpenUi(vendor, VendingMachineUiKey.Key, actor);

                Assert.That(uiSys.TryGetUiState<ForgeVendingPricesBuiState>(vendor, VendingMachineUiKey.Key, out var initialState),
                    Is.True);
                Assert.That(initialState!.Prices["ForgeTestWidget"], Is.EqualTo(100));
                Assert.That(initialState.Prices["ForgeTestFallbackOnly"], Is.EqualTo(321));

                // Register future-economy resource override (MatA: 2.0 -> 4.0) and buy-side modifier (x1.5)
                var initialEpoch = dynamicPricing.EconomyEpoch;
                dynamicPricing.RegisterResourceProvider(resourceProvider);
                dynamicPricing.RegisterPriceModifier(priceModifier);

                Assert.That(dynamicPricing.EconomyEpoch, Is.GreaterThan(initialEpoch));

                // Raw material sheet and crafted widget both scale with MatA = 4.0 (no arbitrage)
                Assert.That(pricing.GetEstimatedPrice(matProto), Is.EqualTo(400.0).Within(0.001));
                Assert.That(pricing.GetEstimatedPrice(widgetProto), Is.EqualTo(200.0).Within(0.001));

                // Buy context gets 1.5x modifier from TestPriceModifier -> 200 * 1.5 = 300
                Assert.That(vending.GetItemPrice(vendor, widgetProto, vendComp), Is.EqualTo(300));

                // Open vending UI automatically received updated BUI prices on invalidation
                Assert.That(uiSys.TryGetUiState<ForgeVendingPricesBuiState>(vendor, VendingMachineUiKey.Key, out var updatedState),
                    Is.True);
                Assert.That(updatedState!.Prices["ForgeTestWidget"], Is.EqualTo(300));
                Assert.That(updatedState.Prices["ForgeTestFallbackOnly"], Is.EqualTo(481));

                var buyInspect = dynamicPricing.InspectPrototypePrice(widgetProto, PricingContext.ForBuy(map.Grid.Owner));
                Assert.That(buyInspect.Modifiers.Any(m => m.Source == "TestEconomyBuyMarkup"), Is.True);

                entMan.DeleteEntity(actor);
                entMan.DeleteEntity(vendor);
            });
        }
        finally
        {
            await server.WaitPost(() =>
            {
                dynamicPricing.UnregisterResourceProvider(resourceProvider);
                dynamicPricing.UnregisterPriceModifier(priceModifier);
            });
        }

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task InspectPriceBreaksDownBatteryContainersAndParts()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var pricing = entMan.System<PricingSystem>();

        await server.WaitAssertion(() =>
        {
            const string smesProtoId = "SMESBasic";
            var smes = entMan.SpawnEntity(smesProtoId, map.GridCoords);
            var breakdown = pricing.InspectPrice(smes, PricingContext.Appraise);
            var total = pricing.GetPrice(smes);

            Assert.That(breakdown.TotalPrice, Is.EqualTo(total).Within(0.001));
            Assert.That(breakdown.BatteryPrice, Is.EqualTo(800.0).Within(0.01));
            Assert.That(breakdown.EventPrice, Is.EqualTo(800.0).Within(0.01));

            var boardContainer = breakdown.Containers.FirstOrDefault(c => c.ContainerId == "machine_board");
            Assert.That(boardContainer, Is.Not.Null);
            var board = boardContainer!.Items.FirstOrDefault(i => i.PrototypeId == "SMESMachineCircuitboard");
            Assert.That(board, Is.Not.Null);
            Assert.That(board!.SlotResult.Source, Is.EqualTo(DynamicPriceSource.Recipe));
            Assert.That(board.SlotPrice, Is.GreaterThan(0.0));

            var partsContainer = breakdown.Containers.FirstOrDefault(c => c.ContainerId == "machine_parts");
            Assert.That(partsContainer, Is.Not.Null);
            var cells = partsContainer!.Items.Where(i => i.PrototypeId == "PowerCellSmall").ToList();
            Assert.That(cells.Count, Is.EqualTo(4));
            Assert.That(cells.All(c => c.BatteryPrice > 0.0), Is.True);

            var capacitor = partsContainer.Items.FirstOrDefault(i => i.PrototypeId == "CapacitorStockPart");
            Assert.That(capacitor, Is.Not.Null);
            Assert.That(capacitor!.SlotResult.Source, Is.EqualTo(DynamicPriceSource.Recipe));

            var cable = partsContainer.Items.FirstOrDefault(i => i.PrototypeId == "CableHVStack1");
            Assert.That(cable, Is.Not.Null);
            Assert.That(cable!.StackPrice, Is.GreaterThan(0.0));

            var containerSum = breakdown.Containers.Sum(c => c.TotalPrice);
            Assert.That(breakdown.ContainersPrice, Is.EqualTo(containerSum).Within(0.001));
            Assert.That(breakdown.ContainersPrice, Is.GreaterThan(200.0));

            entMan.DeleteEntity(smes);

            var widgetProto = protoMan.Index<EntityPrototype>(WidgetId);
            var estimated = pricing.InspectEstimatedPrice(widgetProto, PricingContext.Appraise);
            Assert.That(estimated.TotalPrice, Is.EqualTo(pricing.GetEstimatedPrice(widgetProto)).Within(0.001));
            Assert.That(estimated.SlotPrice, Is.EqualTo(100.0).Within(0.001));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ConfiguredWhitelistAndSingleItemModifiersWork()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var pricing = entMan.System<PricingSystem>();
        var dynamicPricing = entMan.System<ForgeDynamicPricingSystem>();

        await server.WaitAssertion(() =>
        {
            var groupAProto = protoMan.Index<EntityPrototype>(RuleGroupAId);
            var singleProto = protoMan.Index<EntityPrototype>(RuleSingleId);
            var blacklistedProto = protoMan.Index<EntityPrototype>(RuleBlacklistedId);

            // Group modifier applies x1.5 on raw 100.0 -> 150.0
            Assert.That(pricing.GetEstimatedPrice(groupAProto, PricingContext.Appraise), Is.EqualTo(150.0).Within(0.001));
            var groupInspect = dynamicPricing.InspectPrototypePrice(groupAProto, PricingContext.Appraise);
            Assert.That(groupInspect.Modifiers.Any(m => m.Source == "Rule:ForgeTestGroupModifier"), Is.True);

            // Single item modifier applies only on Buy side: 100 * 1.5 + 25 = 175, clamped to maxPrice 170
            Assert.That(pricing.GetEstimatedPrice(singleProto, PricingContext.Appraise), Is.EqualTo(150.0).Within(0.001));
            Assert.That(pricing.GetEstimatedPrice(singleProto, PricingContext.ForBuy()), Is.EqualTo(170.0).Within(0.001));
            var singleBuyInspect = dynamicPricing.InspectPrototypePrice(singleProto, PricingContext.ForBuy());
            Assert.That(singleBuyInspect.Modifiers.Any(m => m.Source == "Rule:ForgeTestGroupModifier"), Is.True);
            Assert.That(singleBuyInspect.Modifiers.Any(m => m.Source == "Rule:ForgeTestSingleModifier"), Is.True);
            Assert.That(singleBuyInspect.Modifiers.Any(m => m.Source == "Rule:ForgeTestSingleModifier(Max)"), Is.True);

            // Blacklisted item skips group modifier and receives overridePrice 333
            Assert.That(pricing.GetEstimatedPrice(blacklistedProto, PricingContext.Appraise), Is.EqualTo(333.0).Within(0.001));
            var blacklistedInspect = dynamicPricing.InspectPrototypePrice(blacklistedProto, PricingContext.Appraise);
            Assert.That(blacklistedInspect.Modifiers.Any(m => m.Source == "Rule:ForgeTestGroupModifier"), Is.False);
            Assert.That(blacklistedInspect.Modifiers.Any(m => m.Source == "Rule:ForgeTestOverrideModifier(Override)"), Is.True);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ProfileBlacklistExcludesMatchingItemsFromAutoRecipePricing()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var protoMan = server.ProtoMan;
        var cfg = server.ResolveDependency<IConfigurationManager>();
        var pricing = entMan.System<PricingSystem>();
        var dynamicPricing = entMan.System<ForgeDynamicPricingSystem>();

        try
        {
            await server.WaitAssertion(() =>
            {
                var blacklistedProto = protoMan.Index<EntityPrototype>(ProfileBlacklistStaticId);
                var widgetProto = protoMan.Index<EntityPrototype>(WidgetId);

                // Under default profile, item uses recipe cost (100.0)
                Assert.That(pricing.GetEstimatedPrice(blacklistedProto), Is.EqualTo(100.0).Within(0.001));
                Assert.That(dynamicPricing.InspectPrototypePrice(blacklistedProto, PricingContext.Appraise).Source,
                    Is.EqualTo(DynamicPriceSource.Recipe));

                // Under ForgeTestBlacklistProfile, profile blacklist (tag + recipeCategory) falls back to StaticPrice (777.0)
                cfg.SetCVar(ForgeCCVars.DynamicPricingProfile, "ForgeTestBlacklistProfile");

                Assert.That(pricing.GetEstimatedPrice(blacklistedProto), Is.EqualTo(777.0).Within(0.001));
                Assert.That(dynamicPricing.InspectPrototypePrice(blacklistedProto, PricingContext.Appraise).Source,
                    Is.EqualTo(DynamicPriceSource.StaticFallback));

                // Non-matching prototype still uses recipe pricing
                Assert.That(pricing.GetEstimatedPrice(widgetProto), Is.EqualTo(100.0).Within(0.001));
                Assert.That(dynamicPricing.InspectPrototypePrice(widgetProto, PricingContext.Appraise).Source,
                    Is.EqualTo(DynamicPriceSource.Recipe));
            });
        }
        finally
        {
            await server.WaitPost(() => cfg.SetCVar(ForgeCCVars.DynamicPricingProfile, "ForgeDefaultPricingProfile"));
        }

        await pair.CleanReturnAsync();
    }

    private sealed class TestResourceProvider : IForgeResourcePriceProvider
    {
        public int Priority => 100;

        public bool IsContextDependent => false;

        public bool TryGetMaterialUnitPrice(ProtoId<MaterialPrototype> materialId, in PricingContext context, out double unitPrice)
        {
            if (materialId.Id == "ForgeTestMatA")
            {
                unitPrice = 4.0;
                return true;
            }

            unitPrice = 0.0;
            return false;
        }

        public bool TryGetReagentUnitPrice(ProtoId<ReagentPrototype> reagentId, in PricingContext context, out double unitPrice)
        {
            unitPrice = 0.0;
            return false;
        }
    }

    private sealed class TestPriceModifier : IForgePriceModifier
    {
        public string ModifierId => "TestEconomyBuyMarkup";

        public int Order => 10;

        public bool IsContextDependent => true;

        public void Apply(ref DynamicPriceModifierArgs args)
        {
            if (args.Context.Side == PricingTradeSide.Buy)
                args.ApplyMultiplier(ModifierId, 1.5);
        }
    }
}
