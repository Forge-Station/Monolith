using Content.Shared.Clothing.Components;
using Content.Shared.PDA;

namespace Content.Server._NF.Shipyard.Systems;

public sealed partial class ShipyardSystem
{
    /// <summary>
    /// PDAs do not travel with a saved ship: every one aboard is deleted, along with whatever is slotted into it.
    /// Borg chassis and AI brains also have <see cref="PdaComponent"/>, so only wearable ones count.
    /// </summary>
    private void RemoveShipPdas(EntityUid grid)
    {
        var pdas = new List<EntityUid>();
        var query = AllEntityQuery<PdaComponent, ClothingComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out _, out var xform))
        {
            if (xform.GridUid == grid)
                pdas.Add(uid);
        }

        foreach (var pda in pdas)
        {
            Del(pda);
        }
    }
}
