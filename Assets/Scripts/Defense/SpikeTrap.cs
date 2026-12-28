using UnityEngine;

public class SpikeTrap : MonoBehaviour
{
    public float damage = 18f;
    public float tickSeconds = 0.6f;
    private float nextTick;

    private void OnTriggerStay(Collider other)
    {
        if (Time.time < nextTick) return;
        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy == null) return;
        nextTick = Time.time + tickSeconds;
        enemy.TakeDamage(new DamageInfo { damage = damage, armorPen = 0f, hitZone = Enums.HitZone.Unspecified });
    }

    public PlacedDefenseRecord ToRecord()
    {
        return new PlacedDefenseRecord
        {
            kind = (int)DefenseKind.SpikeTrap,
            x = transform.position.x,
            y = transform.position.y,
            z = transform.position.z,
            yaw = transform.eulerAngles.y
        };
    }
}
