using UnityEngine;

[CreateAssetMenu(fileName = "NewEffectComponent", menuName = "Hell Razer/Effect Components/Basic EC")]
public class EffectComponentData : ScriptableObject
{
    [Header("Identity")]
    public string ecName;
    [TextArea] public string description;
    public Enums.QualityTier quality;

    [Header("Simple Stat Modifiers")]
    public float damageModifier;
    public float recoilModifier;
    public float rateOfFireModifier;
    public float accuracyModifier;
    public float handlingModifier;
    public float reloadSpeedModifier;
    public int magazineCapacityBonus;
    public string familyId; // e.g. "stability"
    public virtual void OnWeaponFired(WeaponFireContext context) { }
}