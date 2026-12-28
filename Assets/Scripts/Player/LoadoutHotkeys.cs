using UnityEngine;

public class LoadoutHotkeys : MonoBehaviour
{
    public Inventory inventory;
    public EquippedWeapon equippedWeapon;
    public Attack attack;

    void Update()
    {
        if (inventory == null || equippedWeapon == null) return;

        for (int i = 0; i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                CraftedWeapon build = inventory.EquipSavedBuild(i);
                if (build != null)
                {
                    equippedWeapon.Equip(build);
                    if (attack != null)
                        attack.weaponCheck(equippedWeapon);
                }
            }
        }
    }
}
