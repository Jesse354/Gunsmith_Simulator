using UnityEngine;

public static class CampaignBalance
{
    public const int StartingCash = 750;
    public const int StartingPresses = 1;
    public const int StartingReloadingEach = 40;
    public const int StartingFmjAmmo = 90;

    public static readonly Color DaySunColor = new Color(0.78f, 0.88f, 1f, 1f);
    public static readonly Color DayAmbientSky = new Color(0.70f, 0.82f, 0.96f, 1f);
    public static readonly Color DayAmbientEquator = new Color(0.58f, 0.70f, 0.84f, 1f);
    public static readonly Color DayAmbientGround = new Color(0.32f, 0.38f, 0.46f, 1f);
    public static readonly Color NightSunColor = new Color(0.62f, 0.76f, 1f, 1f);
    public static readonly Color NightAmbientSky = new Color(0.28f, 0.38f, 0.58f, 1f);

    public static int PartBuyPrice(string partId)
    {
        if (string.IsNullOrEmpty(partId)) return 40;
        int hash = Mathf.Abs(partId.GetHashCode());
        return 25 + (hash % 60);
    }

    public static int BlueprintPrice(string partId)
    {
        return PartBuyPrice(partId) * 3;
    }

    public static int CustomerPayout(CustomerOrderType orderType, int day)
    {
        int basePay;
        switch (orderType)
        {
            case CustomerOrderType.Repair: basePay = 55; break;
            case CustomerOrderType.SwapParts: basePay = 45; break;
            case CustomerOrderType.BuyParts: basePay = 35; break;
            default: basePay = 0; break;
        }
        return basePay + day * 3;
    }

    public static int DefensePrice(DefenseKind kind)
    {
        switch (kind)
        {
            case DefenseKind.Barricade: return 40;
            case DefenseKind.SpikeTrap: return 55;
            case DefenseKind.Mine: return 70;
            case DefenseKind.Turret: return 180;
            default: return 50;
        }
    }

    public static int PressPrice(int ownedPresses)
    {
        return 150 + ownedPresses * 50;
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

    public static int ReloadingPackSize = 20;
}
