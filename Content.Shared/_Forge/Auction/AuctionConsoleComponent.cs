using Robust.Shared.Audio;

namespace Content.Shared._Forge.Auction;

/// <summary>
/// A terminal of the sector auction. Every terminal sees the same lots; a terminal lists items from the cargo
/// pallets near it on its own grid and delivers bought or returned lots onto a free pallet near it,
/// so it works the same on a station and on a player's shuttle.
/// </summary>
[RegisterComponent]
public sealed partial class AuctionConsoleComponent : Component
{
    /// <summary>
    /// Tile radius around the terminal in which cargo pallets of its grid are used.
    /// </summary>
    [DataField]
    public float PalletDistance = 8f;

    [DataField]
    public SoundSpecifier ConfirmSound = new SoundPathSpecifier("/Audio/Effects/Cargo/ping.ogg");

    [DataField]
    public SoundSpecifier DenySound = new SoundPathSpecifier("/Audio/Effects/Cargo/buzz_two.ogg");
}
