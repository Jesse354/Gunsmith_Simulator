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
}

public enum EnumsAmmoTypeForCost
{
    FMJ,
    HollowPoint,
    AP,
    Incendiary
}
