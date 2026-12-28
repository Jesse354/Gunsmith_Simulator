using UnityEngine;

public class Crafting : MonoBehaviour
{
    public bool TryCraftPart(string partId)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || !gm.IsBlueprintUnlocked(partId)) return false;
        int price = CampaignBalance.PartBuyPrice(partId);
        if (!gm.TrySpend(price)) return false;
        gm.AddPart(partId, 1);
        return true;
    }
}
