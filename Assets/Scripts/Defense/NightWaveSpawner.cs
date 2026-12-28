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

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (!running || gm == null || gm.Phase != GamePhase.NightDefense) return;

        if (remainingToSpawn > 0 && Time.time >= nextSpawn)
        {
            SpawnOne();
            remainingToSpawn -= 1;
            nextSpawn = Time.time + (nightDay >= 30 ? 0.18f : 0.45f);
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
        GameObject prefab = zombiePrefab;
        if (nightDay >= 30 && tankZombiePrefab != null && remainingToSpawn % 8 == 0)
            prefab = tankZombiePrefab;
        Vector3 pos = spawnCenter.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-4f, 4f));
        GameObject zombie;
        if (prefab != null)
        {
            zombie = Instantiate(prefab, pos, Quaternion.identity);
        }
        else
        {
            zombie = CreateFallbackZombie(pos);
        }
        zombie.name = "NightZombie";
    }

    private static GameObject CreateFallbackZombie(Vector3 pos)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.transform.position = pos;
        go.tag = "Enemy";
        go.AddComponent<UnityEngine.AI.NavMeshAgent>();
        go.AddComponent<EnemyHealth>();
        go.AddComponent<ZombieAI>();
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null) renderer.material.color = new Color(0.35f, 0.48f, 0.32f);
        return go;
    }

    private static int CountLivingZombies()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        int count = 0;
        foreach (var enemy in enemies)
            if (enemy != null) count++;
        return count;
    }
}
