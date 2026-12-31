using Content.Shared._Forge.Genetics;
using Content.Shared.Containers.ItemSlots;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Genetics.UI;

[UsedImplicitly]
public sealed class GeneticsConsoleBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private GeneticsConsoleWindow? _window;

    public GeneticsConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<GeneticsConsoleWindow>();
        _window.Title = Loc.GetString("genetics-console-title");

        _window.EjectButton.OnPressed += _ =>
            SendMessage(new GeneticsConsoleActionMessage(GeneticsConsoleAction.Eject));
        _window.TubeButton.OnPressed += _ => SendMessage(new ItemSlotButtonPressedEvent("tube"));
        _window.OnPrint += geneId =>
            SendMessage(new GeneticsConsoleActionMessage(GeneticsConsoleAction.Print, geneId));
        _window.OnDeactivate += geneId =>
            SendMessage(new GeneticsConsoleActionMessage(GeneticsConsoleAction.Deactivate, geneId));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is GeneticsConsoleBoundUserInterfaceState cast)
            _window?.Populate(cast);
    }
}
