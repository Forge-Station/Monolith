using System.Collections.Generic;
using System.Linq;
using Content.Client.IconSmoothing;
using Content.IntegrationTests.Fixtures;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.IconSmoothing;

/// <summary>
/// A smoothed wall gets its sprite layers from <see cref="IconSmoothComponent"/>; without them it is invisible.
/// </summary>
[TestFixture]
public sealed class LegacyIconSmoothTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true };

    [Test]
    public async Task SmoothedEntitiesAreVisible()
    {
        await Client.WaitAssertion(() =>
        {
            var entMan = Client.EntMan;
            var protoMan = Client.ResolveDependency<IPrototypeManager>();
            var invisible = new List<string>();
            var resinChecked = false;

            foreach (var proto in protoMan.EnumeratePrototypes<EntityPrototype>())
            {
                if (proto.Abstract
                    || !proto.TryGetComponent<IconSmoothComponent>(out var smooth, entMan.ComponentFactory)
                    || string.IsNullOrEmpty(smooth.StateBase)
                    || !proto.HasComp<SpriteComponent>(entMan.ComponentFactory))
                {
                    continue;
                }

                var uid = entMan.SpawnEntity(proto.ID, MapCoordinates.Nullspace);
                var sprite = entMan.GetComponent<SpriteComponent>(uid);
                if (sprite.BaseRSI != null && !sprite.AllLayers.Any(layer => layer.ActualRsi == sprite.BaseRSI))
                    invisible.Add(proto.ID);

                if (proto.ID == "WallXenoResinIndestructible")
                {
                    resinChecked = true;
                    Assert.That(sprite.AllLayers.Count(layer => layer.RsiState.Name == "resin0"), Is.EqualTo(4));
                }

                entMan.DeleteEntity(uid);
            }

            Assert.That(resinChecked, Is.True);
            Assert.That(invisible, Is.Empty);
        });
    }
}
