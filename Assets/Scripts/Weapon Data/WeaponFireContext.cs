using UnityEngine;

[System.Serializable]
public class WeaponFireContext
{
    public CraftedWeapon weapon;

    // TODO: expand this once projectiles/hit-detection exist —
    // things like hit position, hit target, direction, etc.
    // For now this only exists so OnWeaponFired(...) has a valid
    // parameter type and the project compiles.
}