using UnityEngine;

public class DefensePlacer : MonoBehaviour
{
    public DefenseKind selected = DefenseKind.Barricade;
    public bool placing;
    public bool SuppressFireUntilMouseUp { get; private set; }

    private void Update()
    {
        if (SuppressFireUntilMouseUp && !Input.GetMouseButton(0))
            SuppressFireUntilMouseUp = false;

        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        if (!RunRules.CanPlaceDefenses(gm.Phase))
        {
            if (placing)
            {
                placing = false;
                if (Input.GetMouseButton(0)) SuppressFireUntilMouseUp = true;
            }
            return;
        }
        if (ShopHud.IsUiOpen) return;

        if (Input.GetKeyDown(KeyCode.Alpha5)) selected = DefenseKind.Barricade;
        if (Input.GetKeyDown(KeyCode.Alpha6)) selected = DefenseKind.SpikeTrap;
        if (Input.GetKeyDown(KeyCode.Alpha7)) selected = DefenseKind.Mine;
        if (Input.GetKeyDown(KeyCode.Alpha8)) selected = DefenseKind.Turret;
        if (Input.GetKeyDown(KeyCode.G))
        {
            placing = !placing;
            if (!placing) SuppressFireUntilMouseUp = true;
        }

        if (!placing) return;
        if (!Input.GetMouseButtonDown(0)) return;

        Camera cam = Camera.main;
        if (cam == null)
        {
            ShopSceneBootstrap.EnsurePlayerAndCameraTags();
            cam = Camera.main;
        }
        if (cam == null) return;
        RaycastHit hit;
        if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, 12f)) return;
        TryPlace(hit.point);
    }

    public void ClearPlacementMode()
    {
        if (placing && Input.GetMouseButton(0))
            SuppressFireUntilMouseUp = true;
        placing = false;
    }

    public bool TryPlace(Vector3 point)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || !gm.ConsumeOwnedDefense(selected))
        {
            ShopHud.ShowToast("No " + selected + " in stock.");
            return false;
        }

        ShopSceneBootstrap.SpawnDefense(selected, point, 0f, null);
        ShopHud.ShowToast("Placed " + selected);
        return true;
    }
}
