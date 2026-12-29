using System.Collections;
using UnityEngine;

[RequireComponent(typeof(UnityEngine.AI.NavMeshAgent))]
public class ZombieAI : MonoBehaviour

{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Speed Variation")]
    [SerializeField] private bool randomizeSpeed = true;
    [SerializeField] private float minSpeed = 1.2f;
    [SerializeField] private float maxSpeed = 5.5f;
    [SerializeField] private float forcedSpeed = 2f;

    [Header("Combat")]
    [SerializeField] private float attackRange = 1.6f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float detectionRange = 120f;
    [SerializeField] private float repathInterval = 0.2f;

    private UnityEngine.AI.NavMeshAgent agent;
    private PlayerHealth targetHealth;
    private Barricade blockingBarricade;
    private float currentSpeed;
    private float lastRepathTime = -999f;
    private float lastAttackTime = -999f;
    private float lastBarricadeScanTime = -999f;
    private ZombieKind kind = ZombieKind.Shambler;
    private enum State { Chase, Attack, Dead }
    private State state = State.Chase;
    //private Rigidbody zombieRb;
    //private Animator zombieAnim;

    private void Awake()
    {
        agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        //zombieAnim = GetComponent<Animator>();
        currentSpeed = randomizeSpeed ? Random.Range(minSpeed, maxSpeed) : forcedSpeed;
        agent.speed = currentSpeed;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        //zombieRb = GetComponent<Rigidbody>();
        if (target == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) target = playerObj.transform;
        }

