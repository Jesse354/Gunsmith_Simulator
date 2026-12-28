using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class CraftedWeapon
{
    public string instanceId = Guid.NewGuid().ToString();
    public string weaponName;
    public int currentAmmoInMag = -1; // -1 means no mag inserted, 0 means empty mag, >0 means rounds in mag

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

    public bool TryEquipGrip(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref grip, part, Enums.PartType.Grip);
    public bool TryEquipStock(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref stock, part, Enums.PartType.Stock);
    public bool TryEquipSight(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref sight, part, Enums.PartType.Sight);
    public bool TryEquipMuzzle(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref muzzle, part, Enums.PartType.Muzzle);
    public bool TryEquipMagazine(CraftedInstance<WeaponPartData> part) => TryEquipSlot(ref magazine, part, Enums.PartType.Magazine);

    private bool TryEquipSlot(ref CraftedInstance<WeaponPartData> slot, CraftedInstance<WeaponPartData> part, Enums.PartType requiredType)
    {
        if (part?.template == null || part.template.partType != requiredType) return false;
        slot = part;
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
            rightAttachment?.currentQuality ?? Enums.QualityTier.None
        };
        return qualities.Max();
    }

    public int MaxECSlots => (int)GetOverallQuality();

    public WeaponData CalculateFinalStats()
    {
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

        bool isLongBarrel = barrel.template.barrelLength == BarrelData.BarrelLength.Long
                        || barrel.template.barrelLength == BarrelData.BarrelLength.Sniper;
        float effectiveHandling = isLongBarrel
            ? Mathf.Lerp(barrelMods.handling, 1f, receiver.template.longBarrelHandlingMitigation)
            : barrelMods.handling;

        var parts = new List<WeaponPartData>();
        if (magazine != null && magazine.template != null) parts.Add(magazine.template);
        if (grip != null && grip.template != null) parts.Add(grip.template);
        if (stock != null && stock.template != null) parts.Add(stock.template);
        if (muzzle != null && muzzle.template != null) parts.Add(muzzle.template);
        if (sight != null && sight.template != null) parts.Add(sight.template);
        if (topAttachment != null && topAttachment.template != null) parts.Add(topAttachment.template);
        if (bottomAttachment != null && bottomAttachment.template != null) parts.Add(bottomAttachment.template);
        if (leftAttachment != null && leftAttachment.template != null) parts.Add(leftAttachment.template);
        if (rightAttachment != null && rightAttachment.template != null) parts.Add(rightAttachment.template);

        float damageMult = 1f, accuracyMult = 1f, handlingMult = 1f;
        float vertRecoilMult = 1f, horizRecoilMult = 1f, reloadSpeedMult = 1f, rofMult = 1f;
        float magCapMult = 1f;

        foreach (var part in parts)
        {
            damageMult *= part.damageModifier;
            accuracyMult *= part.accuracyModifier;
            handlingMult *= part.handlingModifier;
            vertRecoilMult *= part.verticalRecoilModifier;
            horizRecoilMult *= part.horizontalRecoilModifier;
            reloadSpeedMult *= part.reloadSpeedModifier;
            rofMult *= part.rateOfFireModifier;
            magCapMult *= part.magazineCapacityModifier;
        }

        var result = ScriptableObject.CreateInstance<WeaponData>();
        result.weaponName = weaponName;
        result.finalDamage = caliber.baseDamage * barrelMods.damage * damageMult;
        result.finalAccuracy = Mathf.Clamp(caliber.baseAccuracy * barrelMods.accuracy * accuracyMult, 0f, 100f);
        result.finalRange = caliber.range * barrelMods.range;
        result.finalRateOfFire = Mathf.RoundToInt(caliber.maxRateOfFire * rofMult);
        result.finalPenetration = caliber.armorPen;
        result.finalPenValue = caliber.penValue;
        result.finalProjectileCount = caliber.projectiles;
        result.magazineSize = Mathf.FloorToInt(caliber.standardMagCap * magCapMult);

        result.finalHandling = effectiveHandling * handlingMult;
        result.finalVerticalRecoil = caliber.baseVerticalRecoil * barrelMods.verticalRecoil * vertRecoilMult;
        result.finalHorizontalRecoil = caliber.baseHorizontalRecoil * barrelMods.horizontalRecoil * horizRecoilMult;
        result.finalReloadSpeed = (receiver.template.reloadSpeedMultiplier + receiverAdj) * reloadSpeedMult;

        return result;
    }

    public CraftedWeapon Clone()
    {
        return new CraftedWeapon
        {
            instanceId = System.Guid.NewGuid().ToString(),
            weaponName = this.weaponName,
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
            autoSear = this.autoSear, // shared asset reference — fine as-is
            equippedECs = new List<EffectComponentData>(this.equippedECs)
        };
    }
}