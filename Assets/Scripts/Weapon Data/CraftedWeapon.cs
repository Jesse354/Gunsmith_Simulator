using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class CraftedWeapon
{
    public string instanceId = Guid.NewGuid().ToString();
    public string weaponName;
    public int currentAmmoInMag = -1; // -1 means infinite / uninitialized, 0 means empty mag, >0 means rounds in mag

    public CraftedInstance<ReceiverData> receiver;
    public CraftedInstance<BarrelData> barrel;

    public CraftedInstance<WeaponPartData> magazine;
    public CraftedInstance<WeaponPartData> grip;
    public CraftedInstance<WeaponPartData> stock;
    public CraftedInstance<WeaponPartData> sight;
    public CraftedInstance<WeaponPartData> muzzle;
    public CraftedInstance<WeaponPartData> topAttachment;
    public CraftedInstance<WeaponPartData> bottomAttachment;
    public CraftedInstance<WeaponPartData> leftAttachment;
    public CraftedInstance<WeaponPartData> rightAttachment;
    public CraftedInstance<WeaponPartData> ammoType;

    public AutoSearData autoSear;
    public bool hasAutoSear => autoSear != null;

    public List<EffectComponentData> equippedECs = new List<EffectComponentData>();

    [NonSerialized] private WeaponStats cachedStats;
    [NonSerialized] private bool statsDirty = true;

    public bool TryEquipGrip(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref grip, part, Enums.PartType.Grip);
    public bool TryEquipStock(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref stock, part, Enums.PartType.Stock);
    public bool TryEquipSight(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref sight, part, Enums.PartType.Sight);
    public bool TryEquipMuzzle(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref muzzle, part, Enums.PartType.Muzzle);
    public bool TryEquipMagazine(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref magazine, part, Enums.PartType.Magazine);
    public bool TryEquipAmmoType(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref ammoType, part, Enums.PartType.AmmoType);

    public void InvalidateStats()
    {
        statsDirty = true;
        cachedStats = null;
    }

    private bool TryEquipSlot(ref CraftedInstance<WeaponPartData> slot, CraftedInstance<WeaponPartData> part, Enums.PartType requiredType)
    {
        if (part?.template == null || part.template.partType != requiredType) return false;
        slot = part;
        InvalidateStats();
        return true;
    }

    public bool TryAttachToRail(CraftedInstance<WeaponPartData> attachment, Enums.RailPosition rail)
    {
        if (attachment?.template == null) return false;
        if (attachment.template.partType != Enums.PartType.BarrelAttachment) return false;
        if (attachment.template.railPosition != rail) return false;

        switch (rail)
        {
            case Enums.RailPosition.Top: topAttachment = attachment; break;
            case Enums.RailPosition.Bottom: bottomAttachment = attachment; break;
            case Enums.RailPosition.Left: leftAttachment = attachment; break;
            case Enums.RailPosition.Right: rightAttachment = attachment; break;
        }
        InvalidateStats();
        return true;
    }

    public Enums.QualityTier GetOverallQuality()
    {
        var qualities = new List<Enums.QualityTier>
        {
            receiver?.currentQuality ?? Enums.QualityTier.None,
            barrel?.currentQuality ?? Enums.QualityTier.None,
            magazine?.currentQuality ?? Enums.QualityTier.None,
            grip?.currentQuality ?? Enums.QualityTier.None,
            stock?.currentQuality ?? Enums.QualityTier.None,
            sight?.currentQuality ?? Enums.QualityTier.None,
            muzzle?.currentQuality ?? Enums.QualityTier.None,
            topAttachment?.currentQuality ?? Enums.QualityTier.None,
            bottomAttachment?.currentQuality ?? Enums.QualityTier.None,
            leftAttachment?.currentQuality ?? Enums.QualityTier.None,
            rightAttachment?.currentQuality ?? Enums.QualityTier.None,
            ammoType?.currentQuality ?? Enums.QualityTier.None
        };
        return qualities.Max();
    }

    public int MaxECSlots => (int)GetOverallQuality();

    public CaliberData GetCaliber()
    {
        return receiver?.template != null ? receiver.template.chamberedFor : null;
    }

    public Enums.AmmoType GetReserveAmmoType()
    {
        WeaponPartData ammo = ammoType?.template;
        if (ammo == null) return Enums.AmmoType.FMJ;

        string label = ((ammo.partName ?? string.Empty) + " " + ammo.name).ToLowerInvariant();
        if (label.Contains("hollow") || label.Contains(" hp")) return Enums.AmmoType.HP;
        if (label.Contains("armor") || label.Contains(" ap") || label.StartsWith("ap") || label.Contains("penetrat"))
            return Enums.AmmoType.AP;
        if (label.Contains("incendiary")) return Enums.AmmoType.Incendiary;
        return Enums.AmmoType.FMJ;
    }

    public WeaponStats CalculateFinalStats()
    {
        if (!statsDirty && cachedStats != null)
            return cachedStats;

        cachedStats = ComputeFinalStats();
        statsDirty = false;
        return cachedStats;
    }

    private WeaponStats ComputeFinalStats()
    {
        if (receiver?.template == null || barrel?.template == null || receiver.template.chamberedFor == null)
            return WeaponStats.Incomplete(weaponName);

        float receiverAdj = QualityBalance.GetAdjustment(receiver.currentQuality);
        float barrelAdj = QualityBalance.GetAdjustment(barrel.currentQuality);

        var caliber = receiver.template.chamberedFor;
        var barrelMods = barrel.template.GetMultipliers(caliber);

        barrelMods.damage += barrelAdj;
        barrelMods.accuracy += barrelAdj;
        barrelMods.range += barrelAdj;
        barrelMods.verticalRecoil += barrelAdj;
        barrelMods.horizontalRecoil += barrelAdj;
        barrelMods.handling += barrelAdj;
        barrelMods.penValue += barrelAdj;
        barrelMods.penetration += barrelAdj;

        bool isLongBarrel = barrel.template.barrelLength == BarrelData.BarrelLength.Long
                        || barrel.template.barrelLength == BarrelData.BarrelLength.Sniper;
        float effectiveHandling = isLongBarrel
            ? Mathf.Lerp(barrelMods.handling, 1f, receiver.template.longBarrelHandlingMitigation)
            : barrelMods.handling;

        float damageMult = 1f, accuracyMult = 1f, handlingMult = 1f;
        float vertRecoilMult = 1f, horizRecoilMult = 1f, reloadSpeedMult = 1f, rofMult = 1f;
        float magCapMult = 1f, armorPenMult = 1f, penValueMult = 1f;
        Enums.StatusType status = Enums.StatusType.None;

        AccumulatePart(magazine, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);
        AccumulatePart(grip, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);
        AccumulatePart(stock, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);
        AccumulatePart(muzzle, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);
        AccumulatePart(sight, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);
        AccumulatePart(topAttachment, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);
        AccumulatePart(bottomAttachment, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);
        AccumulatePart(leftAttachment, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);
        AccumulatePart(rightAttachment, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);
        AccumulatePart(ammoType, ref damageMult, ref accuracyMult, ref handlingMult, ref vertRecoilMult, ref horizRecoilMult, ref reloadSpeedMult, ref rofMult, ref magCapMult, ref armorPenMult, ref penValueMult, ref status);

        int magazineBonus = 0;
        if (equippedECs != null)
        {
            foreach (var ec in equippedECs)
            {
                if (ec == null) continue;
                damageMult *= IdentityIfZero(ec.damageModifier);
                accuracyMult *= IdentityIfZero(ec.accuracyModifier);
                handlingMult *= IdentityIfZero(ec.handlingModifier);
                float recoil = IdentityIfZero(ec.recoilModifier);
                vertRecoilMult *= recoil;
                horizRecoilMult *= recoil;
                reloadSpeedMult *= IdentityIfZero(ec.reloadSpeedModifier);
                rofMult *= IdentityIfZero(ec.rateOfFireModifier);
                magazineBonus += ec.magazineCapacityBonus;
            }
        }

        int magazineSize;
        if (caliber.standardMagCap < 0)
        {
            magazineSize = -1;
        }
        else
        {
            magazineSize = Mathf.Max(0, Mathf.FloorToInt(caliber.standardMagCap * magCapMult) + magazineBonus);
        }

        var result = new WeaponStats();
        result.weaponName = weaponName;
        result.finalDamage = RunRules.ApplyDemoPlayerWeaponDamage(caliber.baseDamage * barrelMods.damage * damageMult);
        result.finalAccuracy = Mathf.Clamp(caliber.baseAccuracy * barrelMods.accuracy * accuracyMult, 0f, 100f);
        result.finalRange = caliber.range * barrelMods.range;
        result.finalRateOfFire = Mathf.Max(0, Mathf.RoundToInt(caliber.maxRateOfFire * rofMult));
        result.finalPenetration = caliber.armorPen * barrelMods.penetration * armorPenMult;
        result.finalPenValue = caliber.penValue * barrelMods.penValue * penValueMult;
        result.finalProjectileCount = Mathf.Max(1, caliber.projectiles);
        result.magazineSize = magazineSize;
        result.finalHandling = effectiveHandling * handlingMult;
        result.finalVerticalRecoil = caliber.baseVerticalRecoil * barrelMods.verticalRecoil * vertRecoilMult;
        result.finalHorizontalRecoil = caliber.baseHorizontalRecoil * barrelMods.horizontalRecoil * horizRecoilMult;
        result.finalReloadSpeed = Mathf.Max(0.01f, (receiver.template.reloadSpeedMultiplier + receiverAdj) * reloadSpeedMult);
        result.isMelee = false;
        result.isComplete = true;
        result.statusInflicted = status;
        return result;
    }

    private static void AccumulatePart(
        CraftedInstance<WeaponPartData> slot,
        ref float damageMult, ref float accuracyMult, ref float handlingMult,
        ref float vertRecoilMult, ref float horizRecoilMult, ref float reloadSpeedMult,
        ref float rofMult, ref float magCapMult, ref float armorPenMult, ref float penValueMult,
        ref Enums.StatusType status)
    {
        if (slot?.template == null) return;

        WeaponPartData part = slot.template;
        float adj = QualityBalance.GetAdjustment(slot.currentQuality);

        damageMult *= ApplyBeneficialQuality(part.damageModifier, adj);
        accuracyMult *= ApplyBeneficialQuality(part.accuracyModifier, adj);
        handlingMult *= ApplyBeneficialQuality(part.handlingModifier, adj);
        vertRecoilMult *= ApplyRecoilQuality(part.verticalRecoilModifier, adj);
        horizRecoilMult *= ApplyRecoilQuality(part.horizontalRecoilModifier, adj);
        reloadSpeedMult *= ApplyBeneficialQuality(part.reloadSpeedModifier, adj);
        rofMult *= ApplyBeneficialQuality(part.rateOfFireModifier, adj);
        magCapMult *= ApplyBeneficialQuality(part.magazineCapacityModifier, adj);
        armorPenMult *= ApplyBeneficialQuality(part.armorPenModifier, adj);
        penValueMult *= ApplyBeneficialQuality(part.penValueModifier, adj);

        if (part.statusInflicted != Enums.StatusType.None)
            status = part.statusInflicted;
    }

    private static float ApplyBeneficialQuality(float modifier, float adj)
    {
        return Mathf.Max(0.01f, modifier + adj);
    }

    private static float ApplyRecoilQuality(float modifier, float adj)
    {
        return Mathf.Max(0.01f, modifier - adj);
    }

    private static float IdentityIfZero(float value)
    {
        return Mathf.Approximately(value, 0f) ? 1f : value;
    }

    public CraftedWeapon Clone()
    {
        return new CraftedWeapon
        {
            instanceId = System.Guid.NewGuid().ToString(),
            weaponName = this.weaponName,
            currentAmmoInMag = this.currentAmmoInMag,
            receiver = this.receiver?.Clone(),
            barrel = this.barrel?.Clone(),
            magazine = this.magazine?.Clone(),
            grip = this.grip?.Clone(),
            stock = this.stock?.Clone(),
            sight = this.sight?.Clone(),
            muzzle = this.muzzle?.Clone(),
            topAttachment = this.topAttachment?.Clone(),
            bottomAttachment = this.bottomAttachment?.Clone(),
            leftAttachment = this.leftAttachment?.Clone(),
            rightAttachment = this.rightAttachment?.Clone(),
            ammoType = this.ammoType?.Clone(),
            autoSear = this.autoSear, // shared asset reference — fine as-is
            equippedECs = this.equippedECs != null
                ? new List<EffectComponentData>(this.equippedECs)
                : new List<EffectComponentData>()
        };
    }
}
