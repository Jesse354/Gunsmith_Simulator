using UnityEngine;

public class WeaponTestHarness : MonoBehaviour
{
    [Header("Assign your test assets here")]
    public ReceiverData testReceiver;
    public BarrelData testBarrel;
    public WeaponPartData testMagazine;
    public WeaponPartData testGrip;
    public WeaponPartData testStock;
    public WeaponPartData testMuzzle;
    public WeaponPartData testSight;
    public WeaponPartData testLeft;
    public WeaponPartData testRight;
    public WeaponPartData testBottom;
    public WeaponPartData testTop;
    public AutoSearData testAutoSear;

    public EquippedWeapon equippedWeapon;

    void Awake()
    {
        CraftedWeapon weapon = new CraftedWeapon
        {
            weaponName = "Test Weapon",
            receiver = new CraftedInstance<ReceiverData> { template = testReceiver, currentQuality = Enums.QualityTier.Fair },
            barrel = new CraftedInstance<BarrelData> { template = testBarrel, currentQuality = Enums.QualityTier.Fair },
            magazine = new CraftedInstance<WeaponPartData> { template = testMagazine, currentQuality = Enums.QualityTier.Fair },
            grip = new CraftedInstance<WeaponPartData> { template = testGrip, currentQuality = Enums.QualityTier.Fair },
            stock = new CraftedInstance<WeaponPartData> { template = testStock, currentQuality = Enums.QualityTier.Fair },
            muzzle = new CraftedInstance<WeaponPartData> { template = testMuzzle, currentQuality = Enums.QualityTier.Fair },
            sight = new CraftedInstance<WeaponPartData> { template = testSight, currentQuality = Enums.QualityTier.Fair },
            leftAttachment = new CraftedInstance<WeaponPartData> { template = testLeft, currentQuality = Enums.QualityTier.Fair},
            rightAttachment = new CraftedInstance<WeaponPartData> { template = testRight, currentQuality = Enums.QualityTier.Fair},
            bottomAttachment = new CraftedInstance<WeaponPartData> { template = testBottom, currentQuality = Enums.QualityTier.Fair},
            topAttachment = new CraftedInstance<WeaponPartData> { template = testTop, currentQuality = Enums.QualityTier.Fair},
            autoSear = testAutoSear
        };

        equippedWeapon.Equip(weapon);

        WeaponStats result = weapon.CalculateFinalStats();

        Debug.Log($"Weapon: {result.weaponName}");
        Debug.Log($"Damage: {result.finalDamage}");
        Debug.Log($"Accuracy: {result.finalAccuracy}");
        Debug.Log($"Range: {result.finalRange}");
        Debug.Log($"Rate of Fire: {result.finalRateOfFire}");
        Debug.Log($"Armor Penetration: {result.finalPenetration}%");
        Debug.Log($"Vertical Recoil: {result.finalVerticalRecoil}");
        Debug.Log($"Horizontal Recoil: {result.finalHorizontalRecoil}");
        Debug.Log($"Handling: {result.finalHandling}");
        Debug.Log($"Reload Speed: {result.finalReloadSpeed}");
        Debug.Log($"Magazine Size: {result.magazineSize}");
        Debug.Log($"Overall Quality: {weapon.GetOverallQuality()}");
    }

    void Start()
    {
        
    }
}
