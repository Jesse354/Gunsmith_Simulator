using UnityEngine;

public class InventoryTestHarness : MonoBehaviour
{
    public Attack attack;

    [Header("Core references")]
    public Inventory inventory;
    public EquippedWeapon equippedWeapon;

    [Header("Build A parts")]
    public ReceiverData receiverA;
    public BarrelData barrelA;
    public WeaponPartData magazineA;
    public WeaponPartData testGripA;
    public WeaponPartData testStockA;
    public WeaponPartData testMuzzleA;
    public WeaponPartData testSightA;
    public WeaponPartData testLeftA;
    public WeaponPartData testRightA;
    public WeaponPartData testBottomA;
    public WeaponPartData testTopA;
    public AutoSearData testAutoSearA;

    [Header("Build B parts")]
    public ReceiverData receiverB;
    public BarrelData barrelB;
    public WeaponPartData magazineB;
    public WeaponPartData testGripB;
    public WeaponPartData testStockB;
    public WeaponPartData testMuzzleB;
    public WeaponPartData testSightB;
    public WeaponPartData testLeftB;
    public WeaponPartData testRightB;
    public WeaponPartData testBottomB;
    public WeaponPartData testTopB;
    public AutoSearData testAutoSearB;

    [Header("Test EC")]
    public EffectComponentData testEC;

    void Awake()
    {
        CraftedWeapon weaponA = new CraftedWeapon
        {
            weaponName = "Build A",
            receiver = new CraftedInstance<ReceiverData> { template = receiverA, currentQuality = Enums.QualityTier.Fair },
            barrel = new CraftedInstance<BarrelData> { template = barrelA, currentQuality = Enums.QualityTier.Fair },
            magazine = new CraftedInstance<WeaponPartData> { template = magazineA, currentQuality = Enums.QualityTier.Fair },
            grip = new CraftedInstance<WeaponPartData> { template = testGripA, currentQuality = Enums.QualityTier.Fair },
            stock = new CraftedInstance<WeaponPartData> { template = testStockA, currentQuality = Enums.QualityTier.Fair },
            muzzle = new CraftedInstance<WeaponPartData> { template = testMuzzleA, currentQuality = Enums.QualityTier.Fair },
            sight = new CraftedInstance<WeaponPartData> { template = testSightA, currentQuality = Enums.QualityTier.Fair },
            leftAttachment = new CraftedInstance<WeaponPartData> { template = testLeftA, currentQuality = Enums.QualityTier.Fair},
            rightAttachment = new CraftedInstance<WeaponPartData> { template = testRightA, currentQuality = Enums.QualityTier.Fair},
            bottomAttachment = new CraftedInstance<WeaponPartData> { template = testBottomA, currentQuality = Enums.QualityTier.Fair},
            topAttachment = new CraftedInstance<WeaponPartData> { template = testTopA, currentQuality = Enums.QualityTier.Fair},
            autoSear = testAutoSearA
        };

        CraftedWeapon weaponB = new CraftedWeapon
        {
            weaponName = "Build B",
            receiver = new CraftedInstance<ReceiverData> { template = receiverB, currentQuality = Enums.QualityTier.Fair },
            barrel = new CraftedInstance<BarrelData> { template = barrelB, currentQuality = Enums.QualityTier.Fair },
            magazine = new CraftedInstance<WeaponPartData> { template = magazineB, currentQuality = Enums.QualityTier.Fair },
            grip = new CraftedInstance<WeaponPartData> { template = testGripB, currentQuality = Enums.QualityTier.Fair },
            stock = new CraftedInstance<WeaponPartData> { template = testStockB, currentQuality = Enums.QualityTier.Fair },
            muzzle = new CraftedInstance<WeaponPartData> { template = testMuzzleB, currentQuality = Enums.QualityTier.Fair },
            sight = new CraftedInstance<WeaponPartData> { template = testSightB, currentQuality = Enums.QualityTier.Fair },
            leftAttachment = new CraftedInstance<WeaponPartData> { template = testLeftB, currentQuality = Enums.QualityTier.Fair},
            rightAttachment = new CraftedInstance<WeaponPartData> { template = testRightB, currentQuality = Enums.QualityTier.Fair},
            bottomAttachment = new CraftedInstance<WeaponPartData> { template = testBottomB, currentQuality = Enums.QualityTier.Fair},
            topAttachment = new CraftedInstance<WeaponPartData> { template = testTopB, currentQuality = Enums.QualityTier.Fair},
            autoSear = testAutoSearB
        };

        inventory.AddBuild(weaponA);
        inventory.AddBuild(weaponB);
        inventory.AddEC(testEC, 1);
        SeedReserveAmmo(weaponA);
        SeedReserveAmmo(weaponB);

        equippedWeapon.Equip(inventory.EquipSavedBuild(0));
        LogState("Startup");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            equippedWeapon.Equip(inventory.EquipSavedBuild(0));
            attack.weaponCheck(equippedWeapon);
            LogState("Switched to Build A");
        }
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            equippedWeapon.Equip(inventory.EquipSavedBuild(1));
            attack.weaponCheck(equippedWeapon);
            LogState("Switched to Build B");
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            bool ok = inventory.AttachEC(equippedWeapon.CurrentWeapon, testEC);
            LogState(ok ? "Attached EC" : "Attach FAILED (none free, or no slot room)");
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            bool ok = inventory.DetachEC(equippedWeapon.CurrentWeapon, testEC);
            LogState(ok ? "Detached EC" : "Detach FAILED (not on this weapon)");
        }
    }

    void LogState(string label)
    {
        int poolCount = inventory.ecStacks.Find(s => s.data == testEC)?.count ?? 0;
        string current = equippedWeapon.CurrentWeapon?.weaponName ?? "None";
        string aHasEC = inventory.GetBuild(0).equippedECs.Contains(testEC) ? "YES" : "no";
        string bHasEC = inventory.GetBuild(1).equippedECs.Contains(testEC) ? "YES" : "no";
        bool equippedHasEC = equippedWeapon.CurrentWeapon != null && equippedWeapon.CurrentWeapon.equippedECs.Contains(testEC);

        Debug.Log($"[{label}] Equipped: {current} | Pool: {poolCount} | A has EC: {aHasEC} | B has EC: {bHasEC} | Equipped has EC: {(equippedHasEC ? "YES" : "no")}");
    }

    private void SeedReserveAmmo(CraftedWeapon weapon)
    {
        CaliberData caliber = weapon != null ? weapon.GetCaliber() : null;
        if (caliber == null) return;
        inventory.AddAmmo(caliber, Enums.AmmoType.FMJ, 120);
    }
}