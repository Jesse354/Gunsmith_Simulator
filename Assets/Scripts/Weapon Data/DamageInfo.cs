public enum DamageSource
{
    Unknown,
    PlayerWeapon,
    Defense
}

public struct DamageInfo
{
    public float damage;
    public float armorPen;
    public Enums.HitZone hitZone;
    public Enums.StatusType statusInflicted;
    public DamageSource source;
}
