using UnityEngine;

public class Attack : MonoBehaviour
{
    public CraftedWeapon currentWeapon;
    public EquippedWeapon equippedWeapon;
    public OverPenetration overPenetration;
    public PlayerHealth playerHealth;
    public Vector3 lastHitPoint;

    public bool hasAutoSeer = false;
    public bool ignoreInputThisFrame = false;

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            ignoreInputThisFrame = true;
    }

    private float inputGraceEndTime;

    void Start()
    {
        weaponCheck(equippedWeapon);
        inputGraceEndTime = Time.time + 0.3f;
    }

    private int magCapacity;
    public int currentMagCapacity => magCapacity;

    public void weaponCheck(EquippedWeapon equippedWeaponRef)
    {
        equippedWeapon = equippedWeaponRef;
        currentWeapon = equippedWeaponRef != null ? equippedWeaponRef.CurrentWeapon : null;

        if (currentWeapon != null)
        {
            currentWeapon.InvalidateStats();
            WeaponStats stats = currentWeapon.CalculateFinalStats();
            magCapacity = stats.magazineSize;

            if (stats.magazineSize < 0)
            {
                currentWeapon.currentAmmoInMag = -1;
            }
            else if (currentWeapon.currentAmmoInMag < 0)
            {
                currentWeapon.currentAmmoInMag = stats.magazineSize; // only fills on FIRST equip ever
            }
        }
        else
        {
            magCapacity = 0;
        }
    }

    public int currentMagLevel
    {
        get { return currentWeapon != null ? currentWeapon.currentAmmoInMag : 999; }
    }

    public Transform shootOrigin;
    public RecoilController recoil;

    [Header("Fists / Unarmed Fallback Stats")]
    public float fistDamage = 25f;
    public float fistRange = 1.5f;
    public int fistRateOfFire = 120;
    public int projectileCount = 1;

    private float nextFireTime;

    void Update()
    {
        if (Time.time < inputGraceEndTime) return;

        if (ignoreInputThisFrame)
        {
            ignoreInputThisFrame = false;
            return;
        }

        if (ShopHud.IsUiOpen || RunRules.WeaponFireBlockedByUi(ShopHud.IsUiOpen))
            return;

        DefensePlacer placer = FindFirstObjectByType<DefensePlacer>();
        if (placer != null && RunRules.WeaponFireBlockedByDefensePlacement(placer.placing, placer.SuppressFireUntilMouseUp))
            return;

        bool triggerHeld = Input.GetKey(KeyCode.Mouse0);
        bool triggerActive = (currentWeapon != null && currentWeapon.hasAutoSear)
            ? triggerHeld
            : Input.GetKeyDown(KeyCode.Mouse0);

        if (!triggerHeld && recoil != null)
            recoil.ResetRecoil();

        if (triggerActive && currentMagLevel != 0 && (playerHealth == null || !playerHealth.IsDead))
        {
            TryFire();
        }
        else if (Input.GetKeyDown(KeyCode.Mouse0) && currentMagLevel == 0 && currentWeapon != null && (playerHealth == null || !playerHealth.IsDead))
        {
            CombatViewmodel.NotifyDryFire();
        }
    }

    private void TryFire()
    {
        WeaponStats stats = currentWeapon != null ? currentWeapon.CalculateFinalStats() : null;
        if (currentWeapon != null && (stats == null || !stats.isComplete))
            return;

        int targetRateOfFire = stats != null ? stats.finalRateOfFire : fistRateOfFire;
        if (targetRateOfFire <= 0)
            return;

        float delayBetweenShots = 60f / targetRateOfFire;

        if (Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + delayBetweenShots;
            ExecuteAttack(stats);
        }
    }

    private void ExecuteAttack(WeaponStats stats)
    {
        float damage, range, accuracy, penetration, vertRecoil, horizRecoil, leftOvers;
        bool isMeleeAttack;
        Enums.StatusType status = Enums.StatusType.None;

        if (stats != null)
        {
            damage = stats.finalDamage;
            range = stats.finalRange;
            accuracy = Mathf.Max(0f, stats.finalAccuracy);
            penetration = stats.finalPenetration;
            isMeleeAttack = stats.isMelee;
            projectileCount = stats.finalProjectileCount;
            vertRecoil = stats.finalVerticalRecoil;
            horizRecoil = stats.finalHorizontalRecoil;
            leftOvers = stats.finalPenValue;
            status = stats.statusInflicted;
        }
        else
        {
            damage = fistDamage;
            range = fistRange;
            accuracy = 100f;
            penetration = 0f;
            isMeleeAttack = true;
            projectileCount = 1;
            vertRecoil = 0f;
            horizRecoil = 0f;
            leftOvers = 0;
        }

        if (shootOrigin == null) return;

        if (!isMeleeAttack)
            DemoNightQa.RecordShot();
        Vector3 recoiledForward = shootOrigin.forward;

        for (int i = 0; i < projectileCount; i++)
        {
            Vector3 finalDirection = recoiledForward;

            if (isMeleeAttack == false)
            {
                float maxSpread = (100f - accuracy) * 0.225f;
                Quaternion spreadRotation = Quaternion.Euler(
                    Random.Range(-maxSpread, maxSpread),
                    Random.Range(-maxSpread, maxSpread),
                    0
                );
                finalDirection = spreadRotation * recoiledForward;
            }

            RaycastHit hit;
            if (Physics.Raycast(shootOrigin.position, finalDirection, out hit, range))
            {
                Debug.DrawLine(shootOrigin.position, hit.point, Color.green, 1.0f);

                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                EnemyHealth hitTarget = hit.collider.GetComponentInParent<EnemyHealth>();

                if (damageable != null)
                {
                    damageable.TakeDamage(new DamageInfo
                    {
                        damage = damage,
                        armorPen = penetration,
                        hitZone = Enums.HitZone.Unspecified,
                        statusInflicted = status,
                        source = DamageSource.PlayerWeapon
                    });
                }
                string combatType = currentWeapon == null ? "FISTS" : (isMeleeAttack ? "MELEE WEAPON" : "FIREARM");
                Debug.Log($"[{combatType}] Hit: {hit.collider.name} | Raw damage: {damage} | AP: {penetration}% | Status: {status}");

                if (!isMeleeAttack && hitTarget != null && overPenetration != null && (leftOvers - hitTarget.penResist) > 0)
                {
                    float remainingRange = Mathf.Max(0f, range - hit.distance);
                    overPenetration.Penetration(hit.point, finalDirection, stats, hitTarget, remainingRange);
                }
                lastHitPoint = hit.point;
                CombatViewmodel.NotifyImpact(hit.point);
            }
            else
            {
                Debug.DrawRay(shootOrigin.position, finalDirection * range, Color.red, 1.0f);
            }
        }

        if (!isMeleeAttack && recoil != null)
        {
            recoil.ApplyRecoil(vertRecoil, horizRecoil);
        }
        if (!isMeleeAttack)
            CombatViewmodel.NotifyFired();
        if (currentWeapon != null && currentWeapon.currentAmmoInMag >= 1)
        {
            currentWeapon.currentAmmoInMag--;
        }
    }
}
