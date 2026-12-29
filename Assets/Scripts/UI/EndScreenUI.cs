using UnityEngine;

public class EndScreenUI : MonoBehaviour
{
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
