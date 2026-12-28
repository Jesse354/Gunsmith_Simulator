using UnityEngine;

public class LandMine : MonoBehaviour
{
    public float damage = 120f;
    public float radius = 3.2f;
    public bool Detonated { get; private set; }

    private void OnTriggerEnter(Collider other)
    {
        if (Detonated) return;
        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy == null) return;
        Detonate();
    }

    public void Detonate()
    {
        if (Detonated) return;
        Detonated = true;
        Collider[] hits = Physics.OverlapSphere(transform.position, radius);
        foreach (var hit in hits)
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy != null)
                enemy.TakeDamage(new DamageInfo { damage = damage, armorPen = 10f, hitZone = Enums.HitZone.Unspecified });
        }
        Destroy(gameObject);
    }

    public PlacedDefenseRecord ToRecord()
    {
        return new PlacedDefenseRecord
        {
            kind = (int)DefenseKind.Mine,
            x = transform.position.x,
            y = transform.position.y,
            z = transform.position.z,
            yaw = transform.eulerAngles.y
        };
    }
}
