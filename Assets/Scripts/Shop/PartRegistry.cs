using System.Collections.Generic;
using UnityEngine;

public class PartRegistry : MonoBehaviour
{
    public List<string> ListUnlockedParts()
    {
        var list = new List<string>();
        if (GunsmithGameManager.Instance == null) return list;
        foreach (var id in GunsmithGameManager.Instance.UnlockedBlueprints)
            list.Add(id);
        return list;
    }
}
