using System.IO;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Server.Popups;
using Content.Server._Forge.Persistence;
using Content.Server._Mono.Company;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared._Forge.SlotStorage;
using Content.Shared.GameTicking;
using Content.Shared.Timing.Components;
using Content.Shared.Timing.Systems;
using Robust.Shared.Containers;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Company;

/// <summary>
/// One safe per company. Items are written to the database, so they are still there next shift.
/// The safe is a list of slots, one item or stack each. The slot count is stored with the items;
/// <see cref="TryResize"/> is how a later upgrade grows it.
/// </summary>
public sealed class CompanyVaultSystem : EntitySystem
{
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private CompanyManager _companies = default!;
    [Dependency] private SharedSlotStorageSystem _slots = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private MapLoaderSystem _loader = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private UseDelaySystem _useDelay = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private RoundPersistenceSystem _roundPersistence = default!;

    private readonly Dictionary<string, EntityUid> _vaults = new();
    private readonly Dictionary<string, int> _sizes = new();
    private readonly Dictionary<string, SemaphoreSlim> _gates = new();
    private readonly HashSet<EntityUid> _toNullspace = new();
    private bool _shuttingDown;

    public override void Initialize()
    {
        SubscribeLocalEvent<CompanyVaultComponent, EntInsertedIntoContainerMessage>(OnInserted);
        SubscribeLocalEvent<CompanyVaultComponent, EntRemovedFromContainerMessage>(OnRemoved);
        SubscribeLocalEvent<CompanyVaultComponent, BoundUIClosedEvent>(OnUiClosed);
        SubscribeLocalEvent<CompanyVaultComponent, SlotStorageLockedEvent>(OnLockedCheck);
        // Broadcast: a guard for anything that reaches the container without going through the slot list.
        SubscribeLocalEvent<ContainerIsInsertingAttemptEvent>(OnInsertAttempt);
        SubscribeLocalEvent<ContainerIsRemovingAttemptEvent>(OnRemoveAttempt);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnCleanup);
        _ = LoadSizes();
    }

    public int GetSlots(string companyId)
    {
        return _sizes.TryGetValue(companyId, out var slots) ? slots : CompanyOrgLimits.VaultSlots;
    }

    public async Task Open(EntityUid actor, ICommonSession session, string companyId)
    {
        // Members without the safe permission cannot open it at all.
        if (!IsMember(session, companyId) || !_companies.HasPermission(session, companyId, CompanyPermission.Vault))
        {
            _popup.PopupEntity(Loc.GetString("company-vault-denied"), actor, actor);
            return;
        }

        var gate = Gate(companyId);
        await gate.WaitAsync();
        try
        {
            if (!_vaults.TryGetValue(companyId, out var vault) || !Exists(vault))
            {
                vault = Spawn("CompanyVault", MapCoordinates.Nullspace);
                var comp = EnsureComp<CompanyVaultComponent>(vault);
                comp.CompanyId = companyId;
                comp.Restoring = true;
                var record = await _db.GetCompanyVault(companyId);
                comp.Slots = record.Width;
                _slots.SetSlots(vault, record.Width);
                _sizes[companyId] = record.Width;
                Restore(vault, comp, record.Items);
                comp.Restoring = false;
                _vaults[companyId] = vault;
            }

            var vaultComp = Comp<CompanyVaultComponent>(vault);
            if (vaultComp.OpenedBy is { } opener && opener != actor && Exists(opener))
            {
                _popup.PopupEntity(Loc.GetString("company-vault-busy"), actor, actor);
                return;
            }

            vaultComp.Writable = true;
            _transform.SetCoordinates(vault, new EntityCoordinates(actor, Vector2.Zero));
            vaultComp.OpenedBy = actor;
            _ui.OpenUi(vault, SlotStorageUiKey.Key, actor);
            if (!vaultComp.Writable)
                _popup.PopupEntity(Loc.GetString("company-vault-readonly"), actor, actor);
        }
        catch (Exception ex)
        {
            Log.Error($"Failed to open the company vault for {companyId}: {ex}");
            if (Exists(actor))
                _popup.PopupEntity(Loc.GetString("company-vault-failed"), actor, actor);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Changes how many slots the safe has. Items already inside stay, even past a smaller count.
    /// A later company upgrade calls this.
    /// </summary>
    public async Task<bool> TryResize(string companyId, int slots)
    {
        slots = Math.Clamp(slots, 1, CompanyOrgLimits.VaultSlotsMax);

        var gate = Gate(companyId);
        await gate.WaitAsync();
        try
        {
            if (_vaults.TryGetValue(companyId, out var vault) &&
                Exists(vault) &&
                TryComp(vault, out CompanyVaultComponent? comp))
            {
                comp.Slots = slots;
                _slots.SetSlots(vault, slots);
                var items = ReadItems(vault);
                items.AddRange(comp.Unloaded);
                _sizes[companyId] = slots;
                await _db.SetCompanyVault(companyId, slots, 1, items);
                return true;
            }

            var record = await _db.GetCompanyVault(companyId);
            _sizes[companyId] = slots;
            await _db.SetCompanyVault(companyId, slots, 1, record.Items);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error($"Failed to resize the company vault for {companyId}: {ex}");
            return false;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task LoadSizes()
    {
        try
        {
            foreach (var proto in _prototypes.EnumeratePrototypes<CompanyPrototype>())
            {
                if (proto.ID == "None")
                    continue;

                var record = await _db.GetCompanyVault(proto.ID);
                _sizes[proto.ID] = record.Width;
            }
        }
        catch (Exception ex)
        {
            Log.Error($"Failed to load company vault sizes: {ex}");
        }
    }

    private void OnInserted(EntityUid uid, CompanyVaultComponent comp, EntInsertedIntoContainerMessage args)
    {
        OnContentsChanged(uid, comp, args);
    }

    private void OnRemoved(EntityUid uid, CompanyVaultComponent comp, EntRemovedFromContainerMessage args)
    {
        OnContentsChanged(uid, comp, args);
    }

    private void OnContentsChanged(EntityUid uid, CompanyVaultComponent comp, ContainerModifiedMessage args)
    {
        if (comp.Restoring || _shuttingDown || args.Container.ID != SlotStorageComponent.ContainerId)
            return;

        _ = Save(uid, comp);
    }

    private void OnLockedCheck(EntityUid uid, CompanyVaultComponent comp, ref SlotStorageLockedEvent args)
    {
        if (!comp.Writable && !comp.Restoring)
            args.Locked = true;
    }

    private void OnUiClosed(EntityUid uid, CompanyVaultComponent comp, BoundUIClosedEvent args)
    {
        if (!SlotStorageUiKey.Key.Equals(args.UiKey) || args.Actor != comp.OpenedBy)
            return;

        comp.OpenedBy = null;
        comp.Writable = false;
        // Not moved here: the UI system is still closing this window. SetMapCoordinates cannot take nullspace.
        _toNullspace.Add(uid);
    }

    public override void Update(float frameTime)
    {
        if (_toNullspace.Count == 0)
            return;

        foreach (var uid in _toNullspace)
        {
            // Opened again before this tick: it stays with whoever has it now.
            if (TryComp(uid, out CompanyVaultComponent? comp) && comp.OpenedBy == null)
                _transform.DetachEntity(uid, Transform(uid));
        }

        _toNullspace.Clear();
    }

    private void OnCleanup(RoundRestartCleanupEvent ev)
    {
        _shuttingDown = true;
        foreach (var (company, vault) in _vaults)
        {
            if (!TryComp(vault, out CompanyVaultComponent? comp))
                continue;

            var items = ReadItems(vault);
            items.AddRange(comp.Unloaded);
            _ = _db.SetCompanyVault(company, comp.Slots, 1, items);
        }
    }

    private async Task Save(EntityUid uid, CompanyVaultComponent comp)
    {
        var gate = Gate(comp.CompanyId);
        await gate.WaitAsync();
        try
        {
            if (!Exists(uid) || comp.Restoring || _shuttingDown)
                return;

            var items = ReadItems(uid);
            items.AddRange(comp.Unloaded);
            _sizes[comp.CompanyId] = comp.Slots;
            await _db.SetCompanyVault(comp.CompanyId, comp.Slots, 1, items);
        }
        catch (Exception ex)
        {
            Log.Error($"Failed to save the company vault for {comp.CompanyId}: {ex}");
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Puts saved items back. Everything goes in, even past the slot count or a bag saved back when the safe
    /// was a grid: the company can take those out, but not put them back.
    /// </summary>
    private void Restore(EntityUid vault, CompanyVaultComponent comp, List<string> items)
    {
        comp.Unloaded.Clear();
        if (!TryComp<SlotStorageComponent>(vault, out var storage))
            return;

        foreach (var data in items)
        {
            try
            {
                using var reader = new StringReader(data);
                if (!_loader.TryLoadEntity(reader, "company vault", out var loaded))
                {
                    comp.Unloaded.Add(data);
                    continue;
                }

                var item = loaded.Value.Owner;
                if (!_roundPersistence.CleanItem(item))
                    continue;

                ClearCooldowns(item);
                if (!_slots.InsertRestored((vault, storage), item))
                {
                    QueueDel(item);
                    comp.Unloaded.Add(data);
                }
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to load an item into the company vault: {ex}");
                comp.Unloaded.Add(data);
            }
        }
    }

    private List<string> ReadItems(EntityUid vault)
    {
        var list = new List<string>();
        if (!TryComp<SlotStorageComponent>(vault, out var storage))
            return list;

        foreach (var item in storage.Container.ContainedEntities)
        {
            try
            {
                using var writer = new StringWriter();
                _loader.TrySaveEntity(item, writer);
                var text = writer.ToString();
                if (!string.IsNullOrWhiteSpace(text))
                    list.Add(text);
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to save {ToPrettyString(item)} from the company vault: {ex}");
            }
        }

        return list;
    }

    private void ClearCooldowns(EntityUid item)
    {
        if (TryComp<UseDelayComponent>(item, out var delay))
        {
            foreach (var id in delay.Delays.Keys)
                _useDelay.CancelDelay((item, delay), id);
        }

        var children = Transform(item).ChildEnumerator;
        while (children.MoveNext(out var child))
            ClearCooldowns(child);
    }

    private void OnInsertAttempt(ContainerIsInsertingAttemptEvent args)
    {
        if (args.Cancelled || !TryGetVault(args.Container.Owner, out var vault))
            return;

        if (IsReadOnly(vault.Comp))
        {
            args.Cancel();
            return;
        }

        // The blacklist only sees the item itself; this also stops a disk inside a device, now or later.
        if (vault.Comp.Restoring || !_roundPersistence.HasForbidden(args.EntityUid))
            return;

        args.Cancel();
        if (args.Container.Owner == vault.Owner && vault.Comp.OpenedBy is { } opener)
            _popup.PopupEntity(Loc.GetString("slot-storage-refused"), opener, opener);
    }

    private void OnRemoveAttempt(ContainerIsRemovingAttemptEvent args)
    {
        if (args.Cancelled || !TryGetVault(args.Container.Owner, out var vault) || !IsReadOnly(vault.Comp))
            return;

        args.Cancel();
    }

    private bool IsReadOnly(CompanyVaultComponent vault)
    {
        return !vault.Writable && !vault.Restoring && !_shuttingDown;
    }

    /// <summary>The vault this entity is, or is somewhere inside of.</summary>
    private bool TryGetVault(EntityUid uid, out Entity<CompanyVaultComponent> found)
    {
        found = default;
        var current = uid;
        for (var guard = 0; guard < 8 && current.IsValid(); guard++)
        {
            if (TryComp<CompanyVaultComponent>(current, out var vault))
            {
                found = (current, vault);
                return true;
            }

            var parent = Transform(current).ParentUid;
            if (parent == current)
                break;

            current = parent;
        }

        return false;
    }

    private bool IsMember(ICommonSession session, string companyId)
    {
        if (!_companies.TryGetCharacterContext(session.UserId, out var slot, out _))
            return false;

        var member = _companies.GetMemberForCharacter(session.UserId, slot);
        return member != null && member.Value.Company == companyId;
    }

    private SemaphoreSlim Gate(string companyId)
    {
        if (!_gates.TryGetValue(companyId, out var gate))
        {
            gate = new SemaphoreSlim(1, 1);
            _gates[companyId] = gate;
        }

        return gate;
    }
}
