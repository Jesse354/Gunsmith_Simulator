using UnityEngine;

[System.Serializable]
public class Recipe
{
    public string caliberId;
    public EnumsAmmoTypeForCost ammoType;
    public int batchSize = RunRules.AmmoPressBatchSize;
    public float batchSeconds = RunRules.AmmoPressBatchSeconds;
}
