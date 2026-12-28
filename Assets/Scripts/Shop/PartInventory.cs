using UnityEngine;

public class PartInventory : MonoBehaviour
{
    public int GetCount(string partId)
    {
        return GunsmithGameManager.Instance != null ? GunsmithGameManager.Instance.GetPartCount(partId) : 0;
    }

    public void Add(string partId, int count = 1)
    {
        if (GunsmithGameManager.Instance != null)
            GunsmithGameManager.Instance.AddPart(partId, count);
    }

    public bool Consume(string partId, int count = 1)
    {
        return GunsmithGameManager.Instance != null && GunsmithGameManager.Instance.ConsumePart(partId, count);
    }
}
