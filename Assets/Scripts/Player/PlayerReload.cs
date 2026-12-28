using UnityEngine;

public class PlayerReload : MonoBehaviour
{
    public EquippedWeapon currentWeapon;
    public int finalMagCap;
    public int currentMagLevel;
    void Update()
    {
        if (currentMagLevel == 0)
        {
            currentMagLevel = finalMagCap;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            currentMagLevel = finalMagCap;
        }
    }
}
