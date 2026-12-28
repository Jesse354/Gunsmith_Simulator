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
        currentWeapon = equippedWeaponRef.CurrentWeapon;

        if (currentWeapon != null)
        {
            WeaponData stats = currentWeapon.CalculateFinalStats();
            magCapacity = stats.magazineSize;

            if (currentWeapon.currentAmmoInMag < 0)
                currentWeapon.currentAmmoInMag = stats.magazineSize; // only fills on FIRST equip ever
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

        bool triggerActive = (currentWeapon != null && currentWeapon.hasAutoSear)
            ? Input.GetKey(KeyCode.Mouse0)
            : Input.GetKeyDown(KeyCode.Mouse0);

        if (triggerActive && currentMagLevel != 0 && (playerHealth == null || !playerHealth.IsDead))
        {
            TryFire();
        }
    }

    private void TryFire()
    {
        WeaponData stats = currentWeapon != null ? currentWeapon.CalculateFinalStats() : null;

        int targetRateOfFire = stats != null ? stats.finalRateOfFire : fistRateOfFire;
        float delayBetweenShots = 60f / targetRateOfFire;

        if (Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + delayBetweenShots;
            ExecuteAttack(stats);
        }
    }

    private void ExecuteAttack(WeaponData stats)
    {
        float damage, range, accuracy, penetration, vertRecoil, horizRecoil, leftOvers;
        bool isMeleeAttack;

        if (stats != null)
        {
            damage = stats.finalDamage;
            range = stats.finalRange;
            accuracy = stats.finalAccuracy;
            penetration = stats.finalPenetration;
            isMeleeAttack = stats.isMelee;
            projectileCount = stats.finalProjectileCount;
            vertRecoil = stats.finalVerticalRecoil;
            horizRecoil = stats.finalHorizontalRecoil;
            leftOvers = stats.finalPenValue;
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
                        hitZone = Enums.HitZone.Unspecified
                    });
                }
                string combatType = currentWeapon == null ? "FISTS" : (isMeleeAttack ? "MELEE WEAPON" : "FIREARM");
                Debug.Log($"[{combatType}] Hit: {hit.collider.name} | Raw damage: {damage} | AP: {penetration}%");

                if (!isMeleeAttack && hitTarget != null && (leftOvers - hitTarget.penResist) > 0)
                {
                    
                    overPenetration.Penetration(hit.point, finalDirection, stats, hitTarget);
                    
                }
                lastHitPoint = hit.point;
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
        if (currentWeapon != null && currentWeapon.currentAmmoInMag >= 1)
        {
            currentWeapon.currentAmmoInMag--;
        }
    }
}