using UnityEngine;

public class RecipeCatalog : MonoBehaviour
{
    public Recipe CreateAmmoRecipe(string caliberId, EnumsAmmoTypeForCost ammoType)
    {
        return new Recipe
        {
            caliberId = caliberId,
            ammoType = ammoType,
            batchSize = RunRules.AmmoPressBatchSize,
            batchSeconds = RunRules.AmmoPressBatchSeconds
        };
    }
}
