using UnityEngine;

public class EndScreenUI : MonoBehaviour
{
    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        if (gm.Phase == GamePhase.Victory && Input.GetKeyDown(KeyCode.Return))
            gm.StartNewRun();
    }
}
