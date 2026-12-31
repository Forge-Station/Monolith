using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.RichText;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Fonts;

/// <summary>
/// Stacks NotoSans under every markup font, so that glyphs a decorative face lacks (mostly Cyrillic)
/// are still drawn instead of leaving the message blank.
/// </summary>
public sealed partial class ForgeFontFallbackSystem : EntitySystem
{
    private const string FallbackPath = "/Fonts/NotoSans/NotoSans-Regular.ttf";

    [Dependency] private FontTagHijackHolder _hijack = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IResourceCache _resources = default!;

    public override void Initialize()
    {
        base.Initialize();

        _hijack.Hijack = WithFallback;
        _hijack.HijackUpdated();
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _hijack.Hijack = null;
    }

    private Font? WithFallback(ProtoId<FontPrototype> id, int size)
    {
        // Unknown ids are left to the engine, which draws them in the default font.
        if (!_prototypes.TryIndex(id, out var prototype))
            return null;

        return new StackedFont(
            new VectorFont(_resources.GetResource<FontResource>(prototype.Path), size),
            new VectorFont(_resources.GetResource<FontResource>(FallbackPath), size));
    }
}
