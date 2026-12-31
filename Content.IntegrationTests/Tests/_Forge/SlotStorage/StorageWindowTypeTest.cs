using Content.Client._Forge.SlotStorage;
using Content.Client.Storage;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared._Forge.SlotStorage;
using Content.Shared.Storage;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.SlotStorage;

/// <summary>
/// Bags and suits keep the storage grid; only the company safe and the safety deposit boxes use the list.
/// </summary>
public sealed class StorageWindowTypeTest : InteractionTest
{
    [Test]
    [TestCase("ClothingBackpack")]
    [TestCase("ClothingBeltUtility")]
    [TestCase("ClothingOuterHardsuitContractorStealh")]
    public async Task GridStorageOpensGrid(string prototype)
    {
        await SpawnTarget(prototype);
        await AssertWindow<StorageBoundUserInterface>(StorageComponent.StorageUiKey.Key);
    }

    [Test]
    [TestCase("SafetyDepositBoxMedium")]
    [TestCase("CompanyVault")]
    public async Task SlotStorageOpensList(string prototype)
    {
        await SpawnTarget(prototype);
        await AssertWindow<SlotStorageListBoundUserInterface>(SlotStorageUiKey.Key);
    }

    private async Task AssertWindow<T>(Enum key) where T : BoundUserInterface
    {
        await Server.WaitPost(() =>
            SEntMan.System<SharedUserInterfaceSystem>().OpenUi(STarget!.Value, key, SPlayer));
        await RunTicks(10);

        Assert.That(TryGetBui(key, out var bui));
        Assert.That(bui, Is.TypeOf<T>());
    }
}
