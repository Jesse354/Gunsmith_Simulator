using UnityEngine;

public static class ArmorDamageCalculator
{
    // Armor can never block more than 90% of a hit, so nothing is ever fully immune.
    private const float MaxArmorReduction = 0.9f;

    // Takes the incoming hit and the target's armor, and returns the damage that actually lands.
    public static float ApplyArmor(DamageInfo info, float armorRating)
    {
        // Armor pen shaves off a percentage of the target's armor (90 pen removes 90% of it).
        float effectiveArmor = armorRating - (armorRating * (info.armorPen / 100f));

        // Turn armor into a 0-to-0.9 "fraction blocked", so it can't go negative or past the cap.
        float reduction = Mathf.Clamp(effectiveArmor / 100f, 0f, MaxArmorReduction);

        // Whatever fraction isn't blocked gets through.
        return info.damage * (1f - reduction);
    }
}