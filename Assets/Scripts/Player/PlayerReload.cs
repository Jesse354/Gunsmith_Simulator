using UnityEngine;

public class PlayerReload : MonoBehaviour
{
    public EquippedWeapon currentWeapon;
    public Inventory inventory;
    public Attack attack;
    public float baseReloadTime = 2f;

    public int finalMagCap;
    public int currentMagLevel;

    private bool isReloading;
    private float reloadCompleteTime;
    private CraftedWeapon reloadingWeapon;

    void Update()
    {
        CraftedWeapon weapon = currentWeapon != null ? currentWeapon.CurrentWeapon : null;
        WeaponStats stats = weapon != null ? weapon.CalculateFinalStats() : null;

        finalMagCap = stats != null ? stats.magazineSize : 0;
        currentMagLevel = weapon != null ? weapon.currentAmmoInMag : 0;

        if (isReloading)
        {
            if (weapon != reloadingWeapon)
            {
                CancelReload();
            }
            else if (Time.time >= reloadCompleteTime)
            {
                FinishReload(weapon, stats);
            }
            return;
        }

        if (ShopHud.IsUiOpen) return;
        if (weapon == null || stats == null || !stats.isComplete) return;
        if (IsInfiniteMagazine(weapon, stats)) return;

        bool wantsReload = Input.GetKeyDown(KeyCode.R);
        bool autoReload = weapon.currentAmmoInMag == 0;
        if (!wantsReload && !autoReload) return;
        if (weapon.currentAmmoInMag >= stats.magazineSize) return;

        TryStartReload(weapon, stats);
    }

    private static bool IsInfiniteMagazine(CraftedWeapon weapon, WeaponStats stats)
    {
        return stats.magazineSize < 0 || weapon.currentAmmoInMag < 0;
    }

    private void TryStartReload(CraftedWeapon weapon, WeaponStats stats)
    {
        int reserve = GetReserveCount(weapon);
        if (reserve <= 0) return;

        float reloadSpeed = Mathf.Max(0.01f, stats.finalReloadSpeed);
        isReloading = true;
        reloadingWeapon = weapon;
        reloadCompleteTime = Time.time + (baseReloadTime / reloadSpeed);
        PlaceholderAudio.PlayReload();
    }

    private void FinishReload(CraftedWeapon weapon, WeaponStats stats)
    {
        isReloading = false;
        reloadingWeapon = null;
        if (weapon == null || stats == null || IsInfiniteMagazine(weapon, stats)) return;

        int needed = Mathf.Max(0, stats.magazineSize - Mathf.Max(0, weapon.currentAmmoInMag));
        if (needed <= 0) return;

        int taken = ConsumeReserve(weapon, needed);
        weapon.currentAmmoInMag = Mathf.Max(0, weapon.currentAmmoInMag) + taken;
        currentMagLevel = weapon.currentAmmoInMag;
        finalMagCap = stats.magazineSize;
    }

    private void CancelReload()
    {
        isReloading = false;
        reloadingWeapon = null;
    }

    private int GetReserveCount(CraftedWeapon weapon)
    {
        if (inventory == null) return 0;
        CaliberData caliber = weapon.GetCaliber();
        if (caliber == null) return 0;
        return inventory.GetAmmoCount(caliber, weapon.GetReserveAmmoType());
    }

    private int ConsumeReserve(CraftedWeapon weapon, int amount)
    {
        if (inventory == null) return 0;
        CaliberData caliber = weapon.GetCaliber();
        if (caliber == null) return 0;
        return inventory.ConsumeAmmo(caliber, weapon.GetReserveAmmoType(), amount);
    }
}
