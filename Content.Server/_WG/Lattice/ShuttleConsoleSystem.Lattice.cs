using Content.Server._WG.Lattice;
using Content.Shared.Popups;
using Robust.Shared.Audio;
using Robust.Shared.Map;

namespace Content.Server.Shuttles.Systems;

public sealed partial class ShuttleConsoleSystem
{
    [Dependency] private WGLatticeSystem _wgLattice = default!;

    /// <summary>Refuses a jump whose destination lies where FTL drives die, and tells the pilot.</summary>
    private bool WgRefuseLatticeTarget(EntityCoordinates target, EntityUid console, EntityUid actor)
    {
        if (_wgLattice.FtlWorksAt(_transform.ToMapCoordinates(target)))
            return false;

        _popup.PopupEntity(Loc.GetString("wg-lattice-ftl-target-dead"), console, actor, PopupType.Medium);
        _audio.PlayPvs(new SoundPathSpecifier("/Audio/Machines/custom_deny.ogg"), console);
        return true;
    }
}
