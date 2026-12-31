using System.Collections.Generic;
using UnityEngine;

public class SpikeTrap : MonoBehaviour
{
    public float damage = 18f;
    public float tickSeconds = 0.6f;
    private readonly Dictionary<EnemyHealth, float> nextTickByEnemy = new Dictionary<EnemyHealth, float>();

    private void OnTriggerStay(Collider other)
    {
        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy == null || enemy.IsDead) return;

        float nextTick;
        if (nextTickByEnemy.TryGetValue(enemy, out nextTick) && !RunRules.SpikeEnemyCanTick(Time.time, nextTick))
            return;

        nextTickByEnemy[enemy] = Time.time + tickSeconds;
        enemy.TakeDamage(new DamageInfo { damage = damage, armorPen = 0f, hitZone = Enums.HitZone.Unspecified, source = DamageSource.Defense });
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
