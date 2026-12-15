using Content.Shared._Forge.SlotStorage;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.SlotStorage;

[UsedImplicitly]
public sealed class SlotStorageBoundUserInterface : BoundUserInterface
{
    private SlotStorageWindow? _window;

    public SlotStorageBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        // The company safe comes into view and opens in the same tick. The engine then queues this BUI to open
        // twice (from the state and from component startup), and a second window would trip its control assert.
        if (_window != null)
            return;

        _window = this.CreateWindow<SlotStorageWindow>();
        if (EntMan.TryGetComponent(Owner, out MetaDataComponent? meta))
            _window.Title = meta.EntityName;

        _window.OnInsert += () => SendMessage(new SlotStorageInsertMessage());
        _window.OnTake += item => SendMessage(new SlotStorageTakeMessage(item));
        _window.OnRead += item => SendMessage(new SlotStorageReadMessage(item));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is SlotStorageBoundUiState cast)
            _window?.Populate(cast);
    }
}
