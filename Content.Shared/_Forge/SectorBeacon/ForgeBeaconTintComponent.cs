using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.SectorBeacon;

/// <summary>
/// Colour of a sector beacon's screen and lamps: the claiming company's, or dim grey while it holds nothing.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class ForgeBeaconTintComponent : Component
{
    public static readonly Color Unclaimed = Color.FromHex("#666666");

    [DataField, AutoNetworkedField]
    public Color Color = Unclaimed;
}

[Serializable, NetSerializable]
public enum ForgeBeaconVisualLayers : byte
{
    Screen,
}
