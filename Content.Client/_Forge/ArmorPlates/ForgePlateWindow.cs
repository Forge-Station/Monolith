using System.Linq;
using System.Numerics;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared.Hands.EntitySystems;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._Forge.ArmorPlates;

/// <summary>
/// The plates of a suit and the helmet that goes with it, a hardsuit's stowed helmet included: a body doll tinted by
/// each zone's plate, and a card per zone with durability and buttons to put the held plate in or take a plate out.
/// </summary>
public sealed class ForgePlateWindow : FancyWindow
{
    private static readonly ResPath DollRsi = new("/Textures/_Forge/Interface/ArmorPlates/doll.rsi");
    private const float DollScale = 6f;

    private static readonly Color NoSlot = Color.FromHex("#3d4048");
    private static readonly Color Empty = Color.FromHex("#a8433a");
    private static readonly Color Good = Color.FromHex("#5fb35a");
    private static readonly Color Worn = Color.FromHex("#d6b23a");
    private static readonly Color Bad = Color.FromHex("#d6703a");

    private static readonly Dictionary<ForgePlateZone, string[]> ZoneParts = new()
    {
        [ForgePlateZone.Head] = ["head"],
        [ForgePlateZone.Chest] = ["torso", "groin"],
        [ForgePlateZone.Arms] = ["leftarm", "rightarm", "lefthand", "righthand"],
        [ForgePlateZone.Legs] = ["leftleg", "rightleg", "leftfoot", "rightfoot"],
    };

    private readonly IEntityManager _entities;
    private readonly IPlayerManager _player;
    private readonly ForgeArmorPlateSystem _plates;
    private readonly SharedHandsSystem _hands;
    private readonly EntityUid _carrier;

    private readonly Label _class = new() { StyleClasses = { StyleBase.StyleClassLabelSubText } };
    private readonly Label _hint = new() { StyleClasses = { StyleBase.StyleClassLabelSubText } };
    private readonly Dictionary<ForgePlateZone, List<TextureRect>> _doll = new();
    private readonly Dictionary<ForgePlateZone, ZoneCard> _cards = new();

    /// <summary>The status line per zone, for tests.</summary>
    public IReadOnlyDictionary<ForgePlateZone, Label> Lines => _cards.ToDictionary(p => p.Key, p => p.Value.Status);

    /// <summary>Raised with a carrier, a zone and true to put the held plate in, false to take the plate out.</summary>
    public event Action<EntityUid, ForgePlateZone, bool>? OnSlotPressed;

    public ForgePlateWindow(IEntityManager entities, IPlayerManager player, EntityUid carrier)
    {
        _entities = entities;
        _player = player;
        _plates = entities.System<ForgeArmorPlateSystem>();
        _hands = entities.System<SharedHandsSystem>();
        _carrier = carrier;

        Title = Loc.GetString("forge-plate-ui-title", ("suit", carrier));
        SetSize = new Vector2(640, 470);
        MinSize = new Vector2(560, 440);

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(10, 6, 10, 10),
            SeparationOverride = 8,
        };
        root.AddChild(_class);

