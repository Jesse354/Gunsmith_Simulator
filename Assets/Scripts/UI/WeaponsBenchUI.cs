using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WeaponsBenchUI : MonoBehaviour
{
    private GameObject panel;
    private Text statsText;
    private Text slotText;
    private WeaponsBench bench;
    private BenchSlot selected = BenchSlot.Receiver;
    private Transform listRoot;

    private void Awake()
    {
        Build();
        Close();
    }

    public void Open(WeaponsBench target)
    {
        bench = target;
        if (bench != null && GunsmithGameManager.Instance != null && GunsmithGameManager.Instance.PersonalFirearms.Count > 0 &&
            (bench.WorkingWeapon == null || bench.WorkingWeapon.receiver == null))
            bench.LoadWeapon(GunsmithGameManager.Instance.PersonalFirearms[0]);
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
        if (bench == null) return;
        WeaponStats stats = bench.LiveStats();
        statsText.text = FormatStats(stats);
        slotText.text = "Slot: " + WeaponSlots.Label(selected);
        RebuildPartList();
        bench.RefreshPreview();
    }

    private void RebuildPartList()
    {
        for (int i = listRoot.childCount - 1; i >= 0; i--)
            Destroy(listRoot.GetChild(i).gameObject);

        RuntimePartLibrary lib = RuntimePartLibrary.Instance;
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (lib == null || gm == null) return;

        if (selected == BenchSlot.Receiver)
        {
            foreach (var receiver in lib.AllReceivers)
                AddChoice(receiver.name, gm.IsBlueprintUnlocked(receiver.name), () => { bench.TryInstallReceiver(receiver); Refresh(); });
        }
        else if (selected == BenchSlot.Barrel)
        {
            foreach (var barrel in lib.AllBarrels)
                AddChoice(barrel.name, gm.IsBlueprintUnlocked(barrel.name), () => { bench.TryInstallBarrel(barrel); Refresh(); });
        }
        else if (selected == BenchSlot.AutoSear)
        {
            AddChoice("AutoSear", gm.IsBlueprintUnlocked("AutoSear"), () => { bench.TryInstallAutoSear(); Refresh(); });
        }
        else if (selected == BenchSlot.EffectComponent)
        {
            foreach (var ec in lib.AllEcs)
                AddChoice(ec.name, true, () => { bench.TryInstallEc(ec); Refresh(); });
        }
        else
        {
            foreach (var part in lib.AllParts)
            {
                if (!PartMatchesSlot(part, selected)) continue;
                WeaponPartData captured = part;
                AddChoice(part.name, gm.IsBlueprintUnlocked(part.name), () => { bench.TryInstallPart(captured); Refresh(); });
            }
        }
    }

    private void AddChoice(string label, bool unlocked, UnityEngine.Events.UnityAction action)
    {
        Button button = UiFactory.CreateButton(listRoot, (unlocked ? "" : "[LOCKED] ") + label, new Vector2(360f, 32f));
        button.interactable = unlocked;
        button.onClick.AddListener(action);
        RectTransform rt = button.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        int index = listRoot.childCount - 1;
        rt.anchoredPosition = new Vector2(8f, -8f - index * 36f);
    }

    private static bool PartMatchesSlot(WeaponPartData part, BenchSlot slot)
    {
        if (part == null) return false;
        switch (slot)
        {
            case BenchSlot.Magazine: return part.partType == Enums.PartType.Magazine;
            case BenchSlot.Grip: return part.partType == Enums.PartType.Grip;
            case BenchSlot.Stock: return part.partType == Enums.PartType.Stock;
            case BenchSlot.Sight: return part.partType == Enums.PartType.Sight;
            case BenchSlot.Muzzle: return part.partType == Enums.PartType.Muzzle;
            case BenchSlot.AmmoType: return part.partType == Enums.PartType.AmmoType;
            case BenchSlot.RailTop: return part.partType == Enums.PartType.BarrelAttachment && part.railPosition == Enums.RailPosition.Top;
            case BenchSlot.RailBottom: return part.partType == Enums.PartType.BarrelAttachment && part.railPosition == Enums.RailPosition.Bottom;
            case BenchSlot.RailLeft: return part.partType == Enums.PartType.BarrelAttachment && part.railPosition == Enums.RailPosition.Left;
            case BenchSlot.RailRight: return part.partType == Enums.PartType.BarrelAttachment && part.railPosition == Enums.RailPosition.Right;
            default: return false;
        }
    }

    public static string FormatStats(WeaponStats stats)
    {
        if (stats == null || !stats.isComplete) return "Incomplete build — install receiver and barrel.";
        return "DMG " + stats.finalDamage.ToString("0.0") +
               "  ACC " + stats.finalAccuracy.ToString("0.0") +
               "  RNG " + stats.finalRange.ToString("0.0") +
               "\nROF " + stats.finalRateOfFire +
               "  MAG " + stats.magazineSize +
               "  RLD " + stats.finalReloadSpeed.ToString("0.00") +
               "\nVREC " + stats.finalVerticalRecoil.ToString("0.00") +
               "  HREC " + stats.finalHorizontalRecoil.ToString("0.00") +
               "  PEN " + stats.finalPenValue.ToString("0.0") +
               "\nStats from CraftedWeapon.CalculateFinalStats()";
    }

    private void Build()
    {
        Canvas canvas = UiFactory.CreateCanvas("WeaponsBenchCanvas");
        canvas.transform.SetParent(transform, false);
        panel = UiFactory.CreatePanel(canvas.transform, "BenchPanel", new Vector2(1100f, 680f));

        statsText = UiFactory.CreateText(panel.transform, "Stats", "", 20, TextAnchor.UpperLeft);
        RectTransform srt = statsText.rectTransform;
        srt.anchorMin = new Vector2(0f, 1f);
        srt.anchorMax = new Vector2(0f, 1f);
        srt.pivot = new Vector2(0f, 1f);
        srt.anchoredPosition = new Vector2(420f, -20f);
        srt.sizeDelta = new Vector2(640f, 140f);

        slotText = UiFactory.CreateText(panel.transform, "Slot", "", 20, TextAnchor.UpperLeft);
        RectTransform sl = slotText.rectTransform;
        sl.anchorMin = new Vector2(0f, 1f);
        sl.anchorMax = new Vector2(0f, 1f);
        sl.pivot = new Vector2(0f, 1f);
        sl.anchoredPosition = new Vector2(420f, -160f);
        sl.sizeDelta = new Vector2(400f, 30f);

        GameObject slots = new GameObject("Slots");
        slots.transform.SetParent(panel.transform, false);
        RectTransform slotsRt = slots.AddComponent<RectTransform>();
        slotsRt.anchorMin = new Vector2(0f, 0f);
        slotsRt.anchorMax = new Vector2(0f, 1f);
        slotsRt.pivot = new Vector2(0f, 1f);
        slotsRt.anchoredPosition = new Vector2(16f, -16f);
        slotsRt.sizeDelta = new Vector2(380f, 640f);

        for (int i = 0; i < WeaponSlots.All.Length; i++)
        {
            BenchSlot slot = WeaponSlots.All[i];
            Button b = UiFactory.CreateButton(slots.transform, WeaponSlots.Label(slot), new Vector2(360f, 32f));
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(8f, -8f - i * 36f);
            BenchSlot captured = slot;
            b.onClick.AddListener(() => { selected = captured; Refresh(); });
        }

        GameObject list = new GameObject("PartList");
        list.transform.SetParent(panel.transform, false);
        listRoot = list.transform;
        RectTransform lrt = list.AddComponent<RectTransform>();
        lrt.anchorMin = new Vector2(0f, 0f);
        lrt.anchorMax = new Vector2(0f, 1f);
        lrt.pivot = new Vector2(0f, 1f);
        lrt.anchoredPosition = new Vector2(420f, -200f);
        lrt.sizeDelta = new Vector2(400f, 400f);

        Button save = UiFactory.CreateButton(panel.transform, "Save Personal Firearm", new Vector2(260f, 40f));
        RectTransform saveRt = save.GetComponent<RectTransform>();
        saveRt.anchorMin = new Vector2(1f, 0f);
        saveRt.anchorMax = new Vector2(1f, 0f);
        saveRt.pivot = new Vector2(1f, 0f);
        saveRt.anchoredPosition = new Vector2(-20f, 20f);
        save.onClick.AddListener(() => { if (bench != null) bench.SavePersonalFirearm(); Refresh(); });

        Button close = UiFactory.CreateButton(panel.transform, "Close", new Vector2(140f, 40f));
        RectTransform closeRt = close.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(1f, 1f);
        closeRt.anchoredPosition = new Vector2(-16f, -16f);
        close.onClick.AddListener(Close);
    }
}
