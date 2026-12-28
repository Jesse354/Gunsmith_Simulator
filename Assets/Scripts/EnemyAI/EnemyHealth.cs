using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 50f;
    private float currentHealth;

    private ZombieAI zombieAI;
    private RagdollController ragdoll;

    public float penResist = 15f;
    public float armorRating = 0f;

    private void Awake()
    {
        currentHealth = maxHealth;
        zombieAI = GetComponent<ZombieAI>();
        ragdoll = GetComponent<RagdollController>();
    }

    public void TakeDamage(DamageInfo info)
    {
        if (currentHealth <= 0f) return; // already dead, ignore further hits

        float finalDamage = ArmorDamageCalculator.ApplyArmor(info, armorRating);
        Debug.Log($"{name} took {finalDamage} damage (raw {info.damage}, armor {armorRating}, AP {info.armorPen}%)");

        currentHealth -= finalDamage;

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (zombieAI != null)
        {
            zombieAI.Die();
        }

        if (ragdoll != null)
        {
            ragdoll.SetRagdollActive(true);
        }

        Destroy(gameObject, 5f);
    }
}