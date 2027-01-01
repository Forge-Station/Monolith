#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Client._Forge.ShipWorkshop;
using Content.Shared._Forge.ShipWorkshop;
using Robust.Client.GameObjects;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>The workshop window keeps its buttons inside it and off each other at its own and its smallest size.</summary>
[TestFixture]
[TestOf(typeof(ShipWorkshopWindow))]
public sealed class WorkshopWindowLayoutTest
{
    [Test]
    public async Task ButtonsFitAndDoNotOverlap()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var client = pair.Client;
        ShipWorkshopWindow window = default!;

        await client.WaitAssertion(() =>
        {
            var prototypes = client.ResolveDependency<IPrototypeManager>();
            var tiles = client.ResolveDependency<ITileDefinitionManager>();
            var resources = client.ResolveDependency<IResourceCache>();
            var visuals = new ShipPartVisuals(prototypes, tiles, resources, client.EntMan, client.EntMan.System<SpriteSystem>());
            window = new ShipWorkshopWindow(prototypes, tiles, resources, visuals);
            window.OpenCentered();

            // The first layer of a docking airlock is the clamp on the next cell; the palette has to show the door.
            var sprites = client.EntMan.System<SpriteSystem>();
            foreach (var (part, rsi) in new[]
                     {
                         ("AirlockShuttle", "Structures/Doors/Airlocks/Standard/shuttle-base.rsi"),
                         ("AirlockGlassShuttle", "Structures/Doors/Airlocks/Glass/shuttle-base.rsi"),
                     })
            {
                var dock = prototypes.EnumeratePrototypes<ShipPartPrototype>().Single(p => p.Entity?.Id == part);
                var door = sprites.Frame0(new SpriteSpecifier.Rsi(new ResPath(rsi), "closed"));
                Assert.That(visuals.Texture(dock), Is.EqualTo(door), $"{part} is not pictured as a door");
            }
        });
        await pair.RunTicksSync(3);

        await client.WaitAssertion(() =>
        {
            var tabs = Descendants(window).OfType<TabContainer>().Single();
            foreach (var size in new[] { window.SetSize, window.MinSize })
            {
                window.SetSize = size;
                for (var tab = 0; tab < tabs.ChildCount; tab++)
                {
                    tabs.CurrentTab = tab;
                    Invalidate(window);
                    window.Measure(size);
                    window.Arrange(UIBox2.FromDimensions(Vector2.Zero, size));

                    var bounds = Box(window).Enlarged(0.5f);
                    var controls = Descendants(tabs)
                        .Where(control => control is Button or LineEdit or RichTextLabel)
                        .ToList();
                    Assert.That(controls, Is.Not.Empty);
                    foreach (var control in controls.Where(control => control is not RichTextLabel))
                    {
                        Assert.That(Math.Min(control.Width, control.Height), Is.GreaterThan(10f),
                            $"{Describe(control)} is squashed at {size}, tab {tab}");
                    }

                    // An empty text takes no room.
                    controls.RemoveAll(control => Math.Min(control.Width, control.Height) < 2f);
                    foreach (var control in controls)
                    {
                        Assert.That(bounds.Encloses(Box(control)), Is.True,
                            $"{Describe(control)} sticks out of the window at {size}, tab {tab}: {Box(control)} in {bounds}");
                    }

                    for (var i = 0; i < controls.Count; i++)
                    {
                        for (var j = i + 1; j < controls.Count; j++)
                        {
                            Assert.That(Box(controls[i]).Enlarged(-0.5f).Intersects(Box(controls[j]).Enlarged(-0.5f)), Is.False,
                                $"{Describe(controls[i])} covers {Describe(controls[j])} at {size}, tab {tab}");
                        }
                    }
                }
            }

            window.Close();
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>Visible controls below one, without the insides of buttons and of what scrolls.</summary>
    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (var child in parent.Children)
        {
            if (!child.Visible)
                continue;

            yield return child;
            if (child is BaseButton or ScrollContainer)
                continue;

            foreach (var inner in Descendants(child))
                yield return inner;
        }
    }

    private static void Invalidate(Control control)
    {
        control.InvalidateMeasure();
        foreach (var child in control.Children)
            Invalidate(child);
    }

    private static Box2 Box(Control control)
    {
        return Box2.FromDimensions(control.GlobalPosition, control.Size);
    }

    private static string Describe(Control control)
    {
        return control is Button button ? $"Button '{button.Text}'" : control.GetType().Name;
    }
}
