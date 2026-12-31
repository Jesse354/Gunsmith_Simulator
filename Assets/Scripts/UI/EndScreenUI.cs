using UnityEngine;

public class EndScreenUI : MonoBehaviour
{
    public static string VictoryCopy()
    {
        return "VICTORY\nYou survived all " + RunRules.TotalNights + " nights.\n" +
               RunRules.StudioName + "\nPress Restart or Enter to start a new run.";
    }

    public static string DefeatCopy(int nightReached)
    {
        return "DEFEAT\nThe yard fell on Night " + nightReached + ".\n" +
               RunRules.StudioName + "\nPress Restart or Enter to try again.";
    }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        if ((gm.Phase == GamePhase.Victory || gm.Phase == GamePhase.Defeat) && Input.GetKeyDown(KeyCode.Return))
        {
            if (ShopHud.Instance != null) ShopHud.Instance.HideEndScreen();
            gm.RestartFromEndScreen();
        }
    }
}
