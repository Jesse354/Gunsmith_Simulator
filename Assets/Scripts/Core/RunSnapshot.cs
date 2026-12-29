using System;
using System.Collections.Generic;

[Serializable]
public class CountRecord
{
    public string id;
    public int count;
}

[Serializable]
public class AmmoRecord
{
    public string caliberId;
    public int ammoType;
    public int quantity;
}

[Serializable]
public class ReloadingRecord
{
    public string caliberId;
    public int brass;
    public int powder;
    public int primers;
    public int bullets;
}

[Serializable]
public class WeaponRecord
{
    public string instanceId;
    public string weaponName;
    public int currentAmmoInMag;
    public string receiverId;
    public string barrelId;
    public string magazineId;
    public string gripId;
    public string stockId;
    public string sightId;
    public string muzzleId;
    public string topId;
    public string bottomId;
    public string leftId;
    public string rightId;
    public string ammoTypeId;
    public bool hasAutoSear;
    public List<string> ecIds = new List<string>();
    public int quality;
}

[Serializable]
public class PlacedDefenseRecord
{
    public int kind;
    public float x;
    public float y;
    public float z;
    public float yaw;
    public string turretCaliberId;
    public int turretAmmoType;
    public int turretAmmo;
}

[Serializable]
public class StoneState
{
    public bool held;
    public int receivedDay;
    public bool sketchyAppearedThisPlaythrough;
    public bool sketchyHelped;
}

[Serializable]
public class RunSnapshot
{
    public int dayNumber;
    public int cash;
    public List<CountRecord> inventoryParts = new List<CountRecord>();
    public List<string> unlockedBlueprints = new List<string>();
    public List<AmmoRecord> craftedAmmo = new List<AmmoRecord>();
    public List<ReloadingRecord> reloadingComponents = new List<ReloadingRecord>();
    public int ownedAmmoPresses;
    public int hiredEmployees;
    public int hiredToday;
    public List<WeaponRecord> personalFirearms = new List<WeaponRecord>();
    public string[] rackInstanceIds = new string[RunRules.GunRackSlots];
    public List<PlacedDefenseRecord> placedDefenses = new List<PlacedDefenseRecord>();
    public List<CountRecord> ownedDefenses = new List<CountRecord>();
    public List<CountRecord> leftoverCustomerParts = new List<CountRecord>();
    public StoneState stone = new StoneState();
    public bool rackLocked;

    public RunSnapshot Clone()
    {
        var copy = new RunSnapshot();
        copy.dayNumber = dayNumber;
        copy.cash = cash;
        copy.ownedAmmoPresses = ownedAmmoPresses;
        copy.hiredEmployees = hiredEmployees;
        copy.hiredToday = hiredToday;
        copy.rackLocked = rackLocked;
        copy.stone = new StoneState
        {
            held = stone != null && stone.held,
            receivedDay = stone != null ? stone.receivedDay : 0,
            sketchyAppearedThisPlaythrough = stone != null && stone.sketchyAppearedThisPlaythrough,
            sketchyHelped = stone != null && stone.sketchyHelped
        };
        CopyCounts(inventoryParts, copy.inventoryParts);
        if (unlockedBlueprints != null) copy.unlockedBlueprints.AddRange(unlockedBlueprints);
        if (craftedAmmo != null)
        {
            foreach (var ammo in craftedAmmo)
            {
                copy.craftedAmmo.Add(new AmmoRecord
                {
                    caliberId = ammo.caliberId,
                    ammoType = ammo.ammoType,
                    quantity = ammo.quantity
                });
            }
        }
        if (reloadingComponents != null)
        {
            foreach (var rec in reloadingComponents)
            {
                copy.reloadingComponents.Add(new ReloadingRecord
                {
                    caliberId = rec.caliberId,
                    brass = rec.brass,
                    powder = rec.powder,
                    primers = rec.primers,
                    bullets = rec.bullets
                });
            }
        }
        if (personalFirearms != null)
        {
            foreach (var weapon in personalFirearms)
                copy.personalFirearms.Add(CloneWeapon(weapon));
        }
        if (rackInstanceIds != null)
        {
            copy.rackInstanceIds = new string[RunRules.GunRackSlots];
            for (int i = 0; i < RunRules.GunRackSlots && i < rackInstanceIds.Length; i++)
                copy.rackInstanceIds[i] = rackInstanceIds[i];
        }
        if (placedDefenses != null)
        {
            foreach (var placed in placedDefenses)
            {
                copy.placedDefenses.Add(new PlacedDefenseRecord
                {
                    kind = placed.kind,
                    x = placed.x,
                    y = placed.y,
                    z = placed.z,
                    yaw = placed.yaw,
                    turretCaliberId = placed.turretCaliberId,
                    turretAmmoType = placed.turretAmmoType,
                    turretAmmo = placed.turretAmmo
                });
            }
        }
        CopyCounts(ownedDefenses, copy.ownedDefenses);
        CopyCounts(leftoverCustomerParts, copy.leftoverCustomerParts);
        return copy;
    }

    private static void CopyCounts(List<CountRecord> source, List<CountRecord> dest)
    {
        if (source == null) return;
        foreach (var item in source)
            dest.Add(new CountRecord { id = item.id, count = item.count });
    }

    private static WeaponRecord CloneWeapon(WeaponRecord weapon)
    {
        var copy = new WeaponRecord
        {
            instanceId = weapon.instanceId,
            weaponName = weapon.weaponName,
            currentAmmoInMag = weapon.currentAmmoInMag,
            receiverId = weapon.receiverId,
            barrelId = weapon.barrelId,
            magazineId = weapon.magazineId,
            gripId = weapon.gripId,
            stockId = weapon.stockId,
            sightId = weapon.sightId,
            muzzleId = weapon.muzzleId,
            topId = weapon.topId,
            bottomId = weapon.bottomId,
            leftId = weapon.leftId,
            rightId = weapon.rightId,
            ammoTypeId = weapon.ammoTypeId,
            hasAutoSear = weapon.hasAutoSear,
            quality = weapon.quality
        };
        if (weapon.ecIds != null) copy.ecIds.AddRange(weapon.ecIds);
        return copy;
    }
}
