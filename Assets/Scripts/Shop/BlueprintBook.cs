using UnityEngine;

public class BlueprintBook : MonoBehaviour
{
    public bool IsUnlocked(string partId)
    {
        return GunsmithGameManager.Instance != null && GunsmithGameManager.Instance.IsBlueprintUnlocked(partId);
    }

    public void Unlock(string partId)
    {
        if (GunsmithGameManager.Instance != null)
            GunsmithGameManager.Instance.UnlockBlueprint(partId);
    }
}
