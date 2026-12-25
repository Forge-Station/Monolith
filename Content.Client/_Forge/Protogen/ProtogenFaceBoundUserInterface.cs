using System.Numerics;
using Content.Client.UserInterface.Controls;
using Content.Shared._Forge.Protogen;
using JetBrains.Annotations;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Protogen;

/// <summary>The radial menu a Protogen picks the face of its visor in.</summary>
[UsedImplicitly]
public sealed class ProtogenFaceBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private static readonly ResPath Icons = new("/Textures/_Forge/Interface/Actions/protogen_face.rsi");

    protected override void Open()
    {
        base.Open();

        var picked = EntMan.GetComponentOrNull<ProtogenFaceComponent>(Owner)?.Picked;
        var sprites = EntMan.System<SpriteSystem>();
        var menu = this.CreateWindow<ProtogenFaceMenu>();

        foreach (var state in ProtogenFaces.Pickable)
        {
            var name = state.ToString().ToLowerInvariant();
            var button = new RadialMenuTextureButton
            {
                StyleClasses = { "RadialMenuButton" },
                SetSize = new Vector2(64, 64),
                ToolTip = Loc.GetString($"forge-protogen-face-{name}"),
                Modulate = state == picked ? Color.White : Color.White.WithAlpha(0.65f),
            };
            button.AddChild(new TextureRect
            {
                Texture = sprites.Frame0(new SpriteSpecifier.Rsi(Icons, name)),
                TextureScale = new Vector2(2, 2),
                HorizontalAlignment = Control.HAlignment.Center,
                VerticalAlignment = Control.VAlignment.Center,
            });
            button.OnButtonUp += _ =>
            {
                SendMessage(new ProtogenFaceSelectMessage(state));
                Close();
            };
            menu.Faces.AddChild(button);
        }

        menu.OpenCentered();
    }
}
