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
    private WaveSpawn[][] waves;
    private int waveIndex;
    private int spawnIndexInWave;
    private float waveBreakUntil;

    public int CurrentWave
    {
        get
        {
            if (!running || waves == null || waves.Length == 0) return 0;
            return waveIndex + 1;
        }
    }

    public int WaveCount
    {
        get { return waves != null ? waves.Length : 0; }
    }

    public int ZombiesAlive
    {
        get { return CountLivingZombies(); }
    }

    public void BeginNight(int day)
    {
        nightDay = day;
        waves = CampaignBalance.WavesForNight(day);
        waveIndex = 0;
        spawnIndexInWave = 0;
        remainingToSpawn = RunRules.CountWaveZombies(waves);
        alive = 0;
        running = true;
        nextSpawn = Time.time + 0.5f;
        waveBreakUntil = 0f;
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
        waveIndex = 0;
        spawnIndexInWave = 0;
    }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (!running || gm == null || gm.Phase != GamePhase.NightDefense) return;

        if (Time.time < waveBreakUntil) return;

        if (remainingToSpawn > 0 && Time.time >= nextSpawn)
        {
            SpawnOne();
            remainingToSpawn -= 1;
            nextSpawn = Time.time + RunRules.NightSpawnInterval(nightDay);
        }

        alive = CountLivingZombies();
        if (CurrentWaveFullySpawned() && alive <= 0)
        {
            if (HasMoreWaves())
            {
                waveIndex += 1;
                spawnIndexInWave = 0;
                waveBreakUntil = Time.time + RunRules.WaveBreakSeconds();
                nextSpawn = waveBreakUntil;
                ShopHud.ShowToast("Wave " + (waveIndex + 1) + " incoming.");
                return;
            }

            if (remainingToSpawn <= 0)
            {
                running = false;
                gm.NotifyNightSurvived();
                ShopHud.ShowToast(gm.Phase == GamePhase.Victory
                    ? "Night " + RunRules.TotalNights + " survived. The shop holds."
                    : "Night survived.");
            }
        }
    }

    private bool CurrentWaveFullySpawned()
    {
        WaveSpawn[] wave = CurrentWaveDefinition();
        if (wave == null) return remainingToSpawn <= 0;
        int needed = 0;
        for (int i = 0; i < wave.Length; i++)
            if (wave[i] != null) needed += wave[i].count;
        return spawnIndexInWave >= needed;
    }

    private bool HasMoreWaves()
    {
        return waves != null && waveIndex + 1 < waves.Length;
    }

    private WaveSpawn[] CurrentWaveDefinition()
    {
        if (waves == null || waveIndex < 0 || waveIndex >= waves.Length) return null;
        return waves[waveIndex];
    }

    private void SpawnOne()
    {
        ZombieKind kind = NextKind();
        bool tankPrefab = kind == ZombieKind.Tank || kind == ZombieKind.Bruiser;
        GameObject prefab = tankPrefab && tankZombiePrefab != null ? tankZombiePrefab : zombiePrefab;
        Vector3 pos = spawnCenter.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-4f, 4f));
        GameObject zombie;
        if (prefab != null)
        {
            zombie = Instantiate(prefab, pos, Quaternion.identity);
        }
        else
        {
            zombie = CreateFallbackZombie(pos, kind);
        }
        zombie.name = "NightZombie";
        EnsureTriggerBody(zombie);
        ApplyNightStats(zombie, kind);
        spawnIndexInWave += 1;
    }

    private ZombieKind NextKind()
    {
        if (!RunRules.IsDemoMode)
        {
            bool tank = RunRules.ShouldSpawnTankZombie(nightDay, remainingToSpawn);
            return tank ? ZombieKind.Tank : ZombieKind.Shambler;
        }

        WaveSpawn[] wave = CurrentWaveDefinition();
        if (wave == null) return ZombieKind.Shambler;
        int cursor = spawnIndexInWave;
        for (int i = 0; i < wave.Length; i++)
        {
            if (wave[i] == null || wave[i].count <= 0) continue;
            if (cursor < wave[i].count) return wave[i].kind;
            cursor -= wave[i].count;
        }
        return ZombieKind.Shambler;
    }

    private static GameObject CreateFallbackZombie(Vector3 pos, ZombieKind kind)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.transform.position = pos;
        go.tag = "Enemy";
        if (kind == ZombieKind.Tank || kind == ZombieKind.Bruiser)
            go.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        else if (kind == ZombieKind.Sprinter)
            go.transform.localScale = new Vector3(0.85f, 0.95f, 0.85f);
        go.AddComponent<UnityEngine.AI.NavMeshAgent>();
        go.AddComponent<EnemyHealth>();
        go.AddComponent<ZombieAI>();
        EnsureTriggerBody(go);
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null)
        {
            if (kind == ZombieKind.Tank || kind == ZombieKind.Bruiser)
                renderer.material.color = new Color(0.28f, 0.32f, 0.30f);
            else if (kind == ZombieKind.Sprinter)
                renderer.material.color = new Color(0.42f, 0.55f, 0.38f);
            else
                renderer.material.color = new Color(0.35f, 0.48f, 0.32f);
        }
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

    private void ApplyNightStats(GameObject zombie, ZombieKind kind)
    {
        if (zombie == null) return;
        bool armored = kind == ZombieKind.Tank || kind == ZombieKind.Bruiser;
        EnemyHealth health = zombie.GetComponent<EnemyHealth>();
        if (health != null)
            health.Configure(RunRules.ZombieMaxHealth(nightDay, kind), RunRules.ZombieArmorRating(nightDay, kind));
        ZombieAI ai = zombie.GetComponent<ZombieAI>();
        if (ai != null)
            ai.ApplyKindTuning(nightDay, kind);
        if (armored && zombie.transform.localScale.x < 1.2f)
            zombie.transform.localScale = new Vector3(1.35f, 1.35f, 1.35f);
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
