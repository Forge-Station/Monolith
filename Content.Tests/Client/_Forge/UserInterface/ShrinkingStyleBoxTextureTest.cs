using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Client._Forge.UserInterface;
using NUnit.Framework;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.GameObjects;
using Robust.Shared.Graphics;
using Robust.Shared.Maths;

namespace Content.Tests.Client._Forge.UserInterface;

[TestFixture]
[TestOf(typeof(ShrinkingStyleBoxTexture))]
public sealed class ShrinkingStyleBoxTextureTest
{
    /// <summary>A button of any size draws at any UI scale, and keeps its corners for the next one.</summary>
    [Test]
    public void DrawsSmallerThanItsCorners()
    {
        var texture = new TestTexture(new Vector2i(24, 24));
        var handle = new TestDrawingHandle(texture);
        var button = new StyleBoxTexture { Texture = texture };
        button.SetPatchMargin(StyleBox.Margin.All, 10);
        button.SetPadding(StyleBox.Margin.All, 1);
        var style = new ShrinkingStyleBoxTexture(button);

        for (var percent = 50; percent <= 300; percent++)
        {
            for (var size = 0; size <= 70; size++)
            {
                var scale = percent / 100f;
                Assert.DoesNotThrow(() => style.Draw(handle, new UIBox2(0, 0, 200, size), scale), $"Height {size}, scale {scale}");
                Assert.DoesNotThrow(() => style.Draw(handle, new UIBox2(0, 0, size, 200), scale), $"Width {size}, scale {scale}");
            }
        }

        Assert.That(style.PatchMarginTop, Is.EqualTo(10f));
        Assert.That(style.PatchMarginLeft, Is.EqualTo(10f));
    }

    private sealed class TestTexture(Vector2i size) : Texture(size)
    {
        public override Color GetPixel(int x, int y) => default;
    }

    private sealed class TestDrawingHandle(Texture white) : DrawingHandleScreen(white)
    {
        public override void SetTransform(in Matrix3x2 matrix) { }
        public override Matrix3x2 GetTransform() => Matrix3x2.Identity;
        public override void UseShader(ShaderInstance shader) { }
        public override ShaderInstance GetShader() => null;
        public override void DrawPrimitives(DrawPrimitiveTopology primitiveTopology, Texture texture, ReadOnlySpan<DrawVertexUV2DColor> vertices) { }
        public override void DrawPrimitives(DrawPrimitiveTopology primitiveTopology, Texture texture, ReadOnlySpan<ushort> indices, ReadOnlySpan<DrawVertexUV2DColor> vertices) { }
        public override void DrawCircle(Vector2 position, float radius, Color color, bool filled = true) { }
        public override void DrawLine(Vector2 from, Vector2 to, Color color) { }
        public override void RenderInRenderTarget(IRenderTarget target, Action a, Color? clearColor) { }
        public override void DrawTexture(Texture texture, Vector2 position, Color? modulate = null) { }
        public override void DrawRect(UIBox2 rect, Color color, bool filled = true) { }
        public override void DrawEntity(EntityUid entity, Vector2 position, Vector2 scale, Angle? worldRot,
            Angle eyeRotation = default, Direction? overrideDirection = null, SpriteComponent sprite = null,
            TransformComponent xform = null, SharedTransformSystem xformSystem = null,
            IReadOnlyList<SpriteComponent.PostShaderEntry> postShaders = null) { }
        public override void DrawTextureRectRegion(Texture texture, UIBox2 rect, UIBox2? subRegion = null, Color? modulate = null) { }
    }
}
