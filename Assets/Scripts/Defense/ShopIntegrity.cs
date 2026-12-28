using UnityEngine;

public class ShopIntegrity : MonoBehaviour
{
    public ShopBreachZone breachZone;

    private void Start()
    {
        if (breachZone == null)
            breachZone = FindFirstObjectByType<ShopBreachZone>();
    }
}
