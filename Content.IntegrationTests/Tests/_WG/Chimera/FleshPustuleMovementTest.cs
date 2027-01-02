#nullable enable
using System.Numerics;
using Content.IntegrationTests.Tests.Movement;
using Content.Server._WG.Chimera;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._WG.Chimera;

[NonParallelizable]
public sealed class FleshPustuleMovementTest : MovementTest
{
    [Test]
    public async Task WalkingIntoPustuleBurstsIt()
    {
        TargetCoords = SEntMan.GetNetCoordinates(ToServer(PlayerCoords).Offset(new Vector2(2, 0)));
        await SpawnTarget("WGFleshPustule");
        Assert.That(Comp<WGFleshPustuleComponent>().Bursted, Is.False);
        await Move(DirectionFlag.East, 0.5f);
        Assert.That(Comp<WGFleshPustuleComponent>().Bursted, Is.True, "Actual movement into the sensor failed to burst the pustule.");
    }
}
