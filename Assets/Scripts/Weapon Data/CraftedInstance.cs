using System;
using UnityEngine;

[System.Serializable]
public class CraftedInstance<T> where T : ScriptableObject
{
    public string instanceId = Guid.NewGuid().ToString();
    public T template;
    public Enums.QualityTier currentQuality = Enums.QualityTier.Fair;

    public CraftedInstance<T> Clone()
    {
        return new CraftedInstance<T>
        {
            instanceId = System.Guid.NewGuid().ToString(),
            template = this.template,
            currentQuality = this.currentQuality
        };
    }
}