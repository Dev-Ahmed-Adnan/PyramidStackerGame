using System;

/// <summary>What happened when a block was dropped, measured along one axis.</summary>
public struct SliceResult
{
    public bool Missed;
    public bool Perfect;
    public float Size;       // size of the part that stays
    public float Center;     // centre of the part that stays
    public float CutSize;    // size of the part that falls (0 = nothing was cut)
    public float CutCenter;  // centre of the part that falls
}

/// <summary>Pure slicing logic. No scene objects, so it is easy to test and reuse.</summary>
public static class SliceMath
{
    // Slivers thinner than this are unplayable, so they count as a miss.
    private const float MinKeptSize = 0.1f;

    public static SliceResult Slice(float center, float size, float supportCenter, float supportSize, float perfectTolerance)
    {
        float offset = center - supportCenter;

        if (Math.Abs(offset) <= perfectTolerance)
            return new SliceResult { Perfect = true, Size = size, Center = supportCenter };

        // A block may sit anywhere on the step below. Only the part past the edge is cut.
        float overhang = Math.Abs(offset) + size / 2f - supportSize / 2f;
        if (overhang <= 0f)
            return new SliceResult { Size = size, Center = center };

        float keptSize = size - overhang;
        if (keptSize < MinKeptSize)
            return new SliceResult { Missed = true };

        int side = Math.Sign(offset);
        float keptCenter = center - side * overhang / 2f;

        return new SliceResult
        {
            Size = keptSize,
            Center = keptCenter,
            CutSize = overhang,
            CutCenter = keptCenter + side * (keptSize + overhang) / 2f
        };
    }

    /// <summary>Size of the next layer, shrinking evenly towards the top of the pyramid.</summary>
    public static float NextLayerSize(float currentSize, float topSize, int layersLeft)
    {
        if (currentSize <= topSize || layersLeft < 1) return currentSize;
        return currentSize - (currentSize - topSize) / layersLeft;
    }
}
