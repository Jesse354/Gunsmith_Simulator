using UnityEngine;

public class AmmoFedTurret : MonoBehaviour, IInteractable
{
    public CaliberData caliber;
    public Enums.AmmoType ammoType = Enums.AmmoType.FMJ;
    public int loadedAmmo;
    public float range = 28f;
    public float fireInterval = 0.18f;

    private float nextFire;
    private Transform muzzle;

    public string GetPrompt()
    {
        string caliberName = caliber != null ? caliber.name : "any caliber";
        return loadedAmmo > 0
            ? "Turret " + caliberName + " " + ammoType + ": " + loadedAmmo + "  Load more [E]"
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

        CaliberData loadCaliber = caliber;
        Enums.AmmoType loadType = ammoType;
        if (loadedAmmo <= 0 || loadCaliber == null)
        {
            if (!TryChoosePlayerAmmo(gm, out loadCaliber, out loadType))
            {
                ShopHud.ShowToast("No matching ammo to load.");
                return 0;
            }
        }

        int taken = gm.PlayerInventory.ConsumeAmmo(loadCaliber, loadType, requested);
        if (taken <= 0)
        {
            ShopHud.ShowToast("No matching ammo to load.");
            return 0;
        }

        caliber = loadCaliber;
        ammoType = loadType;
        loadedAmmo += taken;
        ShopHud.ShowToast("Loaded " + taken + " " + caliber.name + " " + ammoType + " into turret.");
        return taken;
    }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || gm.Phase != GamePhase.NightDefense) return;
        if (loadedAmmo <= 0 || caliber == null) return;
        if (Time.time < nextFire) return;

        EnemyHealth target = FindTarget();
        if (target == null) return;

        nextFire = Time.time + fireInterval;
        loadedAmmo -= 1;
        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 0.8f;
        Vector3 dest = target.transform.position + Vector3.up;
        Debug.DrawLine(origin, dest, Color.cyan, 0.1f);

        WeaponPartData ammoPart = RuntimePartLibrary.Instance != null
            ? RuntimePartLibrary.Instance.AmmoPartFor(ammoType)
            : null;
        float damageMod = ammoPart != null ? ammoPart.damageModifier : 1f;
        float armorMod = ammoPart != null ? ammoPart.armorPenModifier : 1f;

        target.TakeDamage(new DamageInfo
        {
            damage = RunRules.TurretDamage(caliber.baseDamage, damageMod),
            armorPen = RunRules.TurretArmorPen(caliber.armorPen, armorMod),
            hitZone = Enums.HitZone.Torso,
            statusInflicted = ammoType == Enums.AmmoType.Incendiary || (ammoPart != null && ammoPart.statusInflicted == Enums.StatusType.Fire)
                ? Enums.StatusType.Fire
                : Enums.StatusType.None,
            source = DamageSource.Defense
        });
    }

    private EnemyHealth FindTarget()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        EnemyHealth best = null;
        float bestDist = caliber != null ? Mathf.Min(range, caliber.range) : range;
        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 0.8f;
        foreach (var enemy in enemies)
        {
            if (enemy == null || enemy.IsDead) continue;
            float dist = Vector3.Distance(transform.position, enemy.transform.position);
            if (dist >= bestDist) continue;
            if (!HasLineOfSight(origin, enemy)) continue;
            bestDist = dist;
            best = enemy;
        }
        return best;
    }

    private bool HasLineOfSight(Vector3 origin, EnemyHealth target)
    {
        if (target == null) return false;
        Vector3 dest = target.transform.position + Vector3.up;
        Vector3 delta = dest - origin;
        float distance = delta.magnitude;
        if (distance <= 0.01f) return true;

        RaycastHit[] hits = Physics.RaycastAll(origin, delta.normalized, distance, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            EnemyHealth hitEnemy = hit.collider != null ? hit.collider.GetComponentInParent<EnemyHealth>() : null;
            if (hitEnemy != null && hitEnemy == target)
                return true;
            if (hit.transform == target.transform || hit.transform.IsChildOf(target.transform) || target.transform.IsChildOf(hit.transform))
                return true;

            return false;
        }
        return true;
    }

    private bool TryChoosePlayerAmmo(GunsmithGameManager gm, out CaliberData chosenCaliber, out Enums.AmmoType chosenType)
    {
        chosenCaliber = null;
        chosenType = Enums.AmmoType.FMJ;
        if (gm == null || gm.PlayerInventory == null) return false;

        EquippedWeapon equipped = gm.PlayerTransform != null ? gm.PlayerTransform.GetComponentInChildren<EquippedWeapon>() : null;
        CraftedWeapon weapon = equipped != null ? equipped.CurrentWeapon : null;
        if (weapon != null)
        {
            CaliberData weaponCaliber = weapon.GetCaliber();
            Enums.AmmoType weaponType = weapon.GetReserveAmmoType();
            if (weaponCaliber != null && gm.PlayerInventory.GetAmmoCount(weaponCaliber, weaponType) > 0)
            {
                chosenCaliber = weaponCaliber;
                chosenType = weaponType;
                return true;
            }
        }

        foreach (var stack in gm.PlayerInventory.ammoStacks)
        {
            if (stack == null || stack.caliber == null || stack.quantity <= 0) continue;
            chosenCaliber = stack.caliber;
            chosenType = stack.ammoType;
            return true;
        }
        return false;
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
            turretCaliberId = caliber != null ? caliber.name : string.Empty,
            turretAmmoType = (int)ammoType,
            turretAmmo = loadedAmmo
        };
    }
}
