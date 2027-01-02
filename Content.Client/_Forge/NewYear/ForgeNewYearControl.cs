using Content.Shared._Forge.CCVars;
using Content.Shared._WG.CCVar;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;

namespace Content.Client._Forge.NewYear;

/// <summary>A lobby decoration that is shown only while the player uses the New Year skin.</summary>
public abstract partial class ForgeNewYearControl : Control
{
    [Dependency] private IConfigurationManager _cfg = default!;

    /// <summary>The simplified interface keeps the garland lights steady.</summary>
    protected bool Simplified { get; private set; }

    protected ForgeNewYearControl()
    {
        IoCManager.InjectDependencies(this);
        MouseFilter = MouseFilterMode.Ignore;
        Visible = false;
    }

    protected override void EnteredTree()
    {
        base.EnteredTree();
        _cfg.OnValueChanged(WolfgateCVars.UiStyle, OnSkinChanged, true);
        _cfg.OnValueChanged(ForgeCCVars.UiSimplified, OnSimplifiedChanged, true);
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();
        _cfg.UnsubValueChanged(WolfgateCVars.UiStyle, OnSkinChanged);
        _cfg.UnsubValueChanged(ForgeCCVars.UiSimplified, OnSimplifiedChanged);
    }

    private void OnSkinChanged(string id) => Visible = id == ForgeNewYearSkin.Id;

    private void OnSimplifiedChanged(bool simplified) => Simplified = simplified;
}
