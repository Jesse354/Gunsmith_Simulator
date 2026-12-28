using System;

/// <summary>
/// Pure campaign rules with no UnityEngine dependency so they can be unit-tested.
/// </summary>
public static class RunRules
{
    public const int FinalNight = 30;
    public const int GunRackSlots = 3;
    public const float AmmoPressBatchSeconds = 10f;
    public const int AmmoPressBatchSize = 10;
    public const int EmployeeWagePerDay = 40;
    public const string StoneTooltip = "A smooth, polished stone. Feels oddly warm.";
    public const string StoneItemName = "Smooth Polished Stone";

    public static int CustomersForDay(int day)
    {
        day = ClampDay(day);
        return 3 + (day - 1) / 4;
    }

    public static int ZombiesForNight(int day)
    {
        day = ClampDay(day);
        if (day >= FinalNight) return 80;
        return 4 + day * 2;
    }

    public static int ClampDay(int day)
    {
        if (day < 1) return 1;
        if (day > FinalNight) return FinalNight;
        return day;
    }

    public static bool SketchyCustomerMayAppear(bool alreadyAppearedThisPlaythrough)
    {
        return !alreadyAppearedThisPlaythrough;
    }

    public static bool CanUseStone(bool holdsStone, int stoneReceivedDay, int currentDay)
    {
        if (!holdsStone) return false;
        if (stoneReceivedDay <= 0) return false;
        return stoneReceivedDay != currentDay;
    }

    public static bool EmployeesMayAutomatePresses(GamePhase phase)
    {
        return phase == GamePhase.DayShift;
    }

    public static bool AfterHoursPressIsManualOnly(GamePhase phase)
    {
        return phase == GamePhase.AfterHours || phase == GamePhase.Morning;
    }

    public static bool RackLocksOnBackDoor(GamePhase phase)
    {
        return phase == GamePhase.AfterHours;
    }

    public static bool IsVictoryNight(int day)
    {
        return day >= FinalNight;
    }

    public static int ReloadingCost(ReloadingComponent component, EnumsAmmoTypeForCost ammoType)
    {
        if (component == ReloadingComponent.Powder &&
            (ammoType == EnumsAmmoTypeForCost.AP || ammoType == EnumsAmmoTypeForCost.Incendiary))
            return 2;
        return 1;
    }

    public static bool HasDurabilityOrWear()
    {
        return false;
    }

    public static bool LightingIsBluishWhite(float r, float g, float b)
    {
        return b > r && b >= g && g >= r && (b - r) >= 0.08f;
    }

    public static bool ShouldRestoreSceneAfterSnapshot(bool snapshotApplied)
    {
        return snapshotApplied;
    }

    public static int RestoredPressCount(RunSnapshot snapshot)
    {
        if (snapshot == null) return 1;
        return snapshot.ownedAmmoPresses < 1 ? 1 : snapshot.ownedAmmoPresses;
    }

    public static int RestoredDefenseCount(RunSnapshot snapshot)
    {
        if (snapshot == null || snapshot.placedDefenses == null) return 0;
        return snapshot.placedDefenses.Count;
    }

    public static int FirstOccupiedRackSlot(bool slot0, bool slot1, bool slot2)
    {
        if (slot0) return 0;
        if (slot1) return 1;
        if (slot2) return 2;
        return -1;
    }

    public static int SyncMagazineAmmo(int equippedAmmoInMag)
    {
        return equippedAmmoInMag;
    }

    public static bool IsHardwareAmmoTypeId(string partId)
    {
        if (string.IsNullOrEmpty(partId)) return false;
        return partId == "FMJ" || partId == "Hollow Point" || partId == "AP" || partId == "Incendiary";
    }

    public static System.Collections.Generic.Dictionary<string, int> TallyHardwareParts(string[] installedIds, bool hasAutoSear)
    {
        var needed = new System.Collections.Generic.Dictionary<string, int>();
        if (installedIds != null)
        {
            foreach (var id in installedIds)
            {
                if (string.IsNullOrEmpty(id) || IsHardwareAmmoTypeId(id)) continue;
                int count;
                needed.TryGetValue(id, out count);
                needed[id] = count + 1;
            }
        }
        if (hasAutoSear)
        {
            int count;
            needed.TryGetValue("AutoSear", out count);
            needed["AutoSear"] = count + 1;
        }
        return needed;
    }

    public static bool CanConsumeHardwareParts(System.Collections.Generic.Dictionary<string, int> stock, System.Collections.Generic.Dictionary<string, int> needed)
    {
        if (needed == null) return true;
        foreach (var kv in needed)
        {
            int have = 0;
            if (stock != null) stock.TryGetValue(kv.Key, out have);
            if (have < kv.Value) return false;
        }
        return true;
    }

    public static float TurretDamage(float caliberBaseDamage, float ammoDamageModifier)
    {
        float modifier = ammoDamageModifier <= 0f ? 1f : ammoDamageModifier;
        return caliberBaseDamage * modifier;
    }

    public static float TurretArmorPen(float caliberArmorPen, float ammoArmorPenModifier)
    {
        float modifier = ammoArmorPenModifier <= 0f ? 1f : ammoArmorPenModifier;
        return caliberArmorPen * modifier;
    }

    public static int UniqueEnemyHitCount(int[] colliderEnemyIds)
    {
        if (colliderEnemyIds == null) return 0;
        var seen = new System.Collections.Generic.HashSet<int>();
        foreach (int id in colliderEnemyIds)
        {
            if (id != 0) seen.Add(id);
        }
        return seen.Count;
    }

    public static bool SpikeEnemyCanTick(float now, float nextAllowedTick)
    {
        return now >= nextAllowedTick;
    }
}

public enum EnumsAmmoTypeForCost
{
    FMJ,
    HollowPoint,
    AP,
    Incendiary
}
