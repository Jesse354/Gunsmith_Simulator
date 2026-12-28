using UnityEngine;

[CreateAssetMenu(fileName = "NewCaliber", menuName = "Hell Razer/Weapons/Caliber Data")]
public class CaliberData : ScriptableObject
{
    [Header("Caliber Identity")]
    public string caliberName = ".308";

    [Header("Base Ballistics")]
    public float baseVerticalRecoil = 22f;
    public float baseHorizontalRecoil = 15f;
    public float baseAccuracy = 95f;           
    public float baseDamage = 450f;
    public float armorPen = 25f; // Percentage of armor ignored
    public float penValue = float.PositiveInfinity; // How far the round will go after hitting a target before stopping; dependant on target penetration resist.
    public float range = 400f;
    public float maxRateOfFire = 600f;
    public int projectiles = 1;
    public bool isSpreadAmmo = false;
    public bool isSubsonic = false;
    
    [Header("Standard Magazine Capacity")]
    public int standardMagCap = 20;
}