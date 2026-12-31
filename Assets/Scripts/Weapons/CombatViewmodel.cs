using System.Collections.Generic;
using UnityEngine;

public class CombatViewmodel : MonoBehaviour
{
    public const int ViewmodelLayer = 8;

    public static CombatViewmodel Instance { get; private set; }

    private Transform gunRoot;
    private Transform muzzle;
    private GameObject muzzleQuad;
    private Light muzzleLight;
    private Vector3 restLocalPos = new Vector3(0.26f, -0.22f, 0.48f);
    private Quaternion restLocalRot = Quaternion.identity;
    private float recoilUntil;
    private float muzzleUntil;
    private Camera overlayCamera;
    private Material gunMaterial;
    private Material flashMaterial;
    private Material sparkMaterial;
    private readonly List<Spark> sparks = new List<Spark>();
    private readonly List<HitFlash> flashes = new List<HitFlash>();
    private bool subscribedEnemyEvents;
    private Attack cachedAttack;
    private MaterialPropertyBlock flashBlock;
    private readonly Dictionary<EnemyHealth, Renderer[]> enemyRenderers = new Dictionary<EnemyHealth, Renderer[]>();
    private readonly List<EnemyHealth> staleEnemyKeys = new List<EnemyHealth>();

    private class Spark
    {
        public Transform transform;
        public float until;
        public Vector3 velocity;
    }

    private class HitFlash
    {
        public Renderer renderer;
        public float until;
    }

    private void Awake()
    {
        Instance = this;
        EnsureMaterials();
        BuildGun();
        BuildPool();
        BindCamera();
        SubscribeEnemyEvents();
    }

    private void OnEnable()
    {
        SubscribeEnemyEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEnemyEvents();
        ClearRendererCache();
    }

    private void OnDestroy()
    {
        UnsubscribeEnemyEvents();
        ClearRendererCache();
    }

    private void LateUpdate()
    {
        BindCamera();
        bool show = ShouldShow();
        if (gunRoot != null) gunRoot.gameObject.SetActive(show);
        if (overlayCamera != null) overlayCamera.enabled = show;

        if (gunRoot != null && show)
        {
            float now = Time.time;
            float t = recoilUntil > now ? Mathf.Clamp01((recoilUntil - now) / RunRules.ViewmodelRecoilSeconds) : 0f;
            float damp = t * t;
            gunRoot.localPosition = restLocalPos + new Vector3(0f, 0f, -0.06f * damp);
            gunRoot.localRotation = restLocalRot * Quaternion.Euler(-4f * damp, 0f, 0f);
        }

        bool flashOn = Time.time < muzzleUntil && show;
        if (muzzleQuad != null) muzzleQuad.SetActive(flashOn);
        if (muzzleLight != null) muzzleLight.enabled = flashOn;

        UpdateSparks();
        UpdateFlashes();
        PruneRendererCache();
    }

    public static void NotifyFired()
    {
        if (Instance == null) return;
        Instance.recoilUntil = Time.time + RunRules.ViewmodelRecoilSeconds;
        Instance.muzzleUntil = Time.time + RunRules.MuzzleFlashSeconds;
        PlaceholderAudio.PlayShot();
    }

    public static void NotifyDryFire()
    {
        PlaceholderAudio.PlayDryFire();
    }

    public static void NotifyImpact(Vector3 point)
    {
        if (Instance == null) return;
        Instance.SpawnSparks(point);
    }

    private void SubscribeEnemyEvents()
    {
        if (subscribedEnemyEvents) return;
        EnemyHealth.Damaged += OnEnemyDamaged;
        EnemyHealth.Killed += OnEnemyKilled;
        subscribedEnemyEvents = true;
    }

    private void UnsubscribeEnemyEvents()
    {
        if (!subscribedEnemyEvents) return;
        EnemyHealth.Damaged -= OnEnemyDamaged;
        EnemyHealth.Killed -= OnEnemyKilled;
        subscribedEnemyEvents = false;
    }

    private void OnEnemyDamaged(EnemyHealth enemy, float damageDealt)
    {
        if (enemy != null) FlashEnemy(enemy);
        PlaceholderAudio.PlayHitConfirm(false);
        PlaceholderAudio.PlayZombieHit();
    }

