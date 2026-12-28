using UnityEngine;

public class Barricade : MonoBehaviour, IDamageable
{
    public float health = 250f;

    public void TakeDamage(DamageInfo info)
    {
        health -= info.damage;
        if (health <= 0f) Destroy(gameObject);
    }

    public PlacedDefenseRecord ToRecord()
    {
        return new PlacedDefenseRecord
        {
            kind = (int)DefenseKind.Barricade,
            x = transform.position.x,
            y = transform.position.y,
            z = transform.position.z,
            yaw = transform.eulerAngles.y
        };
    }
}
