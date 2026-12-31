using UnityEngine;

[DefaultExecutionOrder(-100)]
public class ShopSceneBootstrap : MonoBehaviour
{
    public PartCatalog catalog;
    public GameObject zombiePrefab;
    public GameObject tankZombiePrefab;
    private bool campaignSceneRestored;

    private void Awake()
    {
        Time.timeScale = 1f;
        EnsureCore();
        WireExistingStations();
        EnsureMissingStations();
        EnsurePlayerAndCameraTags();
        EnsurePlayerRig();
        DisableConflictingHarness();
        EnsurePresentation();
        BakeNav();
    }

    public static void EnsurePlayerAndCameraTags()
    {
        GameObject playerRoot = FindPlayerRoot();
        if (playerRoot != null && playerRoot.tag != RunRules.PlayerTag)
            playerRoot.tag = RunRules.PlayerTag;

        Camera playerCamera = null;
        if (playerRoot != null)
            playerCamera = playerRoot.GetComponentInChildren<Camera>();
        if (playerCamera == null)
            playerCamera = Camera.main;
        if (playerCamera == null)
        {
            CameraMovement look = FindFirstObjectByType<CameraMovement>();
            if (look != null) playerCamera = look.GetComponent<Camera>();
        }

        if (playerCamera != null)
        {
            if (playerCamera.CompareTag(RunRules.PlayerTag) && (playerRoot == null || playerCamera.gameObject != playerRoot))
                playerCamera.tag = RunRules.MainCameraTag;
            if (!playerCamera.CompareTag(RunRules.MainCameraTag))
                playerCamera.tag = RunRules.MainCameraTag;
        }

        GameObject[] taggedPlayers = GameObject.FindGameObjectsWithTag(RunRules.PlayerTag);
        if (taggedPlayers != null)
        {
            for (int i = 0; i < taggedPlayers.Length; i++)
            {
                GameObject tagged = taggedPlayers[i];
                if (tagged == null) continue;
                if (playerRoot != null && tagged == playerRoot) continue;
                if (tagged.GetComponent<Camera>() != null || tagged.GetComponent<CameraMovement>() != null)
                    tagged.tag = RunRules.MainCameraTag;
            }
        }
    }

    private static GameObject FindPlayerRoot()
    {
        GameObject named = GameObject.Find("Player Character");
        if (named != null) return named;

        GameObject[] taggedPlayers = GameObject.FindGameObjectsWithTag(RunRules.PlayerTag);
        if (taggedPlayers != null)
        {
            for (int i = 0; i < taggedPlayers.Length; i++)
            {
                GameObject tagged = taggedPlayers[i];
                if (tagged == null) continue;
                if (tagged.GetComponent<PlayerMovement>() != null || tagged.GetComponent<Inventory>() != null)
                    return tagged;
            }
        }

        PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
        return movement != null ? movement.gameObject : null;
    }

    private void Start()
    {
        RestoreCampaignScene();
    }

