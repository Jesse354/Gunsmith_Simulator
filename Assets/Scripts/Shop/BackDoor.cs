using UnityEngine;

public class BackDoor : MonoBehaviour, IInteractable
{
    public Transform insideSpawnPoint;
    public Transform yardSpawnPoint;
    public float confirmWindow = 5f;
    public float messageDuration = 2.5f;

    public string GetPrompt()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return "Back Door";
        if (gm.Phase == GamePhase.NightDefense)
            return "Night defense underway";
        if (gm.Phase != GamePhase.AfterHours)
            return "Back Door locked until after-hours";
        if (gm.CountRackGuns() <= 0)
            return "Place at least one gun on the 3-slot rack";
        return "Lock 3-gun loadout and start night [E]";
    }

    public void Interact()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        if (!gm.TryBeginNight())
        {
            ShopHud.ShowToast(GetPrompt());
            return;
        }

        Transform yard = yardSpawnPoint != null ? yardSpawnPoint : FindSpawn("YardSpawn");
        if (gm.PlayerTransform != null && yard != null)
        {
            gm.PlayerTransform.position = yard.position + Vector3.up;
            Rigidbody rb = gm.PlayerTransform.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;
        }

        NightWaveSpawner spawner = FindFirstObjectByType<NightWaveSpawner>();
        if (spawner != null)
            spawner.BeginNight(gm.Day);

        ShopHud.ShowToast("Night " + gm.Day + " — hold the yard.");
    }

    private static Transform FindSpawn(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.transform : null;
    }
}
