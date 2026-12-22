namespace Content.Shared._WF.CustomMarkings;

// Forge: the mood faces of a Protogen. One of each can be worn, and they don't count against the worn limit.
public static partial class CustomMarkingRules
{
    /// <summary>How many mood face placements there are, so also the most mood faces one body wears.</summary>
    public const int FaceCount = CustomMarkingPlacement.FaceTalk - CustomMarkingPlacement.FaceHappy + 1;

    /// <summary>Whether a placement is a Protogen's mood face rather than a place on the body.</summary>
    public static bool IsFace(CustomMarkingPlacement placement)
    {
        return placement is >= CustomMarkingPlacement.FaceHappy and <= CustomMarkingPlacement.FaceTalk;
    }

    /// <summary>How many of these count against the worn limit: all but the mood faces.</summary>
    public static int CountBody(IReadOnlyList<CustomMarking> worn)
    {
        var count = 0;
        foreach (var marking in worn)
        {
            if (!IsFace(marking.Placement))
                count++;
        }

        return count;
    }

    /// <summary>Whether a list has a free place for one more marking with this placement.</summary>
    public static bool HasRoom(IReadOnlyList<CustomMarking> worn, CustomMarkingPlacement placement, int max)
    {
        if (!IsFace(placement))
            return CountBody(worn) < max;

        foreach (var marking in worn)
        {
            if (marking.Placement == placement)
                return false;
        }

        return true;
    }

    /// <summary>Whether a marking can be put on: a mood face always can, as it takes the place of the one before it.</summary>
    public static bool CanPutOn(IReadOnlyList<CustomMarking> worn, CustomMarkingPlacement placement, int max)
    {
        return IsFace(placement) || HasRoom(worn, placement, max);
    }

    /// <summary>Puts a marking on if it can be. Returns whether it was.</summary>
    public static bool PutOn(List<CustomMarking> worn, CustomMarking marking, int max)
    {
        if (!CanPutOn(worn, marking.Placement, max))
            return false;

        worn.Add(marking);
        KeepOneFace(worn, marking);
        return true;
    }

    private static void KeepOneFace(List<CustomMarking> worn, CustomMarking keep)
    {
        if (IsFace(keep.Placement))
            worn.RemoveAll(marking => marking.Placement == keep.Placement && marking != keep);
    }
}
