using Content.Shared._Forge.SlotStorage;
using Content.Shared.Paper;
using Content.Shared.Stacks;
using Content.Shared.Storage;
using Robust.Shared.Containers;

namespace Content.Server._Forge.SlotStorage;

public sealed class SlotStorageSystem : SharedSlotStorageSystem
{
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private PaperSystem _paper = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SlotStorageComponent, EntInsertedIntoContainerMessage>(OnContainerChanged);
        SubscribeLocalEvent<SlotStorageComponent, EntRemovedFromContainerMessage>(OnContainerChanged);
        SubscribeLocalEvent<SlotStorageComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<SlotStorageComponent, BoundUIClosedEvent>(OnUiClosed);
        SubscribeLocalEvent<SlotStorageComponent, SlotStorageInsertMessage>(OnInsertMessage);
        SubscribeLocalEvent<SlotStorageComponent, SlotStorageTakeMessage>(OnTakeMessage);
        SubscribeLocalEvent<SlotStorageComponent, SlotStorageReadMessage>(OnReadMessage);
    }

    private void OnContainerChanged(Entity<SlotStorageComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID == SlotStorageComponent.ContainerId)
            UpdateUi(ent);
    }

    private void OnContainerChanged(Entity<SlotStorageComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID == SlotStorageComponent.ContainerId)
            UpdateUi(ent);
    }

    private void OnUiOpened(Entity<SlotStorageComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (!SlotStorageUiKey.Key.Equals(args.UiKey))
            return;

        _appearance.SetData(ent, StorageVisuals.Open, true);
        UpdateUi(ent);
    }

    private void OnUiClosed(Entity<SlotStorageComponent> ent, ref BoundUIClosedEvent args)
    {
        if (!SlotStorageUiKey.Key.Equals(args.UiKey) || _ui.IsUiOpen(ent.Owner, SlotStorageUiKey.Key))
            return;

        _appearance.SetData(ent, StorageVisuals.Open, false);
    }

    private void OnInsertMessage(Entity<SlotStorageComponent> ent, ref SlotStorageInsertMessage args)
    {
        if (Hands.GetActiveItem(args.Actor) is not { } held)
        {
            Popup.PopupEntity(Loc.GetString("slot-storage-empty-hand"), args.Actor, args.Actor);
            return;
        }

        TryInsert(ent, held, args.Actor, fromUi: true);
    }

    private void OnTakeMessage(Entity<SlotStorageComponent> ent, ref SlotStorageTakeMessage args)
    {
        if (TryGetEntity(args.Item, out var item))
            TryTake(ent, item.Value, args.Actor, fromUi: true);
    }

    private void OnReadMessage(Entity<SlotStorageComponent> ent, ref SlotStorageReadMessage args)
    {
        if (TryGetEntity(args.Item, out var item) && ent.Comp.Container.Contains(item.Value))
            _paper.TryOpenReadUi(item.Value, args.Actor);
    }

    protected override void ContentsChanged(Entity<SlotStorageComponent> ent)
    {
        UpdateUi(ent);
    }

    public void UpdateUi(Entity<SlotStorageComponent> ent)
    {
        if (TerminatingOrDeleted(ent) || !_ui.IsUiOpen(ent.Owner, SlotStorageUiKey.Key))
            return;

        var state = new SlotStorageBoundUiState
        {
            Slots = ent.Comp.Slots,
            Locked = IsLocked(ent, null),
        };

        foreach (var item in ent.Comp.Container.ContainedEntities)
        {
            var meta = MetaData(item);
            state.Entries.Add(new SlotStorageEntry
            {
                Item = GetNetEntity(item),
                Name = meta.EntityName,
                Prototype = meta.EntityPrototype?.ID,
                Count = TryComp<StackComponent>(item, out var stack) ? stack.Count : 1,
                Readable = HasComp<PaperComponent>(item),
            });
        }

        _ui.SetUiState(ent.Owner, SlotStorageUiKey.Key, state);
    }
}
