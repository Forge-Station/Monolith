using Content.Shared._White;
using Content.Shared._White.Standing;
using Content.Shared.CCVar;
using Robust.Shared.Configuration;

namespace Content.Server.Standing;

public sealed partial class LayingDownSystem : SharedLayingDownSystem
{
    [Dependency] private INetConfigurationManager _cfg = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<CheckAutoGetUpEvent>(OnCheckAutoGetUp);
    }

    private void OnCheckAutoGetUp(CheckAutoGetUpEvent ev, EntitySessionEventArgs args)
    {
        /// Forge-Change-Start: the sender's preference applies to its own body only.
        if (args.SenderSession.AttachedEntity is not { } uid ||
            GetEntity(ev.User) != uid ||
            !TryComp(uid, out LayingDownComponent? layingDown))
        {
            return;
        }
        /// Forge-Change-End

        layingDown.AutoGetUp = _cfg.GetClientCVar(args.SenderSession.Channel, CCVars.AutoGetUp);
        Dirty(uid, layingDown);
    }
}
