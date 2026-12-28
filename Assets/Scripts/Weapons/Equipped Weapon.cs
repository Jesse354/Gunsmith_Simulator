using UnityEngine;

public class EquippedWeapon : MonoBehaviour
{
    public CraftedWeapon CurrentWeapon { get; private set; }

    public void Equip(CraftedWeapon weapon)
    {
        CurrentWeapon = weapon;
    }

    public WeaponData GetCurrentStats()
    {
        return CurrentWeapon != null ? CurrentWeapon.CalculateFinalStats() : null;
    }
}