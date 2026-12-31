using UnityEngine;

public class StartNightBell : MonoBehaviour, IInteractable
{
    public string GetPrompt()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return "Start Night Bell";
        if (gm.Phase == GamePhase.NightDefense)
            return "Night defense underway";
        if (!RunRules.RackLocksOnStartNight(gm.Phase))
            return "Head out the Back Door to start Yard Prep.";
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

        gm.EnsurePlayerInYardForNight();
        DefensePlacer placer = FindFirstObjectByType<DefensePlacer>();
        if (placer != null) placer.ClearPlacementMode();

        NightWaveSpawner spawner = FindFirstObjectByType<NightWaveSpawner>();
        if (spawner != null)
            spawner.BeginNight(gm.Day);

        PlaceholderAudio.PlayNightHorn();
        ShopHud.ShowToast("Night " + gm.Day + " — hold the yard.");
    }
}
