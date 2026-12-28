using UnityEngine;

public class MaterialCatalog : MonoBehaviour
{
    public static readonly ReloadingComponent[] Components =
    {
        ReloadingComponent.Brass,
        ReloadingComponent.Powder,
        ReloadingComponent.Primers,
        ReloadingComponent.Bullets
    };

    public static readonly EnumsAmmoTypeForCost[] AmmoTypes =
    {
        EnumsAmmoTypeForCost.FMJ,
        EnumsAmmoTypeForCost.HollowPoint,
        EnumsAmmoTypeForCost.AP,
        EnumsAmmoTypeForCost.Incendiary
    };
}
