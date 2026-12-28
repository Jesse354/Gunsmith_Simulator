using UnityEngine;

[CreateAssetMenu(fileName = "NewReceiver", menuName = "Hell Razer/Weapons/Receiver Data")]
public class ReceiverData : ScriptableObject
{
    public string receiverName;
    public CaliberData chamberedFor;

    public Enums.ReceiverLayout layout;
    public float longBarrelHandlingMitigation = 0f; // for the bullpup mechanic
    public float reloadSpeedMultiplier = 1.0f;
}