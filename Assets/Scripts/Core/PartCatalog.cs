using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GunsmithPartCatalog", menuName = "Gunsmith/Part Catalog")]
public class PartCatalog : ScriptableObject
{
    public List<ReceiverData> receivers = new List<ReceiverData>();
    public List<BarrelData> barrels = new List<BarrelData>();
    public List<WeaponPartData> parts = new List<WeaponPartData>();
    public List<CaliberData> calibers = new List<CaliberData>();
    public List<WeaponPartData> ammoTypes = new List<WeaponPartData>();
    public AutoSearData autoSear;
    public List<EffectComponentData> effectComponents = new List<EffectComponentData>();
    public GameObject zombiePrefab;
    public GameObject tankZombiePrefab;
}
