using UnityEngine;

public class ResearchStation : MonoBehaviour, IInteractable
{
    public string GetPrompt()
    {
        return "Research / Reverse-Engineering [E]";
    }

    public void Interact()
    {
        ResearchStationUI ui = FindFirstObjectByType<ResearchStationUI>();
        if (ui != null) ui.Open();
    }

    public bool ReverseEngineer(string partId)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || string.IsNullOrEmpty(partId)) return false;
        int leftover;
        if (!gm.LeftoverCustomerParts.TryGetValue(partId, out leftover) || leftover <= 0)
            return false;
        gm.LeftoverCustomerParts[partId] = leftover - 1;
        gm.UnlockBlueprint(partId);
        ShopHud.ShowToast("Unlocked blueprint: " + partId);
        return true;
    }
}
