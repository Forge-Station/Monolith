using System.Linq;
using System.Numerics;
using Content.Shared._Forge.Company;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Timing;

namespace Content.Client._Forge.Company;

/// <summary>
/// The sector's politics at a glance.
/// Our company sits in the middle. Companies that matter to us (war, alliance, an alliance offer) orbit close,
/// everyone else on the outer ring. Red lines are wars and pulse, green lines alliances, a marching dashed
/// green line an alliance offer. Wars and alliances between other companies are drawn faint.
/// Hovering a company dims everything not tied to it and shows its card; clicking selects it.
/// </summary>
public sealed class CompanyDiplomacyMapControl : Control
{
    public sealed class Node
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public Color Color = Color.White;
        public Texture? Icon;
        public int Members;
        public CompanyRelationKind Kind;
        public bool Pending;
        /// <summary>Card lines under the name: stance toward us, size, its own wars and alliances.</summary>
        public List<(string Text, Color? Color)> Lines = new();
    }

    public sealed class Texts
    {
        public string War = string.Empty;
        public string Alliance = string.Empty;
        public string Pending = string.Empty;
        public string Others = string.Empty;
        public string Hint = string.Empty;
        public string Inner = string.Empty;
        public string Outer = string.Empty;
    }

    public static readonly Color WarColor = Color.FromHex("#e06060");
    public static readonly Color AllianceColor = Color.FromHex("#5dba8c");

    public event Action<string>? OnSelected;

    private readonly IGameTiming _timing;

    private Node? _self;
    private readonly List<Node> _inner = new();
    private readonly List<Node> _outer = new();
    private readonly Dictionary<string, Node> _byId = new();
    private readonly List<CompanyWorldRelationData> _edges = new();
    private readonly Dictionary<string, Vector2> _positions = new();
    private readonly Dictionary<string, float> _radii = new();
    private readonly Vector2[] _quad = new Vector2[6];
    private readonly List<Vector3> _stars = new();

    private string? _selected;
    private string? _hovered;
    private Texts _texts = new();
    private Font? _font;
    private Font? _small;
    private Font? _bold;
    private Color _background = Color.FromHex("#141414");
    private Color _grid = Color.FromHex("#2c2c2c");
    private Color _text = Color.FromHex("#d0d0d0");
    private Color _subText = Color.FromHex("#8a8a8a");

    public CompanyDiplomacyMapControl()
    {
        _timing = IoCManager.Resolve<IGameTiming>();
        MouseFilter = MouseFilterMode.Stop;
        MinSize = new Vector2(300, 380);
        HorizontalExpand = true;
        VerticalExpand = true;
        RectClipContent = true;

        // A fixed scatter of faint stars; the same every time so the map does not shimmer on rebuild.
        var random = new Random(1337);
        for (var i = 0; i < 140; i++)
            _stars.Add(new Vector3((float) random.NextDouble(), (float) random.NextDouble(), (float) random.NextDouble()));
    }

    public void SetTheme(Font font, Font small, Font bold, Color background, Color grid, Color text, Color subText)
    {
        _font = font;
        _small = small;
        _bold = bold;
        _background = background;
        _grid = grid;
        _text = text;
        _subText = subText;
    }

    public void SetTexts(Texts texts)
    {
        _texts = texts;
    }

    public void SetData(Node self, IEnumerable<Node> others, IEnumerable<CompanyWorldRelationData> edges, string? selected)
    {
        _self = self;
        _inner.Clear();
        _outer.Clear();
        _byId.Clear();
        _byId[self.Id] = self;

        foreach (var node in others
                     .OrderBy(n => n.Kind == CompanyRelationKind.War ? 0 : n.Kind == CompanyRelationKind.Alliance ? 1 : n.Pending ? 2 : 3)
                     .ThenBy(n => n.Name))
        {
            _byId[node.Id] = node;
            if (node.Kind != CompanyRelationKind.Neutral || node.Pending)
                _inner.Add(node);
            else
                _outer.Add(node);
        }

        _edges.Clear();
        _edges.AddRange(edges);
        _selected = selected;
    }

    private float Scale => UIScale;

    private Vector2 Pixels => new(PixelSize.X, PixelSize.Y);

    private float Time => (float) _timing.RealTime.TotalSeconds;

    private void Layout()
    {
        _positions.Clear();
        _radii.Clear();
        if (_self == null)
            return;

        var size = Pixels;
        // Leave room under the map for the legend line and around the ring for names.
        var center = new Vector2(size.X / 2f, (size.Y - 30f * Scale) / 2f);
        var outerRing = MathF.Max(60f * Scale, MathF.Min(size.X / 2f - 120f * Scale, (size.Y - 30f * Scale) / 2f - 36f * Scale));
        var innerRing = outerRing * 0.5f;

        _positions[_self.Id] = center;
        _radii[_self.Id] = 34f * Scale;

        // With nobody far away, the close ring can spread out.
        if (_outer.Count == 0)
            innerRing = outerRing * 0.75f;

        Place(_inner, center, innerRing, -MathF.PI / 2f);
        Place(_outer, center, outerRing, -MathF.PI / 2f + MathF.PI / MathF.Max(_outer.Count, 1));
    }

    private void Place(List<Node> nodes, Vector2 center, float ring, float start)
    {
        var count = nodes.Count;
        if (count == 0)
            return;

        // Node size: bigger companies are bigger, but neighbours on the ring never touch.
        var spacing = MathF.Tau * ring / count;
        var limit = MathF.Max(9f * Scale, MathF.Min(24f * Scale, spacing * 0.36f));
        for (var i = 0; i < count; i++)
        {
            var angle = start + MathF.Tau * i / count;
            var node = nodes[i];
            _positions[node.Id] = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * ring;
            _radii[node.Id] = MathF.Min(limit, (14f + MathF.Min(node.Members, 12) * 0.8f) * Scale);
        }
    }

    /// <summary>Companies tied to the hovered one (and the hovered one itself), or null when nothing is hovered.</summary>
    private HashSet<string>? FocusSet()
    {
        if (_hovered == null || _self == null)
            return null;

        var set = new HashSet<string> { _hovered };
        foreach (var edge in _edges)
        {
            if (edge.CompanyA == _hovered)
                set.Add(edge.CompanyB);
            else if (edge.CompanyB == _hovered)
                set.Add(edge.CompanyA);
        }

        if (_byId.TryGetValue(_hovered, out var node) && (node.Kind != CompanyRelationKind.Neutral || node.Pending))
            set.Add(_self.Id);

        return set;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        if (_self == null)
            return;

        Layout();
        var size = Pixels;
        var center = _positions[_self.Id];
        var t = Time;
        var focus = FocusSet();

        handle.DrawRect(new UIBox2(Vector2.Zero, size), _background);
        foreach (var star in _stars)
        {
            handle.DrawRect(UIBox2.FromDimensions(new Vector2(star.X * size.X, star.Y * size.Y), new Vector2(Scale, Scale)),
                _text.WithAlpha(0.05f + star.Z * 0.12f));
        }

        // Orbits, with their meaning written on them.
        if (_outer.Count > 0)
            DrawOrbit(handle, center, Vector2.Distance(center, _positions[_outer[0].Id]), _texts.Outer, _outer);
        if (_inner.Count > 0)
            DrawOrbit(handle, center, Vector2.Distance(center, _positions[_inner[0].Id]), _texts.Inner, _inner);

        // Relations between other companies: faint unless the hover is on one of them.
        foreach (var edge in _edges)
        {
            if (edge.CompanyA == _self.Id || edge.CompanyB == _self.Id)
                continue;
            if (!_positions.TryGetValue(edge.CompanyA, out var a) || !_positions.TryGetValue(edge.CompanyB, out var b))
                continue;

            var color = edge.Kind == CompanyRelationKind.War ? WarColor : AllianceColor;
            var lit = focus != null && (edge.CompanyA == _hovered || edge.CompanyB == _hovered);
            var alpha = lit ? 0.9f : focus != null ? 0.08f : 0.3f;
            ThickLine(handle, a, b, (lit ? 2.5f : 1.2f) * Scale, color.WithAlpha(alpha));
        }

        // Our own relations: bold, wars pulsing, offers marching toward the other side.
        foreach (var node in _inner)
        {
            var p = _positions[node.Id];
            var fade = focus != null && !focus.Contains(node.Id) ? 0.15f : 1f;
            if (node.Kind == CompanyRelationKind.War)
            {
                var pulse = 0.55f + 0.45f * MathF.Sin(t * 3f);
                ThickLine(handle, center, p, 8f * Scale, WarColor.WithAlpha(0.2f * pulse * fade));
                ThickLine(handle, center, p, 3f * Scale, WarColor.WithAlpha(fade));
                DrawCrossedSwords(handle, (center + p) / 2f, WarColor.WithAlpha(fade));
            }
            else if (node.Kind == CompanyRelationKind.Alliance)
            {
                ThickLine(handle, center, p, 3f * Scale, AllianceColor.WithAlpha(fade));
            }
            else if (node.Pending)
            {
                handle.DrawDottedLine(center, p, AllianceColor.WithAlpha(fade), t * 18f * Scale % (13f * Scale), 8f * Scale, 5f * Scale);
            }
        }

        foreach (var node in _outer)
            DrawNode(handle, node, focus, t);
        foreach (var node in _inner)
            DrawNode(handle, node, focus, t);
        DrawNode(handle, _self, focus, t);

        // Labels last so lines never cross text.
        foreach (var node in _outer)
            DrawLabel(handle, node, center, focus);
        foreach (var node in _inner)
            DrawLabel(handle, node, center, focus);
        DrawSelfLabel(handle, _self, center);

        DrawLegend(handle, size);
        if (_hovered != null && _byId.TryGetValue(_hovered, out var hovered))
            DrawCard(handle, hovered);
    }

    private void DrawOrbit(DrawingHandleScreen handle, Vector2 center, float ring, string caption, List<Node> nodes)
    {
        handle.DrawCircle(center, ring, _grid, false);
        if (_small == null || string.IsNullOrEmpty(caption))
            return;

        // Caption just inside the ring, in the widest gap between its nodes, so no planet sits on it.
        var angles = nodes
            .Select(n => _positions[n.Id] - center)
            .Select(d => MathF.Atan2(d.Y, d.X))
            .OrderBy(a => a)
            .ToList();
        var angle = MathF.PI / 2f; // bottom
        if (angles.Count > 0)
        {
            var best = -1f;
            for (var i = 0; i < angles.Count; i++)
            {
                var from = angles[i];
                var to = i + 1 < angles.Count ? angles[i + 1] : angles[0] + MathF.Tau;
                if (to - from > best)
                {
                    best = to - from;
                    angle = (from + to) / 2f;
                }
            }
        }

        var dims = handle.GetDimensions(_small, caption, 1f);
        var inside = ring - dims.Y - 14f * Scale;
        var at = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * inside - dims / 2f;
        handle.DrawRect(UIBox2.FromDimensions(at - new Vector2(2f, 1f) * Scale, dims + new Vector2(4f, 2f) * Scale), _background);
        handle.DrawString(_small, at, caption, _subText.WithAlpha(0.7f));
    }

    private void DrawNode(DrawingHandleScreen handle, Node node, HashSet<string>? focus, float t)
    {
        var p = _positions[node.Id];
        var r = _radii[node.Id];
        var self = node == _self;
        var fade = focus != null && !focus.Contains(node.Id) ? 0.25f : 1f;
        if (node.Id == _hovered)
            r *= 1.12f;

        var relation = node.Kind switch
        {
            CompanyRelationKind.War => WarColor,
            CompanyRelationKind.Alliance => AllianceColor,
            _ => node.Pending ? AllianceColor : _grid,
        };

        if (self)
        {
            // Our node breathes in our colour.
            var glow = 0.5f + 0.5f * MathF.Sin(t * 1.6f);
            handle.DrawCircle(p, r + (8f + glow * 4f) * Scale, node.Color.WithAlpha(0.10f));
            handle.DrawCircle(p, r + 5f * Scale, node.Color.WithAlpha(0.35f));
        }
        else if (node.Kind == CompanyRelationKind.War)
        {
            var glow = 0.5f + 0.5f * MathF.Sin(t * 3f);
            handle.DrawCircle(p, r + (5f + glow * 3f) * Scale, WarColor.WithAlpha(0.18f * fade));
        }

        if (node.Id == _selected)
            handle.DrawCircle(p, r + 6f * Scale, _text.WithAlpha(0.5f * fade), false);

        handle.DrawCircle(p, r + 2.5f * Scale, (self ? node.Color : relation).WithAlpha(fade));
        handle.DrawCircle(p, r, _background);
        handle.DrawCircle(p, r, node.Color.WithAlpha(0.28f * fade));

        if (node.Icon != null)
        {
            var half = r * 0.74f;
            handle.DrawTextureRect(node.Icon, new UIBox2(p.X - half, p.Y - half, p.X + half, p.Y + half), Color.White.WithAlpha(fade));
            return;
        }

        var font = r > 14f * Scale ? _bold : _small;
        if (font == null)
            return;

        var letters = Initials(node.Name);
        var dims = handle.GetDimensions(font, letters, 1f);
        handle.DrawString(font, p - dims / 2f, letters, _text.WithAlpha(fade));
    }

    private static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => char.IsLetter(w[0]))
            .ToList();
        if (words.Count == 0)
            return name.Length > 0 ? name[..1].ToUpperInvariant() : "?";
        if (words.Count == 1)
            return words[0].Length > 1 ? words[0][..2] : words[0].ToUpperInvariant();

        return $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}";
    }

    /// <summary>Names point away from the centre: right of nodes on the right, left on the left, above or below at the poles.</summary>
    private void DrawLabel(DrawingHandleScreen handle, Node node, Vector2 center, HashSet<string>? focus)
    {
        var important = node.Kind != CompanyRelationKind.Neutral || node.Pending || node.Id == _hovered || node.Id == _selected;
        var font = important ? _font : _small;
        if (font == null || string.IsNullOrEmpty(node.Name))
            return;

        var p = _positions[node.Id];
        var r = _radii[node.Id] + 5f * Scale;
        var dir = p - center;
        var len = dir.Length();
        dir = len > 0.01f ? dir / len : new Vector2(0, -1);

        var max = important ? 40 : 22;
        var text = node.Name.Length > max ? node.Name[..(max - 1)] + "…" : node.Name;
        var dims = handle.GetDimensions(font, text, 1f);

        Vector2 at;
        if (dir.X > 0.05f)
            at = new Vector2(p.X + r, p.Y - dims.Y / 2f);
        else if (dir.X < -0.05f)
            at = new Vector2(p.X - r - dims.X, p.Y - dims.Y / 2f);
        else if (dir.Y < 0)
            at = new Vector2(p.X - dims.X / 2f, p.Y - r - dims.Y);
        else
            at = new Vector2(p.X - dims.X / 2f, p.Y + r);

        at.X = Math.Clamp(at.X, 2f, MathF.Max(2f, Pixels.X - dims.X - 2f));

        var dim = focus != null && !focus.Contains(node.Id);
        var color = node.Kind switch
        {
            CompanyRelationKind.War => WarColor,
            CompanyRelationKind.Alliance => AllianceColor,
            _ => node.Pending ? AllianceColor : important ? _text : _subText,
        };
        if (dim)
            color = color.WithAlpha(0.25f);

        var pad = 2f * Scale;
        handle.DrawRect(new UIBox2(at.X - pad, at.Y, at.X + dims.X + pad, at.Y + dims.Y), _background.WithAlpha(dim ? 0.4f : 0.75f));
        handle.DrawString(font, at, text, color);
    }

    private void DrawSelfLabel(DrawingHandleScreen handle, Node node, Vector2 center)
    {
        if (_bold == null)
            return;

        var dims = handle.GetDimensions(_bold, node.Name, 1f);
        var at = new Vector2(center.X - dims.X / 2f, center.Y + _radii[node.Id] + 8f * Scale);
        handle.DrawRect(new UIBox2(at.X - 3f * Scale, at.Y, at.X + dims.X + 3f * Scale, at.Y + dims.Y), _background.WithAlpha(0.8f));
        handle.DrawString(_bold, at, node.Name, _text);
    }

    private void DrawCrossedSwords(DrawingHandleScreen handle, Vector2 p, Color color)
    {
        var s = 5f * Scale;
        handle.DrawCircle(p, s + 5f * Scale, _background);
        handle.DrawCircle(p, s + 5f * Scale, color, false);
        ThickLine(handle, p + new Vector2(-s, -s), p + new Vector2(s, s), 2f * Scale, color);
        ThickLine(handle, p + new Vector2(-s, s), p + new Vector2(s, -s), 2f * Scale, color);
    }

    private void DrawLegend(DrawingHandleScreen handle, Vector2 size)
    {
        if (_font == null)
            return;

        var y = size.Y - 24f * Scale;
        var x = 10f * Scale;
        var mid = y + 9f * Scale;
        var sample = 18f * Scale;
        var step = 22f * Scale;
        var gap = 14f * Scale;

        ThickLine(handle, new Vector2(x, mid), new Vector2(x + sample, mid), 3f * Scale, WarColor);
        x += step;
        x += handle.DrawString(_font, new Vector2(x, y), _texts.War, _subText).X + gap;

        ThickLine(handle, new Vector2(x, mid), new Vector2(x + sample, mid), 3f * Scale, AllianceColor);
        x += step;
        x += handle.DrawString(_font, new Vector2(x, y), _texts.Alliance, _subText).X + gap;

        handle.DrawDottedLine(new Vector2(x, mid), new Vector2(x + sample, mid), AllianceColor, 0f, 5f * Scale, 3f * Scale);
        x += step;
        x += handle.DrawString(_font, new Vector2(x, y), _texts.Pending, _subText).X + gap;

        ThickLine(handle, new Vector2(x, mid), new Vector2(x + sample, mid), 1.2f * Scale, _subText.WithAlpha(0.5f));
        x += step;
        x += handle.DrawString(_font, new Vector2(x, y), _texts.Others, _subText).X + gap;

        var hint = handle.GetDimensions(_font, _texts.Hint, 1f);
        if (x < size.X - hint.X - 10f * Scale)
            handle.DrawString(_font, new Vector2(size.X - hint.X - 10f * Scale, y), _texts.Hint, _subText.WithAlpha(0.7f));
    }

    /// <summary>The hovered company's card, in whichever top corner is away from it.</summary>
    private void DrawCard(DrawingHandleScreen handle, Node node)
    {
        if (_bold == null || _font == null)
            return;

        var pad = 8f * Scale;
        var lineGap = 3f * Scale;
        var title = handle.GetDimensions(_bold, node.Name, 1f);
        var width = title.X;
        var height = title.Y;
        foreach (var (line, _) in node.Lines)
        {
            var dims = handle.GetDimensions(_font, line, 1f);
            width = MathF.Max(width, dims.X);
            height += dims.Y + lineGap;
        }

        var box = new Vector2(width + pad * 2f + 3f * Scale, height + pad * 2f);
        var origin = _positions[node.Id].X > Pixels.X / 2f
            ? new Vector2(8f * Scale, 8f * Scale)
            : new Vector2(Pixels.X - box.X - 8f * Scale, 8f * Scale);

        var rect = UIBox2.FromDimensions(origin, box);
        handle.DrawRect(rect, _background.WithAlpha(0.95f));
        handle.DrawRect(rect, node.Color.WithAlpha(0.8f), false);
        handle.DrawRect(UIBox2.FromDimensions(origin, new Vector2(3f * Scale, box.Y)), node.Color);

        var x = origin.X + pad + 3f * Scale;
        var y = origin.Y + pad;
        handle.DrawString(_bold, new Vector2(x, y), node.Name, _text);
        y += title.Y + lineGap;
        foreach (var (line, color) in node.Lines)
        {
            handle.DrawString(_font, new Vector2(x, y), line, color ?? _subText);
            y += handle.GetDimensions(_font, line, 1f).Y + lineGap;
        }
    }

    private void ThickLine(DrawingHandleScreen handle, Vector2 a, Vector2 b, float width, Color color)
    {
        var dir = b - a;
        if (dir.LengthSquared() < 0.01f)
            return;

        var n = Vector2.Normalize(new Vector2(-dir.Y, dir.X)) * (width / 2f);
        _quad[0] = a + n;
        _quad[1] = b + n;
        _quad[2] = b - n;
        _quad[3] = a + n;
        _quad[4] = b - n;
        _quad[5] = a - n;
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, _quad, color);
    }

    private string? NodeAt(Vector2 pixel)
    {
        if (_self == null)
            return null;

        Layout();
        string? best = null;
        var bestDistance = float.MaxValue;
        foreach (var (id, position) in _positions)
        {
            if (id == _self.Id)
                continue;

            var distance = Vector2.Distance(pixel, position);
            if (distance <= _radii[id] + 6f * Scale && distance < bestDistance)
            {
                best = id;
                bestDistance = distance;
            }
        }

        return best;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        _hovered = NodeAt(args.RelativePixelPosition);
        DefaultCursorShape = _hovered != null ? CursorShape.Hand : CursorShape.Arrow;
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        _hovered = null;
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);
        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        var hit = NodeAt(args.RelativePixelPosition);
        if (hit == null)
            return;

        _selected = hit;
        OnSelected?.Invoke(hit);
        args.Handle();
    }
}
