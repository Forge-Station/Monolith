using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.ShowRoleInformation;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ShowRoleInformationComponent : Component
{
    /// <summary>
    /// Null when the component was added at runtime without data. Has to be nullable,
    /// or a saved entity carrying it cannot be loaded back.
    /// </summary>
    [DataField("window", required: true), AutoNetworkedField]
    public ProtoId<ShowRoleInformationWindowData>? Window;

    [DataField("skipWindows"), AutoNetworkedField]
    public HashSet<ProtoId<ShowRoleInformationWindowData>> SkipWindows = [];

    [DataField("duration"), AutoNetworkedField]
    public float Duration = 15;
}
