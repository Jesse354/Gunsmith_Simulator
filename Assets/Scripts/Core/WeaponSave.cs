using UnityEngine;

public static class WeaponSave
{
    public static WeaponRecord ToRecord(CraftedWeapon weapon)
    {
        var rec = new WeaponRecord();
        if (weapon == null) return rec;
        rec.instanceId = weapon.instanceId;
        rec.weaponName = weapon.weaponName;
        rec.currentAmmoInMag = weapon.currentAmmoInMag;
        rec.receiverId = Id(weapon.receiver);
        rec.barrelId = Id(weapon.barrel);
        rec.magazineId = Id(weapon.magazine);
        rec.gripId = Id(weapon.grip);
        rec.stockId = Id(weapon.stock);
        rec.sightId = Id(weapon.sight);
        rec.muzzleId = Id(weapon.muzzle);
        rec.topId = Id(weapon.topAttachment);
        rec.bottomId = Id(weapon.bottomAttachment);
        rec.leftId = Id(weapon.leftAttachment);
        rec.rightId = Id(weapon.rightAttachment);
        rec.ammoTypeId = Id(weapon.ammoType);
        rec.hasAutoSear = weapon.hasAutoSear;
        rec.quality = (int)weapon.GetOverallQuality();
        if (weapon.equippedECs != null)
        {
            foreach (var ec in weapon.equippedECs)
                if (ec != null) rec.ecIds.Add(RuntimePartLibrary.IdOf(ec));
        }
        return rec;
    }

    public static CraftedWeapon FromRecord(WeaponRecord rec)
    {
        var weapon = new CraftedWeapon();
        if (rec == null) return weapon;
        if (!string.IsNullOrEmpty(rec.instanceId)) weapon.instanceId = rec.instanceId;
        weapon.weaponName = rec.weaponName;
        weapon.currentAmmoInMag = rec.currentAmmoInMag;
        RuntimePartLibrary lib = RuntimePartLibrary.Instance;
        if (lib == null) return weapon;

        weapon.receiver = Make(lib.GetReceiver(rec.receiverId), rec.quality);
        weapon.barrel = Make(lib.GetBarrel(rec.barrelId), rec.quality);
        weapon.magazine = MakePart(lib.GetPart(rec.magazineId), rec.quality);
        weapon.grip = MakePart(lib.GetPart(rec.gripId), rec.quality);
        weapon.stock = MakePart(lib.GetPart(rec.stockId), rec.quality);
        weapon.sight = MakePart(lib.GetPart(rec.sightId), rec.quality);
        weapon.muzzle = MakePart(lib.GetPart(rec.muzzleId), rec.quality);
        weapon.topAttachment = MakePart(lib.GetPart(rec.topId), rec.quality);
        weapon.bottomAttachment = MakePart(lib.GetPart(rec.bottomId), rec.quality);
        weapon.leftAttachment = MakePart(lib.GetPart(rec.leftId), rec.quality);
        weapon.rightAttachment = MakePart(lib.GetPart(rec.rightId), rec.quality);
        weapon.ammoType = MakePart(lib.GetPart(rec.ammoTypeId), rec.quality);
        if (rec.hasAutoSear && lib.catalog != null)
            weapon.autoSear = lib.catalog.autoSear;
        if (rec.ecIds != null)
        {
            foreach (var id in rec.ecIds)
            {
                EffectComponentData ec = lib.GetEc(id);
                if (ec != null) weapon.equippedECs.Add(ec);
            }
        }
        weapon.InvalidateStats();
        return weapon;
    }

    public static CraftedWeapon BuildStarterPistol()
    {
        RuntimePartLibrary lib = RuntimePartLibrary.Instance;
        if (lib == null) return null;
        var weapon = new CraftedWeapon { weaponName = "Shop 9mm" };
        weapon.receiver = Make(lib.GetReceiver("9mm_Receiver"), (int)Enums.QualityTier.Fair);
        weapon.barrel = Make(lib.GetBarrel("R_Short_OneInNine_Fair"), (int)Enums.QualityTier.Fair);
        weapon.magazine = MakePart(lib.GetPart("Standard Magazine"), (int)Enums.QualityTier.Fair);
        weapon.grip = MakePart(lib.GetPart("Standard Grip"), (int)Enums.QualityTier.Fair);
        weapon.stock = MakePart(lib.GetPart("Fixed Stock"), (int)Enums.QualityTier.Fair);
        weapon.sight = MakePart(lib.GetPart("Holographic"), (int)Enums.QualityTier.Fair);
        weapon.muzzle = MakePart(lib.GetPart("Thread Protector"), (int)Enums.QualityTier.Fair);
        weapon.ammoType = MakePart(lib.GetPart("FMJ"), (int)Enums.QualityTier.Fair);
        weapon.InvalidateStats();
        WeaponStats stats = weapon.CalculateFinalStats();
        if (stats != null && stats.isComplete)
            weapon.currentAmmoInMag = stats.magazineSize;
        return weapon;
    }

    public static WeaponStats PreviewStats(CraftedWeapon weapon)
    {
        if (weapon == null) return WeaponStats.Incomplete("None");
        weapon.InvalidateStats();
        return weapon.CalculateFinalStats();
    }

    private static string Id<T>(CraftedInstance<T> slot) where T : ScriptableObject
    {
        return slot != null && slot.template != null ? slot.template.name : null;
    }

    private static CraftedInstance<ReceiverData> Make(ReceiverData data, int quality)
    {
        if (data == null) return null;
        return new CraftedInstance<ReceiverData> { template = data, currentQuality = Quality(quality) };
    }

    private static CraftedInstance<BarrelData> Make(BarrelData data, int quality)
    {
        if (data == null) return null;
        return new CraftedInstance<BarrelData> { template = data, currentQuality = Quality(quality) };
    }

    private static CraftedInstance<WeaponPartData> MakePart(WeaponPartData data, int quality)
    {
        if (data == null) return null;
        return new CraftedInstance<WeaponPartData> { template = data, currentQuality = Quality(quality) };
    }

    private static Enums.QualityTier Quality(int quality)
    {
        if (quality <= 0) return Enums.QualityTier.Fair;
        return (Enums.QualityTier)quality;
    }
}
