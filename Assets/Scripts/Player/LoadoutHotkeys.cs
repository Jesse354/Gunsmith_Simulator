using UnityEngine;

public class LoadoutHotkeys : MonoBehaviour
{
    public Inventory inventory;
    public EquippedWeapon equippedWeapon;
    public Attack attack;

    void Update()
    {
        for (int i = 0; i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                CraftedWeapon build = inventory.GetBuild(i);
                if (build != null)
                {
                    equippedWeapon.Equip(build);
                    attack.weaponCheck(equippedWeapon);
                }
            }
        }
    }
}