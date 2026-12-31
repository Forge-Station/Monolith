using Content.Shared._Forge.PlanetExpeditions;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client._Forge.PlanetExpeditions;

/// <summary>
/// The expedition clock at the top of the screen for everyone on a planet that has one running.
/// </summary>
public sealed partial class ForgeExpeditionTimerSystem : EntitySystem
{
    private const float TopOffset = 48f;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IResourceCache _resources = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;

    private static readonly Color NormalColor = Color.FromHex("#D8FFF2");
    private static readonly Color WarningColor = Color.FromHex("#FFD166");
    private static readonly Color DangerColor = Color.FromHex("#FF6B6B");

    private PanelContainer _panel = default!;
    private Label _label = default!;

    public override void Initialize()
    {
        base.Initialize();

        _label = new Label
        {
            FontOverride = new VectorFont(
                _resources.GetResource<FontResource>("/Fonts/RobotoMono/RobotoMono-Bold.ttf"),
                12),
            MouseFilter = Control.MouseFilterMode.Ignore,
        };

        var style = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#081013D9"),
            BorderColor = Color.FromHex("#74BFA680"),
            BorderThickness = new Thickness(1),
        };
        style.SetContentMarginOverride(StyleBox.Margin.Horizontal, 10);
        style.SetContentMarginOverride(StyleBox.Margin.Vertical, 4);

        _panel = new PanelContainer
        {
            PanelOverride = style,
            MouseFilter = Control.MouseFilterMode.Ignore,
            Visible = false,
        };
        _panel.AddChild(_label);
        _ui.PopupRoot.AddChild(_panel);
    }

    public override void Shutdown()
    {
        _panel.Orphan();
        base.Shutdown();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (_player.LocalEntity is not { } player ||
            !TryComp(player, out TransformComponent? xform) ||
            !TryComp<ForgeExpeditionTimerComponent>(xform.MapUid, out var timer))
        {
            _panel.Visible = false;
            return;
        }

        var left = timer.EndTime - _timing.CurTime;
        if (left < TimeSpan.Zero)
            left = TimeSpan.Zero;

        var key = timer.Closing ? "forge-expedition-timer-closing" : "forge-expedition-timer-mission";
        var text = Loc.GetString(key, ("time", $"{(int) left.TotalMinutes:00}:{left.Seconds:00}"));
        if (_label.Text != text)
            _label.Text = text;

        _label.FontColorOverride = left < TimeSpan.FromMinutes(1) ? DangerColor
            : left < TimeSpan.FromMinutes(5) ? WarningColor
            : NormalColor;

        _panel.Visible = true;
        var x = MathF.Max(0, (_ui.PopupRoot.Width - _panel.DesiredSize.X) / 2f);
        LayoutContainer.SetPosition(_panel, new System.Numerics.Vector2(x, TopOffset));
    }
}
