using UnityEngine;

public class ComputerTerminal : MonoBehaviour, IInteractable
{
    public string GetPrompt()
    {
        return "Office PC [E]";
    }

    public void Interact()
    {
        ComputerTerminalUI ui = FindFirstObjectByType<ComputerTerminalUI>();
        if (ui != null) ui.Open();
    }

    public bool BuyPart(string partId)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return false;
        int price = CampaignBalance.PartBuyPrice(partId);
        if (!gm.TrySpend(price))
        {
            ShopHud.ShowToast("Need $" + price + " for " + partId + ".");
            return false;
        }
        gm.AddPart(partId, 1);
        ShopHud.ShowToast("Bought " + partId + " for $" + price + ".");
        return true;
    }

    public bool BuyBlueprint(string partId)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || gm.IsBlueprintUnlocked(partId)) return false;
        int price = CampaignBalance.BlueprintPrice(partId);
        if (!gm.TrySpend(price))
        {
            ShopHud.ShowToast("Need $" + price + " for the " + partId + " blueprint.");
            return false;
        }
        gm.UnlockBlueprint(partId);
        ShopHud.ShowToast("Unlocked " + partId + " for $" + price + ".");
        return true;
    }

    public bool BuyReloading(string caliberId, ReloadingComponent component)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return false;
        int price = CampaignBalance.ReloadingPackPrice(component);
        if (!gm.TrySpend(price))
        {
            ShopHud.ShowToast("Need $" + price + " for " + component + ".");
            return false;
        }
        gm.AddReloading(caliberId, component, CampaignBalance.ReloadingPackSize);
        ShopHud.ShowToast("Bought " + CampaignBalance.ReloadingPackSize + " " + component + " for $" + price + ".");
        return true;
    }

    public bool BuyPress()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return false;
        int price = CampaignBalance.PressPrice(gm.OwnedAmmoPresses);
        if (!gm.TrySpend(price)) return false;
        gm.BuyPress();
        ShopSceneBootstrap.EnsurePressCount(gm.OwnedAmmoPresses);
        return true;
    }

    public bool HireEmployee()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return false;
        return gm.TryHireEmployee();
    }

    public bool BuyDefense(DefenseKind kind)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return false;
        int price = CampaignBalance.DefensePrice(kind);
        if (!gm.TrySpend(price))
        {
            ShopHud.ShowToast("Need $" + price + " for a " + kind + ".");
            return false;
        }
        gm.AddOwnedDefense(kind, 1);
        ShopHud.ShowToast("Bought " + kind + " for $" + price + ".");
        return true;
    }
}
