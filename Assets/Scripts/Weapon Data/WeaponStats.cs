using UnityEngine;

/// <summary>
/// Runtime firearm stats computed from a <see cref="CraftedWeapon"/> build.
/// Plain C# object so firing does not allocate ScriptableObject instances.
/// </summary>
[System.Serializable]
public class WeaponStats
{
    public string weaponName;
    public float finalDamage;
    public float finalAccuracy;
    public float finalRange;
    public float finalHandling;
    public float finalVerticalRecoil;
    public float finalHorizontalRecoil;
    public float finalReloadSpeed;
    public int finalRateOfFire;
    public float finalPenValue;
    public float finalPenetration;
    public int finalProjectileCount;
    public int magazineSize;
    public bool isMelee;
    public bool isComplete;
    public Enums.StatusType statusInflicted;

    public static WeaponStats Incomplete(string name)
    {
        return new WeaponStats
        {
            weaponName = name,
            finalAccuracy = 0f,
            finalReloadSpeed = 1f,
            finalRateOfFire = 0,
            magazineSize = 0,
            isComplete = false,
            statusInflicted = Enums.StatusType.None
        };
    }
}
