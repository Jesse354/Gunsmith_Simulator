using UnityEngine;

public class DefensePlacer : MonoBehaviour
{
    public DefenseKind selected = DefenseKind.Barricade;
    public bool placing;
    public bool SuppressFireUntilMouseUp { get; private set; }

    private const float PlaceRange = RunRules.DefensePlaceRange;
    private const float KeyRotateDegrees = RunRules.DefenseKeyRotateDegrees;
    private const float ScrollRotateDegrees = RunRules.DefenseScrollRotateDegrees;

    private GameObject preview;
    private Renderer previewRenderer;
    private Material ghostMaterial;
    private MaterialPropertyBlock previewBlock;
    private readonly Collider[] overlapHits = new Collider[32];
    private DefenseKind previewKind;
    private float yaw;
    private bool previewValid;
    private bool previewTintValid;
    private bool previewTintInitialized;
    private string previewBlockReason;

    private void Update()
    {
        if (SuppressFireUntilMouseUp && !Input.GetMouseButton(0))
            SuppressFireUntilMouseUp = false;

        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        if (!RunRules.DefensePlacementInputAllowed(RunRules.MainMenuHoldsGameplay()))
        {
            if (placing)
            {
                placing = false;
                if (Input.GetMouseButton(0)) SuppressFireUntilMouseUp = true;
            }
            DestroyPreview();
            return;
        }
        if (!RunRules.CanPlaceDefenses(gm.Phase))
        {
            if (placing)
            {
                placing = false;
                if (Input.GetMouseButton(0)) SuppressFireUntilMouseUp = true;
            }
            DestroyPreview();
            return;
        }
        if (ShopHud.IsUiOpen)
        {
            DestroyPreview();
            return;
        }

        DefenseKind previous = selected;
        if (Input.GetKeyDown(KeyCode.Alpha5)) selected = DefenseKind.Barricade;
        if (Input.GetKeyDown(KeyCode.Alpha6)) selected = DefenseKind.SpikeTrap;
        if (Input.GetKeyDown(KeyCode.Alpha7)) selected = DefenseKind.Mine;
        if (Input.GetKeyDown(KeyCode.Alpha8)) selected = DefenseKind.Turret;
        if (selected != previous)
            DestroyPreview();

        if (Input.GetKeyDown(KeyCode.G))
        {
            placing = !placing;
            if (!placing)
            {
                SuppressFireUntilMouseUp = true;
                DestroyPreview();
            }
        }

        if (!placing)
        {
            DestroyPreview();
            return;
        }

        HandleRotationInput();
        UpdatePreview(gm);

        if (!Input.GetMouseButtonDown(0)) return;

        Camera cam = GetPlacementCamera();
        if (cam == null) return;
        RaycastHit hit;
        if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, PlaceRange))
        {
            ShopHud.ShowToast("Out of range.");
            return;
        }

        if (!EvaluatePlacement(gm, hit.point, true))
        {
            if (!string.IsNullOrEmpty(previewBlockReason))
                ShopHud.ShowToast(previewBlockReason);
            return;
        }

        TryPlace(hit.point);
    }

    private void OnDisable()
    {
        DestroyPreview();
    }

    private void OnDestroy()
    {
        DestroyPreview();
        if (ghostMaterial != null)
        {
            Destroy(ghostMaterial);
            ghostMaterial = null;
        }
    }

    public void ClearPlacementMode()
    {
        if (placing && Input.GetMouseButton(0))
            SuppressFireUntilMouseUp = true;
        placing = false;
        DestroyPreview();
    }

    public bool TryPlace(Vector3 point)
    {
        if (!RunRules.DefensePlacementInputAllowed(RunRules.MainMenuHoldsGameplay()))
            return false;
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || !gm.ConsumeOwnedDefense(selected))
        {
            ShopHud.ShowToast("No " + selected + " in stock.");
            return false;
        }

        ShopSceneBootstrap.SpawnDefense(selected, point, yaw, null);
        ShopHud.ShowToast("Placed " + selected);
        return true;
    }

    private void HandleRotationInput()
    {
        if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Z))
            yaw += KeyRotateDegrees;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
            yaw += scroll * ScrollRotateDegrees;

        yaw = Mathf.Repeat(yaw, 360f);
    }

    private void UpdatePreview(GunsmithGameManager gm)
    {
        Camera cam = GetPlacementCamera();
        if (cam == null)
        {
            DestroyPreview();
            return;
        }

        RaycastHit hit;
        bool inRange = Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, PlaceRange);
        if (!inRange)
        {
            if (preview != null) preview.SetActive(false);
            previewValid = false;
            previewBlockReason = "Out of range.";
            return;
        }

        EnsurePreview();
        if (preview == null) return;
        preview.SetActive(true);
        preview.transform.position = hit.point + Vector3.up * 0.4f;
        preview.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        previewValid = EvaluatePlacement(gm, hit.point, true);
        ApplyPreviewTint(previewValid);
    }

    private bool EvaluatePlacement(GunsmithGameManager gm, Vector3 point, bool inRange)
    {
        previewBlockReason = null;
        if (!inRange)
        {
            previewBlockReason = "Out of range.";
            return false;
        }
        if (gm == null || gm.GetOwnedDefense(selected) <= 0)
        {
            previewBlockReason = "No " + selected + " in stock.";
            return false;
        }
        if (OverlapsBlocker(point))
        {
            previewBlockReason = "Can't place there.";
            return false;
        }
        return true;
    }

    private bool OverlapsBlocker(Vector3 point)
    {
        Vector3 center = point + Vector3.up * 0.4f;
        Vector3 halfExtents = DefenseHalfExtents(selected);
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        if (!Physics.CheckBox(center, halfExtents, rotation, ~0, QueryTriggerInteraction.Collide))
            return false;

        int hitCount = Physics.OverlapBoxNonAlloc(center, halfExtents, overlapHits, rotation, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < hitCount; i++)
        {
            if (IsIgnoredOverlap(overlapHits[i])) continue;
            return true;
        }
        return false;
    }

    private bool IsIgnoredOverlap(Collider col)
    {
        if (col == null) return true;
        if (preview != null && (col.gameObject == preview || col.transform.IsChildOf(preview.transform)))
            return true;
        if (col.CompareTag("Ground")) return true;
        string objectName = col.gameObject.name;
        if (objectName == "Yard" || objectName == "Floor" || objectName == "Ground")
            return true;
        if (objectName == "ShopBreachZone" || col.GetComponent<ShopBreachZone>() != null)
            return true;
        return false;
    }

    private void EnsurePreview()
    {
        if (preview != null && previewKind == selected) return;
        DestroyPreview();

        bool cylinder = selected == DefenseKind.SpikeTrap || selected == DefenseKind.Mine;
        preview = GameObject.CreatePrimitive(cylinder ? PrimitiveType.Cylinder : PrimitiveType.Cube);
        preview.name = "DefensePreview";
        preview.layer = RunRules.DefensePreviewLayer;
        previewKind = selected;
        preview.transform.localScale = DefenseScale(selected);

        Collider[] colliders = preview.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] == null) continue;
            colliders[i].enabled = false;
            Destroy(colliders[i]);
        }

        previewRenderer = preview.GetComponent<Renderer>();
        if (previewRenderer != null)
        {
            EnsureGhostMaterial();
            previewRenderer.sharedMaterial = ghostMaterial;
            previewRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        previewTintInitialized = false;
    }

    private void ApplyPreviewTint(bool valid)
    {
        if (previewRenderer == null) return;
        if (previewTintInitialized && previewTintValid == valid) return;
        if (previewBlock == null) previewBlock = new MaterialPropertyBlock();
        Color color = valid ? new Color(0.25f, 0.85f, 0.35f, 0.45f) : new Color(0.90f, 0.22f, 0.18f, 0.45f);
        previewBlock.Clear();
        previewBlock.SetColor("_Color", color);
        previewBlock.SetColor("_BaseColor", color);
        previewRenderer.SetPropertyBlock(previewBlock);
        previewTintValid = valid;
        previewTintInitialized = true;
    }

    private void EnsureGhostMaterial()
    {
        if (ghostMaterial != null) return;
        Shader shader = Shader.Find("Standard");
        ghostMaterial = shader != null ? new Material(shader) : new Material(Shader.Find("Sprites/Default"));
        ConfigureTransparent(ghostMaterial);
        ghostMaterial.color = new Color(0.25f, 0.85f, 0.35f, 0.45f);
    }

    private void DestroyPreview()
    {
        if (preview == null) return;
        Destroy(preview);
        preview = null;
        previewRenderer = null;
        previewTintInitialized = false;
    }

    private static Camera GetPlacementCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            ShopSceneBootstrap.EnsurePlayerAndCameraTags();
            cam = Camera.main;
        }
        return cam;
    }

    private static Vector3 DefenseScale(DefenseKind kind)
    {
        if (kind == DefenseKind.Barricade) return new Vector3(2.2f, 1.2f, 0.35f);
        if (kind == DefenseKind.SpikeTrap) return new Vector3(1.4f, 0.12f, 1.4f);
        if (kind == DefenseKind.Mine) return new Vector3(0.45f, 0.08f, 0.45f);
        return new Vector3(0.7f, 1.1f, 0.7f);
    }

    private static Vector3 DefenseHalfExtents(DefenseKind kind)
    {
        Vector3 scale = DefenseScale(kind);
        if (kind == DefenseKind.SpikeTrap || kind == DefenseKind.Mine)
            return new Vector3(scale.x * 0.5f, scale.y, scale.z * 0.5f);
        return scale * 0.5f;
    }

    private static void ConfigureTransparent(Material material)
    {
        if (material == null) return;
        material.SetFloat("_Mode", 3f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = 3000;
    }
}