        var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 10, VerticalExpand = true };
        row.AddChild(BuildDoll(entities.System<SpriteSystem>()));

        var cards = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        foreach (var zone in new[] { ForgePlateZone.Head, ForgePlateZone.Chest, ForgePlateZone.Arms, ForgePlateZone.Legs })
        {
            var card = new ZoneCard(this, zone);
            _cards[zone] = card;
            cards.AddChild(card.Root);
        }

        row.AddChild(cards);
        root.AddChild(row);
        root.AddChild(_hint);
        ContentsContainer.AddChild(root);
        Refresh();
    }

    private Control BuildDoll(SpriteSystem sprites)
    {
        var size = new Vector2(32 * DollScale, 32 * DollScale);
        var layers = new LayoutContainer { SetSize = size, MinSize = size };
        foreach (var (zone, parts) in ZoneParts)
        {
            var rects = new List<TextureRect>();
            foreach (var part in parts)
            {
                var rect = new TextureRect
                {
                    Texture = sprites.Frame0(new SpriteSpecifier.Rsi(DollRsi, part)),
                    Stretch = TextureRect.StretchMode.Scale,
                    SetSize = size,
                    MouseFilter = MouseFilterMode.Ignore,
                };
                layers.AddChild(rect);
                rects.Add(rect);
            }

            _doll[zone] = rects;
        }

        var panel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#1b1c20"), BorderColor = Color.FromHex("#3d4048"), BorderThickness = new Thickness(1) },
            VerticalAlignment = VAlignment.Top,
        };
        var pad = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, Margin = new Thickness(8) };
        pad.AddChild(layers);
        panel.AddChild(pad);
        return panel;
    }

    /// <summary>Reads the slots again: plates go in, come out and wear down while the window is open.</summary>
    public void Refresh()
    {
        if (!_entities.TryGetComponent(_carrier, out ForgePlateCarrierComponent? carrier))
        {
            Close();
            return;
        }

        var carriers = _plates.GetLinkedCarriers((_carrier, carrier));
        var suit = carriers.FirstOrDefault(c => !_plates.GetZones(c).SequenceEqual([ForgePlateZone.Head]));
        if (suit.Owner != default)
        {
            var suitClass = _plates.GetClass(suit);
            _class.Text = Loc.GetString("forge-plate-ui-class",
                ("class", Loc.GetString("forge-plate-class-" + suitClass.ToString().ToLowerInvariant())),
                ("percent", (int) MathF.Round(_plates.GetPercent(suit) * 100f)));
        }
        else
        {
            _class.Text = Loc.GetString("forge-plate-ui-helmet-only");
        }

        var held = HeldPlate();
        _hint.Text = held is { } plate
            ? Loc.GetString("forge-plate-ui-hint-held", ("plate", plate.Owner))
            : Loc.GetString("forge-plate-ui-hint");

        foreach (var (zone, card) in _cards)
        {
            Entity<ForgePlateCarrierComponent>? owner = null;
            Entity<ForgeArmorPlateComponent>? fitted = null;
            foreach (var candidate in carriers)
            {
                if (!_plates.GetZones(candidate).Contains(zone))
                    continue;

                owner ??= candidate;
                if (_plates.TryGetPlate(candidate, zone, out var found))
                {
                    owner = candidate;
                    fitted = found;
                    break;
                }
            }

            var color = ColorFor(owner != null, fitted);
            foreach (var rect in _doll[zone])
                rect.Modulate = color;

            card.Update(owner, fitted, held, color);
        }
    }

    private Entity<ForgeArmorPlateComponent>? HeldPlate()
    {
        if (_player.LocalEntity is not { } user || _hands.GetActiveItem(user) is not { } item ||
            !_entities.TryGetComponent(item, out ForgeArmorPlateComponent? plate))
            return null;

        return (item, plate);
    }

    private static Color ColorFor(bool hasSlot, Entity<ForgeArmorPlateComponent>? plate)
    {
        if (!hasSlot)
            return NoSlot;

        if (plate is not { } fitted)
            return Empty;

        return ForgeArmorPlateSystem.DurabilityPercent(fitted.Comp) switch
        {
            > 66 => Good,
            >= 33 => Worn,
            _ => Bad,
        };
    }

    /// <summary>One zone: name, where the slot is, the plate and its durability, and the buttons.</summary>
    private sealed class ZoneCard
    {
        public readonly PanelContainer Root;
        public readonly Label Status = new() { ClipText = true, HorizontalExpand = true };

        private readonly ForgePlateWindow _window;
        private readonly ForgePlateZone _zone;
        private readonly Label _title = new() { StyleClasses = { StyleBase.StyleClassLabelHeading } };
        private readonly Label _where = new() { StyleClasses = { StyleBase.StyleClassLabelSubText }, HorizontalExpand = true, HorizontalAlignment = HAlignment.Right };
        private readonly Label _plateName = new() { ClipText = true, HorizontalExpand = true };
        private readonly ProgressBar _bar = new() { MinValue = 0, MaxValue = 1, MinHeight = 8, HorizontalExpand = true };
        private readonly Button _insert = new() { MinWidth = 100 };
        private readonly Button _remove = new() { MinWidth = 80 };
        private readonly StyleBoxFlat _fill = new();
        private readonly StyleBoxFlat _edge = new() { BackgroundColor = Color.FromHex("#202228"), BorderThickness = new Thickness(3, 0, 0, 0) };
        private EntityUid? _carrier;

        public ZoneCard(ForgePlateWindow window, ForgePlateZone zone)
        {
            _window = window;
            _zone = zone;
            _title.Text = window._plates.ZoneName(zone) is var name && name.Length > 0
                ? string.Concat(name.Substring(0, 1).ToUpperInvariant(), name.Substring(1)) // no char + string: sandbox

                : name;
            _bar.ForegroundStyleBoxOverride = _fill;
            _bar.BackgroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#101114") };
            _insert.OnPressed += _ => Press(true);
            _remove.OnPressed += _ => Press(false);
            _remove.Text = Loc.GetString("forge-plate-ui-remove");

            var header = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
            header.AddChild(_title);
            header.AddChild(_where);

            var buttons = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
            buttons.AddChild(Status);
            buttons.AddChild(_insert);
            buttons.AddChild(_remove);

            var body = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Vertical,
                Margin = new Thickness(8, 4, 8, 6),
                SeparationOverride = 3,
            };
            body.AddChild(header);
            body.AddChild(_plateName);
            body.AddChild(_bar);
            body.AddChild(buttons);

            Root = new PanelContainer { PanelOverride = _edge, HorizontalExpand = true };
            Root.AddChild(body);
        }

        private void Press(bool insert)
        {
            if (_carrier is { } carrier)
                _window.OnSlotPressed?.Invoke(carrier, _zone, insert);
        }

        public void Update(Entity<ForgePlateCarrierComponent>? owner, Entity<ForgeArmorPlateComponent>? plate,
            Entity<ForgeArmorPlateComponent>? held, Color color)
        {
            _carrier = owner?.Owner;
            _edge.BorderColor = color;
            var name = _window._plates.ZoneName(_zone);

            if (owner is not { } carrier)
            {
                Status.Text = Loc.GetString("forge-plate-ui-no-slot", ("zone", name));
                Status.FontColorOverride = Color.FromHex("#7c808a");
                _where.Text = string.Empty;
                _plateName.Visible = false;
                _bar.Visible = false;
                _insert.Visible = false;
                _remove.Visible = false;
                return;
            }

            _where.Text = carrier.Owner == _window._carrier
                ? string.Empty
                : Loc.GetString("forge-plate-ui-in", ("carrier", carrier.Owner));

            if (plate is { } fitted)
            {
                var percent = ForgeArmorPlateSystem.DurabilityPercent(fitted.Comp);
                _plateName.Visible = true;
                _plateName.Text = _window._entities.GetComponent<MetaDataComponent>(fitted.Owner).EntityName;
                Status.Text = Loc.GetString("forge-plate-ui-plate", ("zone", name), ("plate", fitted.Owner),
                    ("current", (int) MathF.Ceiling(fitted.Comp.Durability)), ("max", (int) fitted.Comp.MaxDurability),
                    ("percent", percent));
                Status.FontColorOverride = null;
                _bar.Visible = true;
                _bar.Value = percent / 100f;
                _fill.BackgroundColor = color;
            }
            else
            {
                _plateName.Visible = false;
                Status.Text = Loc.GetString("forge-plate-ui-empty", ("zone", name));
                Status.FontColorOverride = color;
                _bar.Visible = true;
                _bar.Value = 0f;
            }

            var fits = held is { } h && _window._plates.InsertBlocker(carrier, h, _zone) == null;
            _insert.Visible = true;
            _insert.Disabled = !fits;
            _insert.Text = Loc.GetString(plate == null ? "forge-plate-ui-insert" : "forge-plate-ui-swap");
            _insert.ToolTip = held == null
                ? Loc.GetString("forge-plate-ui-insert-tip-empty")
                : fits ? null : Loc.GetString("forge-plate-ui-insert-tip-wrong", ("sizes", _window._plates.AcceptedSizes(carrier)));
            _remove.Visible = plate != null;
        }
    }
}
