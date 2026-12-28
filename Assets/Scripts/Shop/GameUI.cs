using UnityEngine;

public class GameUI : MonoBehaviour
{
    private void Start()
    {
        if (FindFirstObjectByType<ShopHud>() == null)
            gameObject.AddComponent<ShopHud>();
    }
}
