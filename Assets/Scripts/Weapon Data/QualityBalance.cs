using UnityEngine;

public static class QualityBalance
{
    private static readonly float[] adjustmentByTier =
    { 0f,    -0.10f,  -0.05f, 0f,   0.05f,      0.10f };
    // None   Crude    Rusty  Fair  Maintained  Mythic

    public static float GetAdjustment(Enums.QualityTier tier)
    {
        int index = (int)tier;
        return (index >= 0 && index < adjustmentByTier.Length) ? adjustmentByTier[index] : 0f;
    }
}
