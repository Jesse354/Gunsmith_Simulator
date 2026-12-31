using UnityEngine;

public class OverPenetration : MonoBehaviour
{
    public void Penetration(Vector3 pointOfImpact, Vector3 nextDirection, WeaponStats stats, EnemyHealth firstTarget, float remainingRange = -1f)
    {
        if (stats == null || firstTarget == null) return;

        Vector3 lastHitPoint = pointOfImpact;
        Vector3 travelDirection = nextDirection.sqrMagnitude > 0.0001f ? nextDirection.normalized : Vector3.forward;
        float leftOvers = stats.finalPenValue;
        float damage = stats.finalDamage;
        float accuracy = Mathf.Max(0f, stats.finalAccuracy);
        float penResist = firstTarget.penResist;
        float penetration = stats.finalPenetration;
        Enums.StatusType status = stats.statusInflicted;
        float rangeLeft = remainingRange >= 0f ? remainingRange : stats.finalRange;

        int targetsHit = 0;
        int maxPenetrations = 50;

        while (leftOvers > penResist && targetsHit < maxPenetrations && rangeLeft > 0.01f)
        {
            if (leftOvers != float.PositiveInfinity)
            {
                float retained = (leftOvers - penResist) / leftOvers;
                accuracy = Mathf.Max(0f, accuracy * retained);
                damage *= retained;
                leftOvers -= penResist;
            }

            float maxSpread = (100f - accuracy) * 0.225f;
            Quaternion spreadRotation = Quaternion.Euler(
                Random.Range(-maxSpread, maxSpread),
                Random.Range(-maxSpread, maxSpread), 0);
            Vector3 spreadDirection = (spreadRotation * travelDirection).normalized;

            Vector3 rayOrigin = lastHitPoint + spreadDirection * 0.05f;

            RaycastHit hit;
            if (Physics.Raycast(rayOrigin, spreadDirection, out hit, rangeLeft))
            {
                Debug.DrawLine(rayOrigin, hit.point, Color.green, 1.0f);
                rangeLeft = Mathf.Max(0f, rangeLeft - hit.distance - 0.05f);

                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                EnemyHealth hitTarget = hit.collider.GetComponentInParent<EnemyHealth>();

                if (hitTarget == null)
                {
                    Debug.Log($"Overpenetration stopped by {hit.collider.name}");
                    break;
                }

                if (damageable != null)
                {
                    damageable.TakeDamage(new DamageInfo
                    {
                        damage = damage,
                        armorPen = penetration,
                        hitZone = Enums.HitZone.Unspecified,
                        statusInflicted = status,
                        source = DamageSource.PlayerWeapon
                    });
                }

                penResist = hitTarget.penResist;
                lastHitPoint = hit.point;
                travelDirection = spreadDirection;
                Debug.Log($"Hit: {hit.collider.name} | Raw damage: {damage} | AP: {penetration}% | Status: {status}");
                CombatViewmodel.NotifyImpact(hit.point);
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
