using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health & Armor (set these in the Inspector)")]
    [SerializeField] private float playerMaxHealth = 1000f;
    [SerializeField] private float playerCurrentHealth;
    [SerializeField] private float playerArmor = 0f;
    [SerializeField] private bool isDead = false;

    [Header("Scripts to switch off on death (auto-found on this object if left empty)")]
    [SerializeField] private CameraMovement cameraMovement;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerReload playerReload;

    public bool IsDead => isDead;
    public float CurrentHealth => playerCurrentHealth;
    public float MaxHealth => playerMaxHealth;
    public float Armor => playerArmor;

    // Anything that needs to react to the player dying (wave spawner, UI, etc.) subscribes to this.
    public event Action Died;
    // Fires every time the player actually loses health (the HUD uses it for the red hit flash).
    public event Action Damaged;

    void Awake()
    {
        if (playerMaxHealth <= 0f)
        {
            Debug.LogWarning("PlayerHealth: Max Health was 0 or less, so it was reset to 1000. Set it in the Inspector.", this);
            playerMaxHealth = 1000f;
        }

        playerCurrentHealth = playerMaxHealth;
        isDead = false;

        if (cameraMovement == null) cameraMovement = GetComponent<CameraMovement>();
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
        if (playerReload == null) playerReload = GetComponent<PlayerReload>();
    }

    // The one place armor changes. A future equipment system adds up its armor pieces and calls this.
    public void SetArmor(float totalArmor)
    {
        playerArmor = Mathf.Max(0f, totalArmor);
    }

    public void TakeDamage(DamageInfo info)
    {
        if (isDead) return;

        float finalDamage = ArmorDamageCalculator.ApplyArmor(info, playerArmor);
        if (finalDamage <= 0f) return;

        playerCurrentHealth -= finalDamage;
        Damaged?.Invoke();

        if (playerCurrentHealth <= 0f)
        {
            playerCurrentHealth = 0f;
            PlayerDeath();
        }
    }

    public void PlayerDeath()
    {
        if (isDead) return;
        isDead = true;

        if (cameraMovement != null) cameraMovement.enabled = false;
        if (playerMovement != null) playerMovement.enabled = false;
        if (playerReload != null) playerReload.enabled = false;

        Died?.Invoke();
    }

    public void Revive()
    {
        isDead = false;
        playerCurrentHealth = playerMaxHealth;
        if (cameraMovement != null) cameraMovement.enabled = true;
        if (playerMovement != null) playerMovement.enabled = true;
        if (playerReload != null) playerReload.enabled = true;
    }
}