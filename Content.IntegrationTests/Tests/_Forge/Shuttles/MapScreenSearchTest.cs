using System.Linq;
using System.Numerics;
using Content.Client.Shuttles.UI;
using Content.Client._WF.Cockpit;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Localization;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Forge.Shuttles;

/// <summary>The BSS page keeps a grid and map search on the helm and in the cockpit.</summary>
[TestFixture]
public sealed class MapScreenSearchTest
{
    [Test]
    public async Task HelmAndCockpitMapPagesKeepTheGridSearch()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        await pair.Client.WaitAssertion(() =>
        {
            using var helm = new ShuttleConsoleWindow();
            helm.OpenCentered();
            try
            {
                helm.SwitchMode(ShuttleConsoleWindow.ShuttleConsoleMode.Map);
                helm.SetSize = ShuttleConsoleWindow.WfDefaultSize;
                Layout(helm, ShuttleConsoleWindow.WfDefaultSize);

                var map = helm.FindControl<MapScreen>("MapContainer");
                AssertSearch(map, "helm");
                var destinations = map.FindControl<BoxContainer>("HyperspaceDestinations");
                destinations.AddChild(new Button { Text = "Grid A", HorizontalExpand = true, MinHeight = 24 });
                destinations.AddChild(new Button { Text = "Grid B", HorizontalExpand = true, MinHeight = 24 });
                Layout(helm, ShuttleConsoleWindow.WfDefaultSize);
                Layout(helm, ShuttleConsoleWindow.WfDefaultSize);
                Assert.That(destinations.VisibleInTree, Is.True, "helm: the grid list must stay on the BSS page.");
                Assert.That(destinations.Height, Is.GreaterThan(20),
                    $"helm: the grid list collapsed to {destinations.Height}px; parent {destinations.Parent?.GetType().Name} is {destinations.Parent?.Height}px.");
                var row = destinations.Children.First();
                Assert.That(row.Height, Is.GreaterThan(0),
                    $"helm: a grid row must be visible. row={row.GetType().Name} size={row.Size} desired={row.DesiredSize} visible={row.Visible}/{row.VisibleInTree}; list size={destinations.Size} desired={destinations.DesiredSize} children={destinations.ChildCount}; scroll={destinations.Parent?.GetType().Name} size={destinations.Parent?.Size}.");
            }
            finally
            {
                helm.Close();
            }

            var lease = new WFCockpitLease();
            using var screen = new MapScreen();
            screen.WfCockpitMap(lease);
            screen.Visible = true;
            var ui = pair.Client.ResolveDependency<IUserInterfaceManager>();
            ui.WindowRoot.AddChild(screen);
            try
            {
                Layout(screen, new Vector2(640, 700));
                AssertSearch(screen, "cockpit");
            }
            finally
            {
                screen.Orphan();
                lease.Restore();
            }
        });
        await pair.CleanReturnAsync();
    }

    private static void AssertSearch(MapScreen map, string context)
    {
        var box = map.FindControl<BoxContainer>("MapIffSearchBox");
        var field = map.FindControl<LineEdit>("MapIffSearchCriteria");
        Assert.That(box.VisibleInTree, Is.True, $"{context}: the map search must stay on the BSS page.");
        Assert.That(field.VisibleInTree, Is.True, $"{context}: the map search field must stay on the BSS page.");
        Assert.That(field.Height, Is.GreaterThan(0), $"{context}: the map search field must have a height.");
        Assert.That(field.PlaceHolder, Is.EqualTo(Loc.GetString("shuttle-console-map-search-placeholder")));
        Assert.That(IsUnder(field, box), Is.True, $"{context}: the search field belongs to the map search box.");
    }

    private static void Layout(Control control, Vector2 size)
    {
        Invalidate(control);
        control.Measure(size);
        control.Arrange(UIBox2.FromDimensions(Vector2.Zero, size));
    }

    private static void Invalidate(Control control)
    {
        control.InvalidateMeasure();
        foreach (var child in control.Children)
            Invalidate(child);
    }

    private static bool IsUnder(Control control, Control root)
    {
        for (var current = control; current != null; current = current.Parent)
        {
            if (current == root)
                return true;
        }

        return false;
    }
}
