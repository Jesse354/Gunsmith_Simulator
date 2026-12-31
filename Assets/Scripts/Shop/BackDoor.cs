using UnityEngine;

public class BackDoor : MonoBehaviour, IInteractable
{
    public Transform insideSpawnPoint;
    public Transform yardSpawnPoint;

    public string GetPrompt()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return "Back Door";
        if (gm.Phase == GamePhase.NightDefense)
            return "Night defense underway";
        if (!RunRules.CanTravelThroughBackDoor(gm.Phase))
            return "Back Door locked until after-hours";
        if (IsPlayerInYard(gm))
            return "Return to the shop [E]";
        return "Enter the yard for prep [E]";
    }

    public void Interact()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        if (!RunRules.CanTravelThroughBackDoor(gm.Phase))
        {
            ShopHud.ShowToast(GetPrompt());
            return;
        }

        bool goingToYard = !IsPlayerInYard(gm);
        Transform destination = goingToYard
            ? (yardSpawnPoint != null ? yardSpawnPoint : FindSpawn("YardSpawn"))
            : (insideSpawnPoint != null ? insideSpawnPoint : FindSpawn("InsideSpawn"));

        if (gm.PlayerTransform != null && destination != null)
        {
            gm.PlayerTransform.position = destination.position + Vector3.up;
            Rigidbody rb = gm.PlayerTransform.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;
        }

        gm.TryEnterYardPrep();
        ShopHud.ShowToast(goingToYard
            ? "Yard Prep: place defenses, load turrets, then ring the Start Night Bell."
            : "Back inside the shop. The yard stays open until you start the night.");
    }

    private bool IsPlayerInYard(GunsmithGameManager gm)
    {
        if (gm == null || gm.PlayerTransform == null) return false;
        Transform yard = yardSpawnPoint != null ? yardSpawnPoint : FindSpawn("YardSpawn");
        Transform inside = insideSpawnPoint != null ? insideSpawnPoint : FindSpawn("InsideSpawn");
        if (yard == null) return gm.Phase == GamePhase.YardPrep;
        if (inside == null) return Vector3.Distance(gm.PlayerTransform.position, yard.position) < 8f;
        float toYard = Vector3.Distance(gm.PlayerTransform.position, yard.position);
        float toInside = Vector3.Distance(gm.PlayerTransform.position, inside.position);
        return toYard <= toInside;
    }

    private static Transform FindSpawn(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.transform : null;
    }
}
