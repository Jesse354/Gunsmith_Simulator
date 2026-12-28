using UnityEngine;

public class OverPenetration : MonoBehaviour
{
    private float newDamage;
    private float newPenValue;

    public void Penetration(Vector3 pointOfImpact, Vector3 nextDirection, WeaponData stats, EnemyHealth firstTarget)
    {
        Vector3 lastHitPoint = pointOfImpact;
        float leftOvers = stats.finalPenValue;
        float damage = stats.finalDamage;
        float accuracy = stats.finalAccuracy;
        float penResist = firstTarget.penResist;
        float penetration = stats.finalPenetration;

        int targetsHit = 0;

        int maxPenetrations = 50;
        while (leftOvers > penResist && targetsHit < maxPenetrations)
        {
            if(leftOvers != float.PositiveInfinity)
            {
                float retained = (leftOvers - penResist) / leftOvers;
                accuracy *= retained;
                damage *= retained;
                leftOvers -= penResist;
            }

            float maxSpread = (100f - accuracy) * 0.225f;
            Quaternion spreadRotation = Quaternion.Euler(
                Random.Range(-maxSpread, maxSpread),
                Random.Range(-maxSpread, maxSpread), 0);
            Vector3 spreadDirection = spreadRotation * nextDirection;

            Vector3 rayOrigin = lastHitPoint + nextDirection.normalized * 0.05f;

            RaycastHit hit;
            if (Physics.Raycast(rayOrigin, spreadDirection, out hit, stats.finalRange))
            {
                Debug.DrawLine(rayOrigin, hit.point, Color.green, 1.0f);

                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                EnemyHealth hitTarget = hit.collider.GetComponentInParent<EnemyHealth>();

                if (damageable != null)
                {
                    damageable.TakeDamage(new DamageInfo
                    {
                        damage = damage,
                        armorPen = penetration,
                        hitZone = Enums.HitZone.Unspecified
                    });
                }

                if (hitTarget != null)
                    penResist = hitTarget.penResist;

                lastHitPoint = hit.point;
                Debug.Log($"Hit: {hit.collider.name} | Raw damage: {damage} | AP: {penetration}%");
            }
            else
            {
                break;
            }

            targetsHit++;
        }

        Debug.Log($"Targets Hit: {targetsHit}");
    }
}
