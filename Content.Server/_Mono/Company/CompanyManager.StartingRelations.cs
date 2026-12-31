using System.Threading.Tasks;
using Content.Shared._Forge.Company;

namespace Content.Server._Mono.Company;

public sealed partial class CompanyManager
{
    /// <summary>
    /// Applies <see cref="CompanyStartingRelationPrototype"/> entries this database has not seen yet.
    /// A pair that already has a relation keeps it; either way the entry is marked as applied.
    /// </summary>
    private async Task SeedStartingRelations()
    {
        var seeded = await _db.GetCompanySeededRelations();
        foreach (var seed in _proto.EnumeratePrototypes<CompanyStartingRelationPrototype>())
        {
            if (seeded.Contains(seed.ID))
                continue;

            if (seed.Kind != CompanyRelationKind.Neutral
                && GetRelation(seed.First, seed.Second) == CompanyRelationKind.Neutral)
            {
                var otherName = _proto.TryIndex(seed.Second, out var other) ? other.Name : seed.Second.Id;
                await _diplomacy.WaitAsync();
                try
                {
                    await SetRelationUnlocked(seed.First, seed.Second, seed.Kind, null,
                        skipCooldown: true,
                        logMessage: $"Starting {seed.Kind} with {otherName}");
                }
                finally
                {
                    _diplomacy.Release();
                }
            }

            await _db.AddCompanySeededRelation(seed.ID);
        }
    }
}
