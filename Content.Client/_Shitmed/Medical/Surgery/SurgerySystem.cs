using Content.Shared._Shitmed.Medical.Surgery;
using Robust.Shared.Prototypes;

namespace Content.Client._Shitmed.Medical.Surgery;

public sealed partial class SurgerySystem : SharedSurgerySystem
{
    /// Forge-Change-Start: the autodoc's window lists the surgeries on the client, and the shared list is empty
    [Dependency] private IComponentFactory _factory = default!;
    [Dependency] private IPrototypeManager _protos = default!;

    private readonly List<EntProtoId> _allSurgeries = new();

    public override IReadOnlyList<EntProtoId> AllSurgeries => _allSurgeries;
    /// Forge-Change-End

    public override void Initialize()
    {
        base.Initialize();

        /// Forge-Change-Start
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
        LoadSurgeries();
        /// Forge-Change-End
    }

    /// Forge-Change-Start
    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<EntityPrototype>())
            LoadSurgeries();
    }

    private void LoadSurgeries()
    {
        _allSurgeries.Clear();
        foreach (var entity in _protos.EnumeratePrototypes<EntityPrototype>())
        {
            if (entity.TryComp<SurgeryComponent>(out _, _factory))
                _allSurgeries.Add(entity.ID);
        }
    }
    /// Forge-Change-End
}
