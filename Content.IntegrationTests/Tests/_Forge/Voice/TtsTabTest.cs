using Content.Client._Forge.TTS;
using Content.Shared.Humanoid;
using Content.Shared.Preferences;
using Robust.Client.UserInterface.Controls;

namespace Content.IntegrationTests.Tests._Forge.Voice;

[TestFixture]
public sealed class TtsTabTest
{
    [Test]
    public async Task VoicesAreListedForEverySex([Values] Sex sex)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });

        await pair.Client.WaitAssertion(() =>
        {
            var tab = new TTSTab();
            tab.UpdateControls(new HumanoidCharacterProfile().WithSex(sex), sex);

            Assert.That(tab.FindControl<GridContainer>("VoicesGrid").ChildCount, Is.GreaterThan(0));
        });
        await pair.CleanReturnAsync();
    }
}
