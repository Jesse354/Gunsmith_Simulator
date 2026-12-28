using UnityEngine;
using UnityEngine.UI;

public class HealthHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image damageFlash;

    [Header("Hit Flash")]
    [SerializeField, Range(0f, 1f)] private float maxFlashAlpha = 0.35f;
    [SerializeField] private float flashFadeSpeed = 2.5f;

    private float flashAmount; // 1 right after a hit, fades to 0

    private void OnEnable()
    {
        if (playerHealth == null)
        {
            Debug.LogWarning("HealthHUD: Player Health isn't assigned.", this);
            return;
        }

        playerHealth.Damaged += OnPlayerDamaged;
        flashAmount = 0f;
        ApplyFlash();
    }

    private void OnDisable()
    {
        if (playerHealth != null) playerHealth.Damaged -= OnPlayerDamaged;
    }

    private void OnPlayerDamaged()
    {
        flashAmount = 1f;
    }

    private void Update()
    {
        if (playerHealth == null) return;

        if (healthSlider != null)
            healthSlider.normalizedValue = playerHealth.MaxHealth > 0f
                ? playerHealth.CurrentHealth / playerHealth.MaxHealth
                : 0f;

        if (flashAmount > 0f)
        {
            flashAmount = Mathf.MoveTowards(flashAmount, 0f, flashFadeSpeed * Time.deltaTime);
            ApplyFlash();
        }
    }

    private void ApplyFlash()
    {
        if (damageFlash == null) return;

        Color c = damageFlash.color;
        c.a = flashAmount * maxFlashAlpha;
        damageFlash.color = c;
    }
}