using UnityEngine;
using UnityEngine.UI;

public class GunRackUI : MonoBehaviour
{
    private GameObject panel;
    private Text body;

    private void Awake()
    {
        Build();
        Close();
    }

    public void Open()
    {
        panel.SetActive(true);
        ShopHud.SetUiOpen(true);
        Refresh();
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        ShopHud.SetUiOpen(false);
    }

    private void Refresh()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || body == null) return;
        string text = gm.RackLocked ? "Rack locked.\n" : "Assign up to 3 personal guns.\n";
        for (int i = 0; i < gm.GunRack.Length; i++)
            text += "Slot " + (i + 1) + ": " + (gm.GunRack[i] != null ? gm.GunRack[i].weaponName : "(empty)") + "\n";
        text += "\nPersonal firearms:\n";
        foreach (var weapon in gm.PersonalFirearms)
            text += "- " + weapon.weaponName + "\n";
        body.text = text;
    }

    private void Build()
    {
        Canvas canvas = UiFactory.CreateCanvas("GunRackCanvas");
        canvas.transform.SetParent(transform, false);
        panel = UiFactory.CreatePanel(canvas.transform, "RackPanel", new Vector2(640f, 480f));
        body = UiFactory.CreateText(panel.transform, "Body", "", 20, TextAnchor.UpperLeft);
        RectTransform brt = body.rectTransform;
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -16f);
        brt.sizeDelta = new Vector2(-32f, 260f);

        for (int i = 0; i < 3; i++)
        {
            int slot = i;
            Button b = UiFactory.CreateButton(panel.transform, "Put first gun in slot " + (i + 1), new Vector2(280f, 36f));
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(20f, 20f + i * 42f);
            b.onClick.AddListener(() => Assign(slot));
        }

        Button close = UiFactory.CreateButton(panel.transform, "Close", new Vector2(140f, 40f));
        RectTransform crt = close.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(1f, 0f);
        crt.anchoredPosition = new Vector2(-16f, 16f);
        close.onClick.AddListener(Close);
    }

    private void Assign(int slot)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || gm.PersonalFirearms.Count == 0) return;
        gm.AssignRackSlot(slot, gm.PersonalFirearms[Mathf.Min(slot, gm.PersonalFirearms.Count - 1)]);
        Refresh();
    }
}
