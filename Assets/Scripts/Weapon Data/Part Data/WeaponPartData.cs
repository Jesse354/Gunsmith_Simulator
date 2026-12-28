using UnityEngine;

[CreateAssetMenu(fileName = "WeaponPartData", menuName = "Scriptable Objects/WeaponPartData")]
public class WeaponPartData : ScriptableObject
{
    public string partName;
    public string partDescription;

    public Enums.PartType partType;
    public Enums.StatChannel affectedStats;
    public Enums.RailPosition railPosition;
    public Enums.StatusType statusInflicted;

    public float damageModifier = 1f;
    public float attackSpeedModifier = 1f;
    public float handlingModifier = 1f;
    public float accuracyModifier = 1f;
    public float verticalRecoilModifier = 1f;
    public float horizontalRecoilModifier = 1f;
    public float reloadSpeedModifier = 1f;
    public float rateOfFireModifier = 1f;
    public float magazineCapacityModifier = 1f;
    public float armorPenModifier = 1f;
    public float penValueModifier = 1f;
    public float moveSpeedModifier = 1f;
    public int zoom0Modifier;
    public int zoom1Modifier;
    public int zoom2Modifier;
    public int soundModifier;
    public int lightModifier;
    public int irModifier;
    public bool isSpreadAmmo;
    public bool canAimDownSights = true;

    //These variables will only apply if the player is prone
    public float proneVertRecoilMod = 1;
    public float proneHorizRecoilMod = 1;


}