    private void OnEnemyKilled(EnemyHealth enemy)
    {
        if (enemy != null)
        {
            FlashEnemy(enemy);
            enemyRenderers.Remove(enemy);
        }
        PlaceholderAudio.PlayHitConfirm(true);
        PlaceholderAudio.PlayZombieDie();
    }

    private bool ShouldShow()
    {
        if (ShopHud.IsUiOpen) return false;
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null && (gm.Phase == GamePhase.Victory || gm.Phase == GamePhase.Defeat))
            return false;
        if (cachedAttack == null) cachedAttack = FindFirstObjectByType<Attack>();
        return cachedAttack != null && cachedAttack.currentWeapon != null;
    }

    private void BindCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        if (gunRoot != null && gunRoot.parent != cam.transform)
        {
            gunRoot.SetParent(cam.transform, false);
            gunRoot.localPosition = restLocalPos;
            gunRoot.localRotation = restLocalRot;
        }

        cam.cullingMask &= ~(1 << ViewmodelLayer);
        if (overlayCamera == null)
        {
            GameObject overlayGo = new GameObject("ViewmodelCamera");
            overlayGo.transform.SetParent(cam.transform, false);
            overlayCamera = overlayGo.AddComponent<Camera>();
            overlayCamera.clearFlags = CameraClearFlags.Depth;
            overlayCamera.cullingMask = 1 << ViewmodelLayer;
            overlayCamera.depth = cam.depth + 1;
            overlayCamera.nearClipPlane = 0.01f;
            overlayCamera.fieldOfView = cam.fieldOfView;
        }
        overlayCamera.fieldOfView = cam.fieldOfView;
    }

    private void BuildGun()
    {
        GameObject root = new GameObject("PlaceholderViewmodel");
        gunRoot = root.transform;
        SetLayer(root, ViewmodelLayer);

        CreatePart("Receiver", PrimitiveType.Cube, new Vector3(0f, 0f, 0.02f), new Vector3(0.07f, 0.09f, 0.28f));
        CreatePart("Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.24f), new Vector3(0.035f, 0.12f, 0.035f), Quaternion.Euler(90f, 0f, 0f));
        CreatePart("Grip", PrimitiveType.Cube, new Vector3(0f, -0.09f, -0.04f), new Vector3(0.045f, 0.12f, 0.06f));

        GameObject muzzleGo = new GameObject("Muzzle");
        muzzle = muzzleGo.transform;
        muzzle.SetParent(gunRoot, false);
        muzzle.localPosition = new Vector3(0f, 0.02f, 0.38f);
        SetLayer(muzzleGo, ViewmodelLayer);

        muzzleQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        muzzleQuad.name = "MuzzleFlash";
        muzzleQuad.transform.SetParent(muzzle, false);
        muzzleQuad.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
        DestroyCollider(muzzleQuad);
        SetLayer(muzzleQuad, ViewmodelLayer);
        Renderer flashRenderer = muzzleQuad.GetComponent<Renderer>();
        if (flashRenderer != null) flashRenderer.sharedMaterial = flashMaterial;
        muzzleQuad.SetActive(false);

        GameObject lightGo = new GameObject("MuzzleLight");
        lightGo.transform.SetParent(muzzle, false);
        muzzleLight = lightGo.AddComponent<Light>();
        muzzleLight.type = LightType.Point;
        muzzleLight.color = new Color(0.86f, 0.93f, 1f, 1f);
        muzzleLight.intensity = 3.5f;
        muzzleLight.range = 4.5f;
        muzzleLight.enabled = false;
        SetLayer(lightGo, ViewmodelLayer);
    }

    private void CreatePart(string name, PrimitiveType type, Vector3 localPos, Vector3 scale)
    {
        CreatePart(name, type, localPos, scale, Quaternion.identity);
    }

    private void CreatePart(string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Quaternion localRot)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(gunRoot, false);
        part.transform.localPosition = localPos;
        part.transform.localRotation = localRot;
        part.transform.localScale = scale;
        DestroyCollider(part);
        SetLayer(part, ViewmodelLayer);
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = gunMaterial;
    }

    private void BuildPool()
    {
        for (int i = 0; i < 12; i++)
        {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spark.name = "HitSpark";
            spark.transform.localScale = Vector3.one * 0.04f;
            DestroyCollider(spark);
            Renderer renderer = spark.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = sparkMaterial;
            spark.SetActive(false);
            sparks.Add(new Spark { transform = spark.transform });
        }
    }

    private void SpawnSparks(Vector3 point)
    {
        int spawned = 0;
        for (int i = 0; i < sparks.Count && spawned < 4; i++)
        {
            Spark spark = sparks[i];
            if (spark.transform.gameObject.activeSelf) continue;
            spark.transform.position = point;
            spark.transform.gameObject.SetActive(true);
            spark.until = Time.time + RunRules.HitSparkSeconds;
            spark.velocity = Random.onUnitSphere * 1.6f;
            spawned++;
        }
    }

    private void UpdateSparks()
    {
        for (int i = 0; i < sparks.Count; i++)
        {
            Spark spark = sparks[i];
            if (!spark.transform.gameObject.activeSelf) continue;
            if (Time.time >= spark.until)
            {
                spark.transform.gameObject.SetActive(false);
                continue;
            }
            spark.transform.position += spark.velocity * Time.deltaTime;
        }
    }

    private void FlashEnemy(EnemyHealth enemy)
    {
        Renderer[] renderers = GetCachedRenderers(enemy);
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null) continue;
            HitFlash existing = null;
            for (int f = 0; f < flashes.Count; f++)
            {
                if (flashes[f].renderer == renderer) existing = flashes[f];
            }
            if (existing == null)
            {
                existing = new HitFlash { renderer = renderer };
                flashes.Add(existing);
            }
            if (flashBlock == null) flashBlock = new MaterialPropertyBlock();
            flashBlock.Clear();
            flashBlock.SetColor("_Color", Color.white);
            flashBlock.SetColor("_BaseColor", Color.white);
            renderer.SetPropertyBlock(flashBlock);
            existing.until = Time.time + RunRules.ZombieHitFlashSeconds;
        }
    }

    private Renderer[] GetCachedRenderers(EnemyHealth enemy)
    {
        if (enemy == null) return null;
        Renderer[] cached;
        if (enemyRenderers.TryGetValue(enemy, out cached) && cached != null)
            return cached;
        cached = enemy.GetComponentsInChildren<Renderer>();
        enemyRenderers[enemy] = cached;
        return cached;
    }

    private void PruneRendererCache()
    {
        staleEnemyKeys.Clear();
        foreach (var kv in enemyRenderers)
        {
            if (kv.Key == null) staleEnemyKeys.Add(kv.Key);
        }
        for (int i = 0; i < staleEnemyKeys.Count; i++)
            enemyRenderers.Remove(staleEnemyKeys[i]);
    }

    private void ClearRendererCache()
    {
        enemyRenderers.Clear();
        staleEnemyKeys.Clear();
    }

    private void UpdateFlashes()
    {
        for (int i = flashes.Count - 1; i >= 0; i--)
        {
            HitFlash flash = flashes[i];
            if (flash.renderer == null)
            {
                flashes.RemoveAt(i);
                continue;
            }
            if (Time.time >= flash.until)
            {
                flash.renderer.SetPropertyBlock(null);
                flashes.RemoveAt(i);
            }
        }
    }

    private void EnsureMaterials()
    {
        gunMaterial = MakeMaterial(new Color(0.22f, 0.26f, 0.30f, 1f));
        flashMaterial = MakeMaterial(new Color(0.90f, 0.95f, 1f, 1f));
        sparkMaterial = MakeMaterial(new Color(0.95f, 0.78f, 0.42f, 1f));
    }

    private static Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material material = shader != null ? new Material(shader) : new Material(Shader.Find("Hidden/InternalErrorShader"));
        material.color = color;
        return material;
    }

    private static void DestroyCollider(GameObject go)
    {
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
    }

    private static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        for (int i = 0; i < go.transform.childCount; i++)
            SetLayer(go.transform.GetChild(i).gameObject, layer);
    }
}
