using UnityEngine;

public class PlayerWallet : MonoBehaviour
{
    public int Cash
    {
        get { return GunsmithGameManager.Instance != null ? GunsmithGameManager.Instance.Cash : 0; }
    }

    public bool TrySpend(int amount)
    {
        return GunsmithGameManager.Instance != null && GunsmithGameManager.Instance.TrySpend(amount);
    }

    public void Add(int amount)
    {
        if (GunsmithGameManager.Instance != null)
            GunsmithGameManager.Instance.AddCash(amount);
    }
}
