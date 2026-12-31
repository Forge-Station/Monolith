using System.Numerics;
using Content.Client.UserInterface.Controls;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Auction;

/// <summary>
/// The auction window, opened by a terminal or by the PDA program.
/// </summary>
public sealed class AuctionWindow : FancyWindow
{
    private static readonly Vector2 PreferredSize = new(1120, 720);
    private static readonly Vector2 PreferredMinSize = new(860, 520);

    public AuctionPanel Panel { get; }

    public AuctionWindow()
    {
        Title = Loc.GetString("forge-auction-window-title");
        Resizable = true;

        var ui = IoCManager.Resolve<IUserInterfaceManager>();
        var root = ui.WindowRoot.Size;
        var available = root.X > 64 && root.Y > 64
            ? Vector2.Max(root - new Vector2(48, 48), new Vector2(640, 420))
            : PreferredSize;

        MinSize = Vector2.Min(PreferredMinSize, available);
        SetSize = Vector2.Min(PreferredSize, available);

        Panel = new AuctionPanel { Margin = new Thickness(8) };
        ContentsContainer.AddChild(Panel);
    }
}
