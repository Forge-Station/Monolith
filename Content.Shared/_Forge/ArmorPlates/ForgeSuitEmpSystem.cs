using Content.Shared._Forge.CCVars;
using Content.Shared.Emp;
using Content.Shared.Examine;
using Content.Shared.Inventory;
using Content.Shared.Movement.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Network;
using Robust.Shared.Timing;

namespace Content.Shared._Forge.ArmorPlates;

/// <summary>
/// An EMP leaves plates alone but knocks out a combat suit's electronics for forge.armor.suit_emp_seconds: its soft
/// shield, servos and specialisations stop working until it comes back. An EMP-hardened suit never takes the pulse.
/// </summary>
public sealed class ForgeSuitEmpSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private MovementSpeedModifierSystem _movementSpeed = default!;
    [Dependency] private INetManager _net = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ForgePlateCarrierComponent, EmpPulseEvent>(OnEmpPulse);
        SubscribeLocalEvent<ForgeSuitEmpDisabledComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<ForgeSuitEmpDisabledComponent, ComponentRemove>(OnRemove);
    }

    /// <summary>Whether this suit's electronics are knocked out.</summary>
    public bool IsOffline(EntityUid suit) =>
        TryComp(suit, out ForgeSuitEmpDisabledComponent? disabled) && _timing.CurTime < disabled.Until;

    private void OnEmpPulse(Entity<ForgePlateCarrierComponent> ent, ref EmpPulseEvent args)
    {
        var seconds = _config.GetCVar(ForgeCCVars.ArmorSuitEmpSeconds);
        if (seconds <= 0f)
            return;

        args.Affected = true;
        var disabled = EnsureComp<ForgeSuitEmpDisabledComponent>(ent);
        var until = _timing.CurTime + TimeSpan.FromSeconds(seconds);
        if (until > disabled.Until)
            disabled.Until = until;
        Dirty(ent, disabled);
        RefreshWearer(ent);
    }

    private void OnExamined(Entity<ForgeSuitEmpDisabledComponent> ent, ref ExaminedEvent args)
    {
        if (_timing.CurTime < ent.Comp.Until)
            args.PushMarkup(Loc.GetString("forge-plate-carrier-examine-emp"));
    }

    private void OnRemove(Entity<ForgeSuitEmpDisabledComponent> ent, ref ComponentRemove args)
    {
        if (!TerminatingOrDeleted(ent))
            RefreshWearer(ent);
    }

    private void RefreshWearer(EntityUid suit)
    {
        if (_inventory.TryGetContainingEntity(suit, out var wearer))
            _movementSpeed.RefreshMovementSpeedModifiers(wearer.Value);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_net.IsClient)
            return;

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<ForgeSuitEmpDisabledComponent>();
        while (query.MoveNext(out var uid, out var disabled))
        {
            if (now >= disabled.Until)
                RemCompDeferred<ForgeSuitEmpDisabledComponent>(uid);
        }
    }
}
