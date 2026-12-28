using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-90)]
public class RuntimePartLibrary : MonoBehaviour
{
    public static RuntimePartLibrary Instance { get; private set; }

    public PartCatalog catalog;

    private readonly Dictionary<string, ReceiverData> receivers = new Dictionary<string, ReceiverData>();
    private readonly Dictionary<string, BarrelData> barrels = new Dictionary<string, BarrelData>();
    private readonly Dictionary<string, WeaponPartData> parts = new Dictionary<string, WeaponPartData>();
    private readonly Dictionary<string, CaliberData> calibers = new Dictionary<string, CaliberData>();
    private readonly Dictionary<string, EffectComponentData> ecs = new Dictionary<string, EffectComponentData>();

    private void Awake()
    {
        Instance = this;
        if (catalog == null)
            catalog = Resources.Load<PartCatalog>("Gunsmith/GunsmithPartCatalog");
        IndexCatalog();
    }

    public void IndexCatalog()
    {
        receivers.Clear();
        barrels.Clear();
        parts.Clear();
        calibers.Clear();
        ecs.Clear();
        if (catalog == null) return;

        foreach (var receiver in catalog.receivers)
            if (receiver != null) receivers[IdOf(receiver)] = receiver;
        foreach (var barrel in catalog.barrels)
            if (barrel != null) barrels[IdOf(barrel)] = barrel;
        foreach (var part in catalog.parts)
            if (part != null) parts[IdOf(part)] = part;
        foreach (var ammo in catalog.ammoTypes)
            if (ammo != null) parts[IdOf(ammo)] = ammo;
        foreach (var caliber in catalog.calibers)
            if (caliber != null) calibers[IdOf(caliber)] = caliber;
        foreach (var ec in catalog.effectComponents)
            if (ec != null) ecs[IdOf(ec)] = ec;
    }

    public static string IdOf(Object asset)
    {
        return asset != null ? asset.name : string.Empty;
    }

    public ReceiverData GetReceiver(string id) { ReceiverData v; return receivers.TryGetValue(id ?? "", out v) ? v : null; }
    public BarrelData GetBarrel(string id) { BarrelData v; return barrels.TryGetValue(id ?? "", out v) ? v : null; }
    public WeaponPartData GetPart(string id) { WeaponPartData v; return parts.TryGetValue(id ?? "", out v) ? v : null; }
    public CaliberData GetCaliber(string id) { CaliberData v; return calibers.TryGetValue(id ?? "", out v) ? v : null; }
    public EffectComponentData GetEc(string id) { EffectComponentData v; return ecs.TryGetValue(id ?? "", out v) ? v : null; }

    public IEnumerable<ReceiverData> AllReceivers { get { return receivers.Values; } }
    public IEnumerable<BarrelData> AllBarrels { get { return barrels.Values; } }
    public IEnumerable<WeaponPartData> AllParts { get { return parts.Values; } }
    public IEnumerable<CaliberData> AllCalibers { get { return calibers.Values; } }
    public IEnumerable<EffectComponentData> AllEcs { get { return ecs.Values; } }

    public WeaponPartData AmmoPartFor(Enums.AmmoType ammoType)
    {
        string id;
        switch (ammoType)
        {
            case Enums.AmmoType.HP: id = "Hollow Point"; break;
            case Enums.AmmoType.AP: id = "AP"; break;
            case Enums.AmmoType.Incendiary: id = "Incendiary"; break;
            default: id = "FMJ"; break;
        }
        return GetPart(id);
    }

    public Enums.AmmoType ToAmmoType(EnumsAmmoTypeForCost costType)
    {
        switch (costType)
        {
            case EnumsAmmoTypeForCost.HollowPoint: return Enums.AmmoType.HP;
            case EnumsAmmoTypeForCost.AP: return Enums.AmmoType.AP;
            case EnumsAmmoTypeForCost.Incendiary: return Enums.AmmoType.Incendiary;
            default: return Enums.AmmoType.FMJ;
        }
    }
}
