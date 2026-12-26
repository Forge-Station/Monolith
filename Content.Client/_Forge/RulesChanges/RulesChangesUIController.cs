using System.Linq;
using Content.Client.Gameplay;
using Content.Client.Lobby;
using Content.Client.UserInterface.Systems.Guidebook;
using Content.Client.UserInterface.Systems.Info;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.RulesChanges;
using JetBrains.Annotations;
using Robust.Client.UserInterface.Controllers;
using Robust.Shared.Configuration;
using Robust.Shared.Console;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.RulesChanges;

/// <summary>
/// Pops up the rule changes a player hasn't read yet, in the lobby or on joining the round.
/// </summary>
[UsedImplicitly]
public sealed partial class RulesChangesUIController : UIController, IOnStateEntered<LobbyState>, IOnStateEntered<GameplayState>
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    private RulesChangesWindow? _window;

    public void OnStateEntered(LobbyState state)
    {
        ShowUnread();
    }

    public void OnStateEntered(GameplayState state)
    {
        ShowUnread();
    }

    private void ShowUnread()
    {
        var seen = _cfg.GetCVar(ForgeCCVars.RulesChangesSeen);
        var unread = Entries().Where(entry => entry.Version > seen).ToList();
        if (unread.Count > 0)
            Open(unread);
    }

    /// <summary>Opens the window on every change ever announced.</summary>
    public void OpenAll()
    {
        Open(Entries());
    }

    private List<ForgeRulesChangePrototype> Entries()
    {
        return _prototypes.EnumeratePrototypes<ForgeRulesChangePrototype>()
            .OrderByDescending(entry => entry.Version)
            .ToList();
    }

    private void Open(List<ForgeRulesChangePrototype> entries)
    {
        if (_window is { IsOpen: true })
            return;

        var window = _window = UIManager.CreateWindow<RulesChangesWindow>();
        window.SetEntries(entries);
        window.OnOpenRules += OpenRules;
        window.OnClose += () => MarkRead(entries);
        window.OpenCentered();
    }

    private void MarkRead(List<ForgeRulesChangePrototype> entries)
    {
        if (entries.Count == 0)
            return;

        var newest = entries.Max(entry => entry.Version);
        if (newest <= _cfg.GetCVar(ForgeCCVars.RulesChangesSeen))
            return;

        _cfg.SetCVar(ForgeCCVars.RulesChangesSeen, newest);
        _cfg.SaveToFile();
    }

    private void OpenRules()
    {
        var ruleset = UIManager.GetUIController<InfoUIController>().GetCoreRuleEntry().ID;
        UIManager.GetUIController<GuidebookUIController>().OpenGuidebook(selected: ruleset);
    }
}

[UsedImplicitly]
public sealed class RulesChangesCommand : LocalizedCommands
{
    public override string Command => "rules_changes";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        IoCManager.Resolve<Robust.Client.UserInterface.IUserInterfaceManager>()
            .GetUIController<RulesChangesUIController>()
            .OpenAll();
    }
}
