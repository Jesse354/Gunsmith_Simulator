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
        var m = IdentityMultipliers();
        if (ammo == null) return m;

        ApplyBoreLayer(ref m, ammo);
        ApplyLengthLayer(ref m);
        ApplyTwistLayer(ref m);

        if (isSmoothBore)
        {
            m.horizontalRecoil = 0f;
        }

        return m;
    }

    private static BarrelMultipliers IdentityMultipliers()
    {
        return new BarrelMultipliers
        {
            damage = 1f,
            accuracy = 1f,
            range = 1f,
            verticalRecoil = 1f,
            horizontalRecoil = 1f,
            handling = 1f,
            penValue = 1f,
            penetration = 1f
        };
    }

    private void ApplyBoreLayer(ref BarrelMultipliers m, CaliberData ammo)
    {
        bool spreadMatchesBore = isSmoothBore == ammo.isSpreadAmmo;
        if (spreadMatchesBore) return;

        m.damage *= 0.75f;
        m.accuracy *= 0.65f;
        m.range *= 0.7f;
    }

    private void ApplyLengthLayer(ref BarrelMultipliers m)
    {
        switch (barrelLength)
        {
            case BarrelLength.Stub:
                m.damage *= 0.85f; m.range *= 0.80f; m.accuracy *= 0.80f;
                m.verticalRecoil *= 1.35f; m.horizontalRecoil *= 1.25f; m.handling *= 1.35f;
                break;
            case BarrelLength.Short:
                m.damage *= 0.93f; m.range *= 0.90f; m.accuracy *= 0.90f;
                m.verticalRecoil *= 1.20f; m.horizontalRecoil *= 1.12f; m.handling *= 1.20f;
                break;
            case BarrelLength.Standard:
                break;
            case BarrelLength.Long:
                m.damage *= 1.08f; m.range *= 1.1f; m.accuracy *= 1.1f;
                m.verticalRecoil *= 0.85f; m.horizontalRecoil *= 0.90f; m.handling *= 0.85f;
                break;
            case BarrelLength.Sniper:
                m.damage *= 1.15f; m.range *= 1.20f; m.accuracy *= 1.20f;
                m.verticalRecoil *= 0.70f; m.horizontalRecoil *= 0.80f; m.handling *= 0.70f;
                break;
        }
    }

    private void ApplyTwistLayer(ref BarrelMultipliers m)
    {
        switch (twistRate)
        {
            case TwistRate.OneInSeven:
                m.damage *= 1.12f; m.range *= 1.08f; m.accuracy *= 1.08f;
                m.penValue *= 1.12f; m.penetration *= 1.08f;
                break;
            case TwistRate.OneInFive:
                m.damage *= 1.25f; m.range *= 1.15f; m.accuracy *= 1.15f;
                m.penValue *= 1.25f; m.penetration *= 1.15f;
                break;
        }
    }
}
