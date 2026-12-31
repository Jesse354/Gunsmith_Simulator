using UnityEngine;

/// <summary>
/// Night-end QA counters. Does not change combat, waves, or economy.
/// Active only in demo mode.
/// </summary>
public static class DemoNightQa
{
    private static readonly DemoNightQaCounters counters = new DemoNightQaCounters();
    private static bool nightActive;
    private static bool hooked;
    private static int nightNumber;
    private static float startedAt;

    public static void BeginNight(int night)
    {
        if (!RunRules.IsDemoMode) return;
        EnsureHooks();
        nightActive = true;
        nightNumber = night;
        startedAt = Time.time;
        counters.Reset();
    }

    public static void RecordShot()
    {
        if (!RunRules.IsDemoMode || !nightActive) return;
        counters.RecordShot(true);
    }

    public static void EndNight()
    {
        if (!RunRules.IsDemoMode || !nightActive) return;
        nightActive = false;
        float duration = Mathf.Max(0f, Time.time - startedAt);
        int roundsLeft = CountRoundsLeft();
        int cash = CountCash();
        int nineMmStock = CountNineMmStock();
        Debug.Log(DemoNightQaCounters.FormatLine(nightNumber, duration, counters, roundsLeft, cash, nineMmStock));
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
        if (!RunRules.IsDemoMode || !nightActive || enemy == null) return;
        counters.RecordHit(enemy.LastDamageSource);
    }

    private static void OnKilled(EnemyHealth enemy)
    {
        if (!RunRules.IsDemoMode || !nightActive || enemy == null) return;
        counters.RecordKill(enemy.LastDamageSource);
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

    private static int CountCash()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        return gm != null ? gm.Cash : 0;
    }

    private static int CountNineMmStock()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        Inventory inventory = gm != null ? gm.PlayerInventory : null;
        if (inventory == null || inventory.ammoStacks == null) return 0;

        CaliberData nine = RuntimePartLibrary.Instance != null
            ? RuntimePartLibrary.Instance.GetCaliber("Ammo_9mm")
            : null;

        int total = 0;
        for (int i = 0; i < inventory.ammoStacks.Count; i++)
        {
            AmmoStack stack = inventory.ammoStacks[i];
            if (stack == null || stack.quantity <= 0) continue;
            if (nine != null)
            {
                if (stack.caliber == nine) total += stack.quantity;
            }
            else if (stack.caliber != null && stack.caliber.name == "Ammo_9mm")
            {
                total += stack.quantity;
            }
        }
        return total;
    }
}
