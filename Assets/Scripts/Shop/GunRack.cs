using UnityEngine;

public class GunRack : MonoBehaviour, IInteractable
{
    public string GetPrompt()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null && gm.RackLocked) return "Gun rack locked for the night";
        return "3-Slot Gun Rack [E]";
    }

    public void Interact()
    {
        GunRackUI ui = FindFirstObjectByType<GunRackUI>();
        if (ui != null) ui.Open();
    }
}
