using UnityEngine;

public class LoadoutHotkeys : MonoBehaviour
{
    public Inventory inventory;
    public EquippedWeapon equippedWeapon;
    public Attack attack;

    void Update()
    {
        if (inventory == null || equippedWeapon == null) return;
        if (ShopHud.IsUiOpen) return;

        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null && gm.Phase == GamePhase.NightDefense)
        {
            for (int i = 0; i < RunRules.GunRackSlots; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                    gm.EquipRackSlot(i);
            }
            return;
        }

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
