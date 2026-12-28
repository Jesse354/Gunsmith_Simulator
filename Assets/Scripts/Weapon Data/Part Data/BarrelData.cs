using UnityEngine;

[CreateAssetMenu(fileName = "NewBarrel", menuName = "Hell Razer/Weapons/Barrel Data")]
public class BarrelData : ScriptableObject
{
    public TwistRate twistRate;
    public BarrelLength barrelLength;
    public bool isSmoothBore = false;

    public enum BarrelLength { Stub, Short, Standard, Long, Sniper }
    public enum TwistRate
    {
        [InspectorName("1:9")] OneInNine,
        [InspectorName("1:7")] OneInSeven,
        [InspectorName("1:5")] OneInFive,
        SmoothBore
    }

    public struct BarrelMultipliers
    {
        public float damage;
        public float accuracy;
        public float range;
        public float verticalRecoil;
        public float horizontalRecoil;
        public float handling;
        public float penValue;
        public float penetration;
    }

    public BarrelMultipliers GetMultipliers(CaliberData ammo)
    {
        var m = new BarrelMultipliers();
        if (ammo == null) return m;

        if (!isSmoothBore)
        {
            if (ammo.isSpreadAmmo) { m.damage = 0.75f; m.accuracy = 0.65f; m.range = 0.7f; }
            else { m.damage = 1.0f; m.accuracy = 1.0f; m.range = 1.0f; }
        }
        else
        {
            if (ammo.isSpreadAmmo) { m.damage = 1.0f; m.accuracy = 1.0f; m.range = 1.0f;}
            else { m.damage = 0.75f; m.accuracy = 0.65f; m.range = 0.7f;}
        }

        switch (barrelLength)
        {
            case BarrelLength.Stub:
                m.damage = 0.85f; m.range = 0.80f; m.accuracy = 0.80f;
                m.verticalRecoil = 1.35f; m.horizontalRecoil = 1.25f; m.handling = 1.35f;
                break;
            case BarrelLength.Short:
                m.damage = 0.93f; m.range = 0.90f; m.accuracy = 0.90f;
                m.verticalRecoil = 1.20f; m.horizontalRecoil = 1.12f; m.handling = 1.20f;
                break;
            case BarrelLength.Standard:
                m.damage = 1.0f; m.range = 1.0f; m.accuracy = 1.0f;
                m.verticalRecoil = 1.0f; m.horizontalRecoil = 1.0f; m.handling = 1.0f;
                break;
            case BarrelLength.Long:
                m.damage = 1.08f; m.range = 1.1f; m.accuracy = 1.1f;
                m.verticalRecoil = 0.85f; m.horizontalRecoil = 0.90f; m.handling = 0.85f;
                break;
            case BarrelLength.Sniper:
                m.damage = 1.15f; m.range = 1.20f; m.accuracy = 1.20f;
                m.verticalRecoil = 0.70f; m.horizontalRecoil = 0.80f; m.handling = 0.07f;
                break;
        }

        switch (twistRate)
        {
            case TwistRate.OneInSeven:
                m.damage = 1.12f; m.range = 1.08f; m.accuracy = 1.08f; m.penValue = 1.12f; m.penetration = 1.08f;
                break;
            case TwistRate.OneInFive:
                m.damage = 1.25f; m.range = 1.15f; m.accuracy = 1.15f; m.penValue = 1.25f; m.penetration = 1.15f;
                break;
        }

        if (isSmoothBore)
        {
            m.horizontalRecoil = 0f;
        }

        return m;
    }
}