using UnityEngine;

public class NightWaveSpawner : MonoBehaviour
{
    public GameObject zombiePrefab;
    public GameObject tankZombiePrefab;
    public Transform spawnCenter;

    private int remainingToSpawn;
    private int alive;
    private float nextSpawn;
    private bool running;
    private int nightDay;

    public void BeginNight(int day)
    {
        nightDay = day;
        remainingToSpawn = RunRules.ZombiesForNight(day);
        alive = 0;
        running = true;
        nextSpawn = Time.time + 0.5f;
        if (spawnCenter == null)
        {
            GameObject marker = GameObject.Find("ZombieSpawn");
            if (marker == null)
            {
                marker = new GameObject("ZombieSpawn");
                marker.transform.position = new Vector3(200f, 1f, -42f);
            }
            spawnCenter = marker.transform;
        }
    }

    public void StopNight()
    {
        running = false;
        remainingToSpawn = 0;
        alive = 0;
    }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (!running || gm == null || gm.Phase != GamePhase.NightDefense) return;

        if (remainingToSpawn > 0 && Time.time >= nextSpawn)
        {
            SpawnOne();
            remainingToSpawn -= 1;
            nextSpawn = Time.time + RunRules.NightSpawnInterval(nightDay);
        }

        alive = CountLivingZombies();
        if (remainingToSpawn <= 0 && alive <= 0)
        {
            running = false;
            gm.NotifyNightSurvived();
            ShopHud.ShowToast(gm.Phase == GamePhase.Victory ? "Night 30 survived. The shop holds." : "Night survived.");
        }
    }

    private void SpawnOne()
    {
        bool tank = RunRules.ShouldSpawnTankZombie(nightDay, remainingToSpawn);
        GameObject prefab = tank && tankZombiePrefab != null ? tankZombiePrefab : zombiePrefab;
        Vector3 pos = spawnCenter.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-4f, 4f));
        GameObject zombie;
        if (prefab != null)
        {
            zombie = Instantiate(prefab, pos, Quaternion.identity);
        }
        else
        {
            zombie = CreateFallbackZombie(pos, tank);
        }
        zombie.name = "NightZombie";
        EnsureTriggerBody(zombie);
        ApplyNightStats(zombie, tank);
    }

    private static GameObject CreateFallbackZombie(Vector3 pos, bool tank)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.transform.position = pos;
        go.tag = "Enemy";
        if (tank) go.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        go.AddComponent<UnityEngine.AI.NavMeshAgent>();
        go.AddComponent<EnemyHealth>();
        go.AddComponent<ZombieAI>();
        EnsureTriggerBody(go);
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null)
            renderer.material.color = tank ? new Color(0.28f, 0.32f, 0.30f) : new Color(0.35f, 0.48f, 0.32f);
        return go;
    }

    public static void EnsureTriggerBody(GameObject zombie)
    {
        if (zombie == null) return;
        Rigidbody rb = zombie.GetComponent<Rigidbody>();
        if (rb == null) rb = zombie.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
    }

    private void ApplyNightStats(GameObject zombie, bool tank)
    {
        if (zombie == null) return;
        EnemyHealth health = zombie.GetComponent<EnemyHealth>();
        if (health != null)
            health.Configure(RunRules.ZombieMaxHealth(nightDay, tank), RunRules.ZombieArmorRating(nightDay, tank));
        ZombieAI ai = zombie.GetComponent<ZombieAI>();
        if (ai != null)
            ai.ApplyNightTuning(nightDay);
    }

    private static int CountLivingZombies()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        int count = 0;
        foreach (var enemy in enemies)
            if (RunRules.CountsAsLivingEnemy(enemy != null, enemy != null && enemy.IsDead)) count++;
        return count;
    }
}
