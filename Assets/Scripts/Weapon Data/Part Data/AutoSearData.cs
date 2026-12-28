using UnityEngine;

[CreateAssetMenu(fileName = "NewAutoSear", menuName = "Hell Razer/Weapons/Auto Sear Data")]
public class AutoSearData : ScriptableObject
{
    public string partName = "Auto Sear";
    [TextArea] public string description;
}