using Content.Shared._Forge.ArmorPlates;
using Content.Shared.Verbs;
using Robust.Client.Player;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._Forge.ArmorPlates;

/// <summary>
/// The plate window: opened from the carrier's "Plates" examine verb or the wearer's action, showing a body doll and
/// every slot.
/// </summary>
public sealed class ForgePlateUiSystem : EntitySystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IGameTiming _timing = default!;

    private ForgePlateWindow? _window;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ForgePlateCarrierComponent, GetVerbsEvent<ExamineVerb>>(OnExamineVerbs);
        SubscribeLocalEvent<ForgePlateCarrierComponent, ForgeOpenPlatesActionEvent>(OnOpenAction);
    }

    private void OnOpenAction(Entity<ForgePlateCarrierComponent> ent, ref ForgeOpenPlatesActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        if (!_timing.IsFirstTimePredicted)
            return;

        // The button toggles: a second press closes the window.
        if (_window != null)
        {
            _window.Close();
            return;
        }

        Open(ent);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _window?.Close();
        _window = null;
    }

    private void OnExamineVerbs(Entity<ForgePlateCarrierComponent> ent, ref GetVerbsEvent<ExamineVerb> args)
    {
        if (!args.CanInteract && !args.CanAccess)
            return;

        var target = ent.Owner;
        args.Verbs.Add(new ExamineVerb
        {
            Text = Loc.GetString("forge-plate-ui-verb"),
            Message = Loc.GetString("forge-plate-ui-verb-message"),
            Category = VerbCategory.Examine,
            Icon = new SpriteSpecifier.Rsi(new ResPath("_Mono/Clothing/ArmorPlate/armor_plates.rsi"), "blunt_slash"),
            ClientExclusive = true,
            Act = () => Open(target),
        });
    }

    public void Open(EntityUid carrier)
    {
        _window?.Close();
        _window = new ForgePlateWindow(EntityManager, _player, carrier);
        _window.OnClose += () => _window = null;
        _window.OnSlotPressed += (target, zone, insert) =>
            RaiseNetworkEvent(new ForgePlateSlotRequestEvent(GetNetEntity(target), zone, insert));
        _window.OpenCentered();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        _window?.Refresh();
    }
}
