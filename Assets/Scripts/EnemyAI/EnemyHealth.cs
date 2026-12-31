using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 50f;
    private float currentHealth;

    private ZombieAI zombieAI;
    private RagdollController ragdoll;

    public float penResist = 15f;
    public float armorRating = 0f;
    public bool IsDead { get; private set; }
    public DamageSource LastDamageSource { get; private set; }

    public static event System.Action<EnemyHealth, float> Damaged;
    public static event System.Action<EnemyHealth> Killed;

    private void Awake()
    {
        currentHealth = maxHealth;
        zombieAI = GetComponent<ZombieAI>();
        ragdoll = GetComponent<RagdollController>();
        IsDead = false;
    }

    public void Configure(float health, float armor)
    {
        maxHealth = Mathf.Max(1f, health);
        currentHealth = maxHealth;
        armorRating = Mathf.Max(0f, armor);
        IsDead = false;
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead || currentHealth <= 0f) return;

        float finalDamage = ArmorDamageCalculator.ApplyArmor(info, armorRating);
        Debug.Log($"{name} took {finalDamage} damage (raw {info.damage}, armor {armorRating}, AP {info.armorPen}%, status {info.statusInflicted})");

        LastDamageSource = info.source;
        currentHealth -= finalDamage;
        RaiseDamaged(finalDamage);

        if (info.statusInflicted == Enums.StatusType.Fire && currentHealth > 0f)
        {
            StartCoroutine(ApplyBurn(finalDamage * 0.15f));
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;
        currentHealth = 0f;
        RaiseKilled();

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

    private System.Collections.IEnumerator ApplyBurn(float tickDamage)
    {
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSeconds(0.5f);
            if (IsDead || currentHealth <= 0f) yield break;

            currentHealth -= tickDamage;
            RaiseDamaged(tickDamage);
            Debug.Log($"{name} burned for {tickDamage} damage");
            if (currentHealth <= 0f)
            {
                Die();
                yield break;
            }
        }
    }

    private void RaiseDamaged(float damageDealt)
    {
        if (Damaged != null) Damaged(this, damageDealt);
    }

    private void RaiseKilled()
    {
        if (Killed != null) Killed(this);
    }
}
