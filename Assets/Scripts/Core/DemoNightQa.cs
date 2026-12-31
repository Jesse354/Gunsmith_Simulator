using UnityEngine;

/// <summary>
/// Night-end QA counters. Does not change combat, waves, or economy.
/// </summary>
public static class DemoNightQa
{
    private static bool nightActive;
    private static bool hooked;
    private static int nightNumber;
    private static float startedAt;
    private static int shotsFired;
    private static int hits;
    private static int kills;

    public static void BeginNight(int night)
    {
        EnsureHooks();
        nightActive = true;
        nightNumber = night;
        startedAt = Time.time;
        shotsFired = 0;
        hits = 0;
        kills = 0;
    }

    public static void RecordShot()
    {
        if (!nightActive) return;
        shotsFired += 1;
    }

    public static void EndNight()
    {
        if (!nightActive) return;
        nightActive = false;
        float duration = Mathf.Max(0f, Time.time - startedAt);
        int roundsLeft = CountRoundsLeft();
        Debug.Log("[DemoQA] Night " + nightNumber +
                  ": duration " + duration.ToString("0.0") +
                  "s, shots fired " + shotsFired +
                  ", hits " + hits +
                  ", kills " + kills +
                  ", rounds left " + roundsLeft);
    }

    private static void EnsureHooks()
    {
        if (hooked) return;
        hooked = true;
        EnemyHealth.Damaged += OnDamaged;
        EnemyHealth.Killed += OnKilled;
    }

    private static void OnDamaged(EnemyHealth enemy, float damage)
    {
        if (!nightActive) return;
        hits += 1;
    }

    private static void OnKilled(EnemyHealth enemy)
    {
        if (!nightActive) return;
        kills += 1;
    }

    private static int CountRoundsLeft()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        Attack attack = null;
        if (gm != null && gm.PlayerTransform != null)
            attack = gm.PlayerTransform.GetComponentInChildren<Attack>();
        if (attack == null)
            attack = Object.FindFirstObjectByType<Attack>();
        if (attack == null || attack.currentWeapon == null) return 0;

        int mag = attack.currentWeapon.currentAmmoInMag;
        if (mag < 0) mag = 0;

        int reserve = 0;
        Inventory inventory = gm != null ? gm.PlayerInventory : null;
        if (inventory == null && attack != null)
        {
            PlayerReload reload = attack.GetComponent<PlayerReload>();
            if (reload != null) inventory = reload.inventory;
        }

        if (inventory != null)
        {
            CaliberData caliber = attack.currentWeapon.GetCaliber();
            if (caliber != null)
                reserve = inventory.GetAmmoCount(caliber, attack.currentWeapon.GetReserveAmmoType());
        }

        return mag + reserve;
    }
}
