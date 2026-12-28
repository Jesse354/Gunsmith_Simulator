using UnityEngine;

[CreateAssetMenu(fileName = "WeaponData", menuName = "Scriptable Objects/WeaponData")]
public class WeaponData : ScriptableObject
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
}
