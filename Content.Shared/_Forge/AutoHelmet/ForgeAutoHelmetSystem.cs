using Content.Shared._Forge.ArmorPlates;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Examine;
using Content.Shared.Inventory;
using Content.Shared.Popups;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Timing;

namespace Content.Shared._Forge.AutoHelmet;

/// <summary>Raises the helmet of a <see cref="ForgeAutoHelmetComponent"/> suit when its wearer is hit in the head.</summary>
public sealed class ForgeAutoHelmetSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ForgeSuitEmpSystem _emp = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ToggleableClothingSystem _toggleable = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ForgeAutoHelmetComponent, ExaminedEvent>(OnExamined);
    }

    /// <summary>
    /// Call before a hit on the head goes to the worn armour. A direct call, because the helmet must be on before the hit
    /// is relayed to what the body wears.
    /// </summary>
    public void OnHeadHit(EntityUid body)
    {
        if (!_net.IsServer || !_inventory.TryGetSlotEntity(body, "outerClothing", out var suit) ||
            !TryComp(suit, out ForgeAutoHelmetComponent? helmet) || _timing.CurTime < helmet.ReadyAt ||
            _emp.IsOffline(suit.Value) || !_toggleable.TryRaiseHelmet(body, suit.Value))
            return;

        helmet.ReadyAt = _timing.CurTime + helmet.Cooldown;
        _audio.PlayPvs(helmet.Sound, body);
        _popup.PopupEntity(Loc.GetString("forge-auto-helmet-popup"), body, body, PopupType.MediumCaution);
    }

    private void OnExamined(Entity<ForgeAutoHelmetComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("forge-auto-helmet-examine", ("seconds", (int) ent.Comp.Cooldown.TotalSeconds)));
    }
}
