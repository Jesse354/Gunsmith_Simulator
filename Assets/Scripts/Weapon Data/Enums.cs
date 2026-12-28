using UnityEngine;

public static class Enums
{
    public enum PartType 
    {
        Receiver, 
        Barrel,
        BarrelAttachment,
        Magazine, 
        Grip, 
        Stock, 
        Muzzle, 
        Sight,
        Ammo,
        AmmoType,
        Blade, 
        Hilt, 
        Wrap,
    }

    public enum AmmoType
    {
        FMJ,
        HP,
        AP,
        Incendiary
    }

    public enum ReceiverLayout
    {
        Bullpup,
        Conventional
    }

    public enum StatusType
    {
        None,
        Fire,
        Lightning,
        Frost,
        Decay
    }

    public enum RailPosition
    {
        Top,
        Bottom,
        Left,
        Right,
        None
    }

    public enum CaliberFamily
    {
        Pistol,
        Intermediate,
        FullPower,
        AntiMaterial,
        Shotgun
    }

    public enum QualityTier 
    {
        None,
        Crude,
        Rusty,
        Fair,
        Maintained, 
        Mythic
    }

    [System.Flags]
    public enum StatChannel
    {
        None = 0,
        Damage = 1 << 0,
        Accuracy = 1 << 1,
        Handling = 1 << 2,
        VerticalRecoil = 1 << 3,
        HorizontalRecoil = 1 << 4,
        ReloadSpeed = 1 << 5,
        RateOfFire = 1 << 6,
        MagazineCapacity = 1 << 7
    }

    public enum ArmorSlots
    {
        Head,
        Chest,
        Hands,
        Feet,
        Back
    }

    public enum HitZone
        {
            Unspecified,
            Torso,
            LeftArm,
            RightArm,
            LeftShoulder,
            RightShoulder,
            LeftLeg,
            RightLeg,
            LeftFoot,
            RightFoot,
            Groin,
            Head
        }
}
