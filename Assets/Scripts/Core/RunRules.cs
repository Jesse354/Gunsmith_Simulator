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

    public const int ReloadingPackSize = 50;
    public const int DefaultPartBuyPrice = 40;
    public const int TankZombieFirstNight = 8;
    public const float Night30SpawnInterval = 0.55f;
    public const float DefaultNightSpawnInterval = 0.45f;
    public const string StudioName = "Clanker Studios";

    public static uint StableHash(string value)
    {
        unchecked
        {
            uint hash = 2166136261;
            if (string.IsNullOrEmpty(value)) return hash;
            for (int i = 0; i < value.Length; i++)
            {
                hash ^= value[i];
                hash *= 16777619;
            }
            return hash;
        }
    }

    public static int PartBuyPrice(string partId)
    {
        if (string.IsNullOrEmpty(partId)) return DefaultPartBuyPrice;
        uint hash = StableHash(partId);
        int tier = (int)(hash % 4u);
        int variance = (int)(hash % 15u);
        return 25 + tier * 12 + variance;
    }

    public static int BlueprintPrice(string partId)
    {
        return PartBuyPrice(partId) * 3;
    }

    public static int CustomerOrderMargin(CustomerOrderType orderType)
    {
        switch (orderType)
        {
            case CustomerOrderType.Repair: return 22;
            case CustomerOrderType.SwapParts: return 16;
            case CustomerOrderType.BuyParts: return 12;
            default: return 0;
        }
    }

    public static int CustomerPayout(CustomerOrderType orderType, string requestedPartId, int day)
    {
        if (orderType == CustomerOrderType.SketchyHelp) return 0;
        day = ClampDay(day);
        return PartBuyPrice(requestedPartId) + CustomerOrderMargin(orderType) + day * 3;
    }

    public static bool OrderFulfillmentIsProfitable(CustomerOrderType orderType, string requestedPartId, int day)
    {
        if (orderType == CustomerOrderType.SketchyHelp) return true;
        return CustomerPayout(orderType, requestedPartId, day) > PartBuyPrice(requestedPartId);
    }

    public static bool CanDeclineRegularCustomer(bool sketchy)
    {
        return !sketchy;
    }

    public static int ReloadingPackPrice(ReloadingComponent component)
    {
        switch (component)
        {
            case ReloadingComponent.Brass: return 12;
            case ReloadingComponent.Powder: return 10;
            case ReloadingComponent.Primers: return 10;
            case ReloadingComponent.Bullets: return 14;
            default: return 12;
        }
    }

    public static int AffordableEmployees(int cash, int hiredEmployees, int wagePerDay)
    {
        if (hiredEmployees <= 0) return 0;
        if (wagePerDay <= 0) return hiredEmployees;
        if (cash <= 0) return 0;
        int canPay = cash / wagePerDay;
        return canPay < hiredEmployees ? canPay : hiredEmployees;
    }

    public static int WageBill(int employees, int wagePerDay)
    {
        if (employees <= 0 || wagePerDay <= 0) return 0;
        return employees * wagePerDay;
    }

    public static bool CountsAsLivingEnemy(bool exists, bool isDead)
    {
        return exists && !isDead;
    }

    public static bool ShouldSpawnTankZombie(int night, int remainingToSpawn)
    {
        night = ClampDay(night);
        if (night < TankZombieFirstNight) return false;
        int interval = night >= 20 ? 5 : 8;
        return remainingToSpawn > 0 && remainingToSpawn % interval == 0;
    }

    public static float NightSpawnInterval(int night)
    {
        night = ClampDay(night);
        return night >= FinalNight ? Night30SpawnInterval : DefaultNightSpawnInterval;
    }

    public static float ZombieAttackDamage(int night)
    {
        night = ClampDay(night);
        float t = (night - 1) / 29f;
        return 15f + t * 10f;
    }

    public static float ZombieMaxHealth(int night, bool tank)
    {
        night = ClampDay(night);
        if (tank) return 180f + (night - 1) * 8f;
        return 50f + (night - 1) * 2.5f;
    }

    public static float ZombieArmorRating(int night, bool tank)
    {
        night = ClampDay(night);
        if (!tank) return 0f;
        return 20f + (night - TankZombieFirstNight) * 1.5f;
    }

    public static string PlaceholderResourcePath(string meshName)
    {
        return "Gunsmith/Placeholders/" + meshName;
    }
}

public enum EnumsAmmoTypeForCost
{
    FMJ,
    HollowPoint,
    AP,
    Incendiary
}