    public void RestoreCampaignScene()
    {
        if (campaignSceneRestored) return;
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null)
            gm.TryApplyPendingRestore();
        if (gm != null && !RunRules.ShouldRestoreSceneAfterSnapshot(true))
            return;
        campaignSceneRestored = true;
        int presses = gm != null ? RunRules.RestoredPressCount(CreatePressSnapshot(gm)) : 1;
        EnsurePressCount(presses);
        RestorePlacedDefenses();
    }

    private static RunSnapshot CreatePressSnapshot(GunsmithGameManager gm)
    {
        return new RunSnapshot { ownedAmmoPresses = gm.OwnedAmmoPresses };
    }

    private void EnsureCore()
    {
        if (FindFirstObjectByType<RuntimePartLibrary>() == null)
        {
            GameObject libGo = new GameObject("RuntimePartLibrary");
            RuntimePartLibrary lib = libGo.AddComponent<RuntimePartLibrary>();
            lib.catalog = catalog != null ? catalog : Resources.Load<PartCatalog>("Gunsmith/GunsmithPartCatalog");
            lib.IndexCatalog();
        }
        else if (RuntimePartLibrary.Instance != null)
        {
            RuntimePartLibrary.Instance.IndexCatalog();
        }

        if (FindFirstObjectByType<GunsmithGameManager>() == null)
            new GameObject("GunsmithGameManager").AddComponent<GunsmithGameManager>();
        if (FindFirstObjectByType<DayNightController>() == null)
            new GameObject("DayNightController").AddComponent<DayNightController>();
        if (FindFirstObjectByType<DayNightManager>() == null)
            new GameObject("DayNightManager").AddComponent<DayNightManager>();
        if (FindFirstObjectByType<ShopSystems>() == null)
            new GameObject("ShopSystems").AddComponent<ShopSystems>();
        if (FindFirstObjectByType<ShopHud>() == null)
            new GameObject("ShopHud").AddComponent<ShopHud>();
        if (FindFirstObjectByType<WeaponsBenchUI>() == null)
            new GameObject("WeaponsBenchUI").AddComponent<WeaponsBenchUI>();
        if (FindFirstObjectByType<ComputerTerminalUI>() == null)
            new GameObject("ComputerTerminalUI").AddComponent<ComputerTerminalUI>();
        if (FindFirstObjectByType<ResearchStationUI>() == null)
            new GameObject("ResearchStationUI").AddComponent<ResearchStationUI>();
        if (FindFirstObjectByType<AmmoPressUI>() == null)
            new GameObject("AmmoPressUI").AddComponent<AmmoPressUI>();
        if (FindFirstObjectByType<GunRackUI>() == null)
            new GameObject("GunRackUI").AddComponent<GunRackUI>();
        if (FindFirstObjectByType<CustomerOrderUI>() == null)
            new GameObject("CustomerOrderUI").AddComponent<CustomerOrderUI>();
        if (FindFirstObjectByType<DefensePlacer>() == null)
            new GameObject("DefensePlacer").AddComponent<DefensePlacer>();
        if (FindFirstObjectByType<NightWaveSpawner>() == null)
        {
            NightWaveSpawner spawner = new GameObject("NightWaveSpawner").AddComponent<NightWaveSpawner>();
            spawner.zombiePrefab = zombiePrefab;
            spawner.tankZombiePrefab = tankZombiePrefab;
            if (RuntimePartLibrary.Instance != null && RuntimePartLibrary.Instance.catalog != null)
            {
                if (spawner.zombiePrefab == null) spawner.zombiePrefab = RuntimePartLibrary.Instance.catalog.zombiePrefab;
                if (spawner.tankZombiePrefab == null) spawner.tankZombiePrefab = RuntimePartLibrary.Instance.catalog.tankZombiePrefab;
            }
        }
        if (FindFirstObjectByType<ShopIntegrity>() == null)
            new GameObject("ShopIntegrity").AddComponent<ShopIntegrity>();
        if (FindFirstObjectByType<EndScreenUI>() == null)
            new GameObject("EndScreenUI").AddComponent<EndScreenUI>();

        EnsureLight();
        EnsureBreachZone();
        PlaceholderAudio.Ensure();
    }

    private void EnsurePresentation()
    {
        PlaceholderAudio.Ensure();
        YardReadability.Ensure();
        if (FindFirstObjectByType<WorldStationLabels>() == null)
            new GameObject("WorldStationLabels").AddComponent<WorldStationLabels>();
        if (FindFirstObjectByType<CombatViewmodel>() == null)
            new GameObject("CombatViewmodel").AddComponent<CombatViewmodel>();
    }

    private void WireExistingStations()
    {
        EnsureInteractable<BackDoor>("BackDoor");
        EnsureInteractable<StartNightBell>("StartNightBell");
        EnsureInteractable<ComputerTerminal>("ComputerTerminal");
        EnsureInteractable<ResearchStation>("ResearchStation");
        EnsureInteractable<WeaponsBench>("Weapons_Bench_Temp");
        BackDoor door = FindFirstObjectByType<BackDoor>();
        if (door != null)
        {
            GameObject inside = GameObject.Find("InsideSpawn");
            GameObject yard = GameObject.Find("YardSpawn");
            if (inside != null) door.insideSpawnPoint = inside.transform;
            if (yard != null) door.yardSpawnPoint = yard.transform;
        }
    }

    private void EnsureMissingStations()
    {
        EnsureStation("AmmoPress_1", new Vector3(204.2f, 0.6f, 2.4f), PrimitiveType.Cube, new Vector3(1.1f, 1.1f, 0.8f), go =>
        {
            AmmoPressStation press = go.AddComponent<AmmoPressStation>();
            press.pressIndex = 0;
        });
        EnsureStation("GunRack", new Vector3(204.2f, 1.1f, -2.6f), PrimitiveType.Cube, new Vector3(1.4f, 1.8f, 0.25f), go => go.AddComponent<GunRack>());
        EnsureStation("CustomerCounter", new Vector3(200f, 0.6f, 2.8f), PrimitiveType.Cube, new Vector3(2.2f, 1.1f, 0.7f), go => go.AddComponent<CustomerCounter>());
        EnsureStation("StartNightBell", new Vector3(RunRules.StartNightBellWorldX, RunRules.StartNightBellWorldY, RunRules.StartNightBellWorldZ), PrimitiveType.Cylinder, new Vector3(0.45f, 0.7f, 0.45f), go =>
        {
            if (go.GetComponent<StartNightBell>() == null) go.AddComponent<StartNightBell>();
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.material.color = new Color(0.72f, 0.82f, 0.95f);
        });
        EnsurePressCount(1);
        ApplyPlaceholderMesh("Weapons_Bench_Temp", "WeaponsBench");
        ApplyPlaceholderMesh("ComputerTerminal", "OfficePC");
        ApplyPlaceholderMesh("ResearchStation", "ResearchStation");
        ApplyPlaceholderMesh("BackDoor", "BackDoor");
        ApplyPlaceholderMesh("AmmoPress_1", "AmmoPress");
        ApplyPlaceholderMesh("GunRack", "GunRack");
        ApplyPlaceholderMesh("CustomerCounter", "CustomerCounter");
        int ownedPresses = GunsmithGameManager.Instance != null ? GunsmithGameManager.Instance.OwnedAmmoPresses : 1;
        for (int i = 2; i <= ownedPresses; i++)
            ApplyPlaceholderMesh("AmmoPress_" + i, "AmmoPress");
    }

    public static void EnsurePressCount(int count)
    {
        for (int i = 1; i < count; i++)
        {
            string name = "AmmoPress_" + (i + 1);
            if (GameObject.Find(name) != null) continue;
            int index = i;
            EnsureStation(name, new Vector3(204.2f, 0.6f, 2.4f - i * 1.1f), PrimitiveType.Cube, new Vector3(1.1f, 1.1f, 0.8f), go =>
            {
                AmmoPressStation press = go.AddComponent<AmmoPressStation>();
                press.pressIndex = index;
            });
            ApplyPlaceholderMesh(name, "AmmoPress");
        }
    }

    public static void SpawnDefense(DefenseKind kind, Vector3 point, float yaw, PlacedDefenseRecord record)
    {
        GameObject go = GameObject.CreatePrimitive(kind == DefenseKind.SpikeTrap || kind == DefenseKind.Mine ? PrimitiveType.Cylinder : PrimitiveType.Cube);
        go.name = kind.ToString();
        go.transform.position = point + Vector3.up * 0.4f;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Renderer renderer = go.GetComponent<Renderer>();
        if (kind == DefenseKind.Barricade)
        {
            go.transform.localScale = new Vector3(2.2f, 1.2f, 0.35f);
            go.AddComponent<Barricade>();
            if (renderer != null) renderer.material.color = new Color(0.38f, 0.34f, 0.30f);
        }
        else if (kind == DefenseKind.SpikeTrap)
        {
            go.transform.localScale = new Vector3(1.4f, 0.12f, 1.4f);
            Collider col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            go.AddComponent<SpikeTrap>();
            if (renderer != null) renderer.material.color = new Color(0.45f, 0.45f, 0.48f);
        }
        else if (kind == DefenseKind.Mine)
        {
            go.transform.localScale = new Vector3(0.45f, 0.08f, 0.45f);
            Collider col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            go.AddComponent<LandMine>();
            if (renderer != null) renderer.material.color = new Color(0.25f, 0.28f, 0.22f);
        }
        else
        {
            go.transform.localScale = new Vector3(0.7f, 1.1f, 0.7f);
            AmmoFedTurret turret = go.AddComponent<AmmoFedTurret>();
            if (record != null)
            {
                turret.loadedAmmo = record.turretAmmo;
                turret.ammoType = (Enums.AmmoType)record.turretAmmoType;
                if (RuntimePartLibrary.Instance != null)
                    turret.caliber = RuntimePartLibrary.Instance.GetCaliber(record.turretCaliberId);
            }
            if (renderer != null) renderer.material.color = new Color(0.30f, 0.36f, 0.42f);
        }
    }

    private void RestorePlacedDefenses()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        foreach (var rec in gm.PlacedDefenses)
            SpawnDefense((DefenseKind)rec.kind, new Vector3(rec.x, rec.y - 0.4f, rec.z), rec.yaw, rec);
    }

    private void EnsurePlayerRig()
    {
        EnsurePlayerAndCameraTags();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) player = FindPlayerRoot();
        if (player == null) return;
        PlayerInteract interact = player.GetComponent<PlayerInteract>();
        if (interact == null) interact = player.AddComponent<PlayerInteract>();
        Camera cam = player.GetComponentInChildren<Camera>();
        if (cam != null) interact.BindLookOrigin(cam.transform);
        if (ShopHud.Instance != null) interact.BindFallbackPrompt(ShopHud.Instance.promptText);

        LoadoutHotkeys hotkeys = player.GetComponent<LoadoutHotkeys>();
        if (hotkeys == null) hotkeys = player.AddComponent<LoadoutHotkeys>();
        hotkeys.inventory = player.GetComponent<Inventory>();
        hotkeys.equippedWeapon = player.GetComponentInChildren<EquippedWeapon>();
        hotkeys.attack = player.GetComponentInChildren<Attack>();

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null) health.Revive();
    }

    private void DisableConflictingHarness()
    {
        InventoryTestHarness harness = FindFirstObjectByType<InventoryTestHarness>();
        if (harness != null) harness.enabled = false;
    }

    private void BakeNav()
    {
        ShopNavMeshBaker baker = FindFirstObjectByType<ShopNavMeshBaker>();
        if (baker == null) baker = gameObject.AddComponent<ShopNavMeshBaker>();
        baker.Bake();
    }

    private void EnsureLight()
    {
        Light sun = null;
        foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional) sun = light;
        }
        if (sun == null)
        {
            GameObject go = new GameObject("Directional Light");
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
        sun.color = CampaignBalance.DaySunColor;
        sun.intensity = 1.45f;
        sun.useColorTemperature = false;

        if (GameObject.Find("ShopFillLight") == null)
        {
            GameObject fill = new GameObject("ShopFillLight");
            Light point = fill.AddComponent<Light>();
            point.type = LightType.Point;
            point.color = CampaignBalance.DaySunColor;
            point.intensity = 2.2f;
            point.range = 14f;
            fill.transform.position = new Vector3(200f, 2.6f, 0f);
        }
    }

    private void EnsureBreachZone()
    {
        if (GameObject.Find("ShopBreachZone") != null) return;
        GameObject zone = new GameObject("ShopBreachZone");
        zone.transform.position = new Vector3(200f, 1.2f, 0f);
        BoxCollider box = zone.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(9.2f, 2.6f, 7.2f);
        zone.AddComponent<ShopBreachZone>();
    }

    private static void EnsureInteractable<T>(string objectName) where T : Component
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null) return;
        if (go.GetComponent<T>() == null) go.AddComponent<T>();
        if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>();
    }

    private static void EnsureStation(string name, Vector3 pos, PrimitiveType primitive, Vector3 scale, System.Action<GameObject> setup)
    {
        GameObject go = GameObject.Find(name);
        if (go == null)
        {
            go = GameObject.CreatePrimitive(primitive);
            go.name = name;
        }
        go.transform.position = pos;
        go.transform.localScale = scale;
        setup(go);
    }

    public static Mesh LoadPlaceholderMesh(string meshName)
    {
        string path = RunRules.PlaceholderResourcePath(meshName);
        GameObject model = Resources.Load<GameObject>(path);
        if (model != null)
        {
            MeshFilter filter = model.GetComponentInChildren<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
                return filter.sharedMesh;
        }

        Mesh[] meshes = Resources.LoadAll<Mesh>(path);
        if (meshes != null)
        {
            for (int i = 0; i < meshes.Length; i++)
                if (meshes[i] != null) return meshes[i];
        }

        return Resources.Load<Mesh>(path);
    }

    private static void ApplyPlaceholderMesh(string objectName, string meshName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null) return;
        Mesh mesh = LoadPlaceholderMesh(meshName);
        if (mesh == null) return;
        MeshFilter filter = go.GetComponent<MeshFilter>();
        if (filter != null) filter.sharedMesh = mesh;
        go.transform.localScale = Vector3.one;
    }
}
