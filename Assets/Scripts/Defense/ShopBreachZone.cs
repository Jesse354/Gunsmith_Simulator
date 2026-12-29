using UnityEngine;

public class ShopBreachZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || gm.Phase != GamePhase.NightDefense) return;
        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy != null && !enemy.IsDead)
            gm.FailNight("shop breach");
    }
}
