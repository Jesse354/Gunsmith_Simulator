using UnityEngine;

public class MaterialInventory : MonoBehaviour
{
    public ReloadingRecord Get(string caliberId)
    {
        return GunsmithGameManager.Instance != null ? GunsmithGameManager.Instance.GetReloading(caliberId) : new ReloadingRecord { caliberId = caliberId };
    }

    public void Add(string caliberId, ReloadingComponent component, int amount)
    {
        if (GunsmithGameManager.Instance != null)
            GunsmithGameManager.Instance.AddReloading(caliberId, component, amount);
    }
}