        CacheTargetHealth();
        int night = GunsmithGameManager.Instance != null ? GunsmithGameManager.Instance.Day : 1;
        ApplyNightTuning(night);
    }

    public void ApplyNightTuning(int night)
    {
        ApplyKindTuning(night, kind);
    }

    public void ApplyKindTuning(int night, ZombieKind zombieKind)
    {
        kind = zombieKind;
        attackDamage = RunRules.ZombieAttackDamage(night);
        if (RunRules.IsDemoMode || kind == ZombieKind.Sprinter || kind == ZombieKind.Bruiser)
        {
            currentSpeed = RunRules.ZombieMoveSpeed(kind);
            randomizeSpeed = false;
            if (agent != null) agent.speed = currentSpeed;
        }
    }

    // Update is called once per frame
    private void Update()
    {
        if (state == State.Dead || target == null) return;

        if (targetHealth == null) CacheTargetHealth();
        if (targetHealth != null && targetHealth.IsDead)
        {
            if (agent.hasPath) agent.ResetPath();
            agent.isStopped = true;
            return;
        }

        RefreshBlockingBarricade();
        if (blockingBarricade != null)
        {
            EnterAttackState();
            return;
        }

        float distToTarget = Vector3.Distance(transform.position, target.position);

        if (distToTarget > detectionRange)
        {
            if (agent.hasPath) agent.ResetPath();
            return;
        }

        if (distToTarget <= attackRange)
            EnterAttackState();
        else
            EnterChaseState();

        //if (zombieAnim != null)
            //zombieAnim.SetFloat("Speed", agent.velocity.magnitude);
    }

    private void EnterChaseState()
    {
        state = State.Chase;
        agent.isStopped = false;

        if (Time.time - lastRepathTime >= repathInterval)
        {
            agent.SetDestination(target.position);
            lastRepathTime = Time.time;
        }
    }

    private void EnterAttackState()
    {
        state = State.Attack;
        agent.isStopped = true;
        agent.ResetPath();
        FaceTarget();

        if (Time.time - lastAttackTime >= attackCooldown)
        {
            lastAttackTime = Time.time;
            PerformAttack();
        }
    }

    private void PerformAttack()
    {
        if (blockingBarricade != null)
        {
            blockingBarricade.TakeDamage(new DamageInfo
            {
                damage = attackDamage,
                armorPen = 0f,
                hitZone = Enums.HitZone.Unspecified
            });
            return;
        }

        if (targetHealth != null && targetHealth.IsDead) return;
        if (!HasLineOfSightToTarget()) return;

        IDamageable victim = target.GetComponentInParent<IDamageable>();
        if (victim == null) return;

        victim.TakeDamage(new DamageInfo
        {
            damage = attackDamage,
            armorPen = 0f,
            hitZone = Enums.HitZone.Unspecified
        });
    }

    private void RefreshBlockingBarricade()
    {
        bool cacheAlive = blockingBarricade != null;
        if (cacheAlive && !RunRules.ShouldRefreshBarricadeScan(Time.time, lastBarricadeScanTime, repathInterval))
            return;
        if (!cacheAlive && lastBarricadeScanTime > 0f &&
            !RunRules.ShouldRefreshBarricadeScan(Time.time, lastBarricadeScanTime, repathInterval))
            return;

        blockingBarricade = FindBlockingBarricade();
        lastBarricadeScanTime = Time.time;
    }

    private Barricade FindBlockingBarricade()
    {
        Barricade[] barricades = FindObjectsByType<Barricade>(FindObjectsSortMode.None);
        Barricade best = null;
        float bestDist = attackRange + 0.35f;
        foreach (var barricade in barricades)
        {
            if (barricade == null) continue;
            float dist = Vector3.Distance(transform.position, barricade.transform.position);
            if (dist > bestDist) continue;
            if (!IsBarricadeBlocking(barricade, dist)) continue;
            bestDist = dist;
            best = barricade;
        }
        return best;
    }

    private bool IsBarricadeBlocking(Barricade barricade, float dist)
    {
        if (barricade == null) return false;
        if (dist <= attackRange) return true;
        if (target == null) return false;

        Vector3 origin = transform.position + Vector3.up * 1.0f;
        Vector3 dest = target.position + Vector3.up * 1.0f;
        Vector3 delta = dest - origin;
        float distance = delta.magnitude;
        if (distance <= 0.01f) return false;

        RaycastHit[] hits = Physics.RaycastAll(origin, delta.normalized, distance, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            Barricade hitBarricade = hit.collider != null ? hit.collider.GetComponentInParent<Barricade>() : null;
            if (hitBarricade == barricade) return true;
        }
        return false;
    }

    private void CacheTargetHealth()
    {
        targetHealth = target != null ? target.GetComponentInParent<PlayerHealth>() : null;
    }

    private bool HasLineOfSightToTarget()
    {
        Vector3 origin = transform.position + Vector3.up * 1.0f;
        Vector3 dest = target.position + Vector3.up * 1.0f;
        Vector3 delta = dest - origin;
        float distance = delta.magnitude;
        if (distance <= 0.01f) return true;

        RaycastHit[] hits = Physics.RaycastAll(origin, delta.normalized, distance, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            if (hit.transform == target || hit.transform.IsChildOf(target) || target.IsChildOf(hit.transform))
                return true;

            PlayerHealth hitHealth = hit.collider.GetComponentInParent<PlayerHealth>();
            if (hitHealth != null && hitHealth == targetHealth)
                return true;

            return false;
        }

        return true;
    }

    private void FaceTarget()
    {
        Vector3 lookAt = blockingBarricade != null ? blockingBarricade.transform.position : target.position;
        Vector3 dir = lookAt - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        Quaternion lookRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 10f);
    }

    public void Die()
    {
        state = State.Dead;
        agent.isStopped = true;
        agent.updatePosition = false;
        agent.updateRotation = false;
        if (agent.hasPath) agent.ResetPath();

        StartCoroutine(FallOver());
    }

    private IEnumerator FallOver()
    {
        Collider col = GetComponent<Collider>();
        float groundY = col != null ? col.bounds.min.y : transform.position.y;
        Vector3 pivotPoint = new Vector3(transform.position.x, groundY, transform.position.z);

        Vector3 axis = transform.forward;

        float totalAngle = 90f;
        float duration = 0.5f;
        float elapsed = 0f;
        float previousAngle = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float currentAngle = Mathf.Lerp(0f, totalAngle, t);
            float delta = currentAngle - previousAngle;

            Vector3 beforeRot = transform.eulerAngles;
            transform.RotateAround(pivotPoint, axis, delta);
            Vector3 afterRot = transform.eulerAngles;

            previousAngle = currentAngle;
            yield return null;
        }
    }
}