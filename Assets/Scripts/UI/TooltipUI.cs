using UnityEngine;
using UnityEngine.UI;

public class TooltipUI : MonoBehaviour
{
    public Text label;

    public void ShowStone()
    {
        if (label != null)
            label.text = RunRules.StoneTooltip;
    }
}
