using UnityEngine;

public class EquippedWeapon : MonoBehaviour
{
    public CraftedWeapon CurrentWeapon { get; private set; }

    public void Equip(CraftedWeapon weapon)
    {
        CurrentWeapon = weapon;
        CurrentWeapon?.InvalidateStats();
    }

    public WeaponStats GetCurrentStats()
    {
        return CurrentWeapon != null ? CurrentWeapon.CalculateFinalStats() : null;
    }
}
