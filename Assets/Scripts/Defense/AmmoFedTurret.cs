using UnityEngine;

public class AmmoFedTurret : MonoBehaviour, IInteractable
{
    public CaliberData caliber;
    public Enums.AmmoType ammoType = Enums.AmmoType.FMJ;
    public int loadedAmmo;
    public float range = 28f;
    public float fireInterval = 0.18f;
    public float damage = 35f;

    private float nextFire;
    private Transform muzzle;

    public string GetPrompt()
    {
        return loadedAmmo > 0
            ? "Turret ammo: " + loadedAmmo + "  Load more [E]"
            : "Turret empty — load player ammo [E]";
    }

    public void Interact()
    {
        LoadFromPlayer(30);
    }

    public int LoadFromPlayer(int requested)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || gm.PlayerInventory == null) return 0;
        if (caliber == null && RuntimePartLibrary.Instance != null)
            caliber = RuntimePartLibrary.Instance.GetCaliber("Ammo_9mm");
        if (caliber == null) return 0;
        int taken = gm.PlayerInventory.ConsumeAmmo(caliber, ammoType, requested);
        loadedAmmo += taken;
        if (taken > 0) ShopHud.ShowToast("Loaded " + taken + " rounds into turret.");
        else ShopHud.ShowToast("No matching ammo to load.");
        return taken;
    }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || gm.Phase != GamePhase.NightDefense) return;
        if (loadedAmmo <= 0) return;
        if (Time.time < nextFire) return;

        EnemyHealth target = FindTarget();
        if (target == null) return;

        nextFire = Time.time + fireInterval;
        loadedAmmo -= 1;
        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 0.8f;
        Vector3 dest = target.transform.position + Vector3.up;
        Debug.DrawLine(origin, dest, Color.cyan, 0.1f);
        target.TakeDamage(new DamageInfo
        {
            damage = damage,
            armorPen = 10f,
            hitZone = Enums.HitZone.Torso,
            statusInflicted = ammoType == Enums.AmmoType.Incendiary ? Enums.StatusType.Fire : Enums.StatusType.None
        });
    }

    private EnemyHealth FindTarget()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        EnemyHealth best = null;
        float bestDist = range;
        foreach (var enemy in enemies)
        {
            if (enemy == null) continue;
            float dist = Vector3.Distance(transform.position, enemy.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = enemy;
            }
        }
        return best;
    }

    public PlacedDefenseRecord ToRecord()
    {
        return new PlacedDefenseRecord
        {
            kind = (int)DefenseKind.Turret,
            x = transform.position.x,
            y = transform.position.y,
            z = transform.position.z,
            yaw = transform.eulerAngles.y,
            turretCaliberId = caliber != null ? caliber.name : "Ammo_9mm",
            turretAmmoType = (int)ammoType,
            turretAmmo = loadedAmmo
        };
    }
}
