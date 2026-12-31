namespace Content.Shared._Forge.Xenoarchaeology;

/// <summary>What an unextracted chain of unlocked nodes is worth; the console and the server read it here.</summary>
public abstract class SharedArtifactResonanceSystem : EntitySystem
{
    /// <summary>What each node past the first adds to the payout.</summary>
    public const float BonusPerNode = 0.2f;

    /// <summary>The chain stops paying more after this many nodes: twice the points.</summary>
    public const int MaxChain = 6;

    public int GetChain(EntityUid artifact)
    {
        return CompOrNull<ArtifactResonanceComponent>(artifact)?.Chain ?? 0;
    }

    public float GetMultiplier(EntityUid artifact) => MultiplierFor(GetChain(artifact));

    public static float MultiplierFor(int chain)
    {
        return 1f + BonusPerNode * Math.Clamp(chain - 1, 0, MaxChain - 1);
    }
}
