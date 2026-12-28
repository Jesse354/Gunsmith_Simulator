using UnityEngine;

public static class WeaponSlots
{
    public static readonly BenchSlot[] All =
    {
        BenchSlot.Receiver,
        BenchSlot.Barrel,
        BenchSlot.Magazine,
        BenchSlot.Grip,
        BenchSlot.Stock,
        BenchSlot.Sight,
        BenchSlot.Muzzle,
        BenchSlot.RailTop,
        BenchSlot.RailBottom,
        BenchSlot.RailLeft,
        BenchSlot.RailRight,
        BenchSlot.AmmoType,
        BenchSlot.AutoSear,
        BenchSlot.EffectComponent
    };

    public static string Label(BenchSlot slot)
    {
        switch (slot)
        {
            case BenchSlot.Receiver: return "Receiver";
            case BenchSlot.Barrel: return "Barrel";
            case BenchSlot.Magazine: return "Magazine";
            case BenchSlot.Grip: return "Grip";
            case BenchSlot.Stock: return "Stock";
            case BenchSlot.Sight: return "Sight";
            case BenchSlot.Muzzle: return "Muzzle";
            case BenchSlot.RailTop: return "Rail Top";
            case BenchSlot.RailBottom: return "Rail Bottom";
            case BenchSlot.RailLeft: return "Rail Left";
            case BenchSlot.RailRight: return "Rail Right";
            case BenchSlot.AmmoType: return "Ammo Type";
            case BenchSlot.AutoSear: return "Auto Sear";
            case BenchSlot.EffectComponent: return "ECs";
            default: return slot.ToString();
        }
    }
}
