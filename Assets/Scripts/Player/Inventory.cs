using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public List<AmmoStack> ammoStacks = new List<AmmoStack>();
    public List<ECStack> ecStacks = new List<ECStack>();
    public List<CraftedWeapon> savedWeaponBuilds = new List<CraftedWeapon>();

    // --- Ammo ---
    public void AddAmmo(CaliberData caliber, Enums.AmmoType ammoType, int amount)
    {
        AmmoStack existing = ammoStacks.Find(s => s.caliber == caliber && s.ammoType == ammoType);
        if (existing != null) existing.quantity += amount;
        else ammoStacks.Add(new AmmoStack { caliber = caliber, ammoType = ammoType, quantity = amount });
    }

    // --- ECs ---
    public void AddEC(EffectComponentData ec, int amount = 1)
    {
        ECStack existing = ecStacks.Find(s => s.data == ec);
        if (existing != null) existing.count += amount;
        else ecStacks.Add(new ECStack { data = ec, count = amount });
    }

    public bool AttachEC(CraftedWeapon weapon, EffectComponentData ec)
    {
        if (weapon == null || ec == null) return false;

        ECStack stack = ecStacks.Find(s => s.data == ec);
        if (stack == null || stack.count <= 0) return false; // don't actually own a free one

        if (weapon.equippedECs.Count >= weapon.MaxECSlots) return false; // no room

        if (ec.quality == Enums.QualityTier.Mythic &&
            weapon.equippedECs.Any(e => e.quality == Enums.QualityTier.Mythic))
            return false;

        stack.count--;
        weapon.equippedECs.Add(ec);
        return true;
    }

    public bool DetachEC(CraftedWeapon weapon, EffectComponentData ec)
    {
        if (weapon == null || ec == null) return false;
        if (!weapon.equippedECs.Remove(ec)) return false;

        AddEC(ec, 1);
        return true;
    }

    // --- Weapon builds ---
    public void AddBuild(CraftedWeapon weapon)
    {
        savedWeaponBuilds.Add(weapon);
    }

    public CraftedWeapon GetBuild(int index)
    {
        if (index < 0 || index >= savedWeaponBuilds.Count) return null;
        return savedWeaponBuilds[index];
    }
    
    public void SaveWeaponBuild(CraftedWeapon weapon)
    {
        savedWeaponBuilds.Add(weapon.Clone());
    }

    public void RenameBuild(int index, string newName)
    {
        if (index < 0 || index >= savedWeaponBuilds.Count) return;
        savedWeaponBuilds[index].weaponName = newName;
    }

    public CraftedWeapon EquipSavedBuild(int index)
    {
        if (index < 0 || index >= savedWeaponBuilds.Count) return null;

        CraftedWeapon copy = savedWeaponBuilds[index].Clone();
        List<EffectComponentData> intendedECs = new List<EffectComponentData>(copy.equippedECs);
        copy.equippedECs.Clear();

        foreach (EffectComponentData ec in intendedECs)
        {
            AttachEC(copy, ec);
        }

        return copy;
    }

    public CraftedWeapon DuplicateBuild(int index, string newName)
    {
        if (index < 0 || index >= savedWeaponBuilds.Count) return null;

        CraftedWeapon copy = savedWeaponBuilds[index].Clone();
        copy.weaponName = newName;
        copy.equippedECs.Clear();

        savedWeaponBuilds.Add(copy);
        return copy;
    }

    public void DeleteBuild(int index)
    {
        if (index < 0 || index >= savedWeaponBuilds.Count) return;

        CraftedWeapon build = savedWeaponBuilds[index];
        var toReturn = new List<EffectComponentData>(build.equippedECs);
        foreach (var ec in toReturn)
            DetachEC(build, ec);

        savedWeaponBuilds.RemoveAt(index);
    }
}
