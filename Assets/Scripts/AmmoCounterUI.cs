using UnityEngine;
using TMPro;

public class AmmoCounterUI : MonoBehaviour
{
    public Attack attack;      // assign in Inspector
    public TMP_Text ammoText;  // assign in Inspector

    void Update()
    {
        if (attack == null || ammoText == null) return;

        if (attack.currentWeapon == null)
        {
            ammoText.text = "";
        }
        else if (attack.currentWeapon.currentAmmoInMag < 0)
        {
            ammoText.text = "∞";
        }
        else
        {
            ammoText.text = $"{attack.currentMagLevel}/{attack.currentMagCapacity}";
        }
    }
}