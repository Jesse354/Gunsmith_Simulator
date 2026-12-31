using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WorldStationLabels : MonoBehaviour
{
    private readonly List<StationLabel> labels = new List<StationLabel>();
    private float nextScan;
    private Sprite pillSprite;

    private class StationLabel
    {
        public Transform target;
        public Canvas canvas;
        public CanvasGroup group;
        public Text text;
    }

    private void Awake()
    {
        pillSprite = MakePillSprite();
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.5f;
            RescanStations();
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        for (int i = labels.Count - 1; i >= 0; i--)
        {
            StationLabel label = labels[i];
            if (label.target == null || label.canvas == null)
            {
                if (label.canvas != null) Destroy(label.canvas.gameObject);
                labels.RemoveAt(i);
                continue;
            }

            Vector3 world = label.target.position + Vector3.up * LabelHeight(label.target);
            label.canvas.transform.position = world;
            label.canvas.transform.rotation = Quaternion.LookRotation(label.canvas.transform.position - cam.transform.position);

            float distance = Vector3.Distance(cam.transform.position, label.target.position);
            float alpha = RunRules.StationLabelAlpha(distance);
            bool visible = RunRules.StationLabelVisible(distance) && alpha > 0.01f && !ShopHud.IsUiOpen;
            label.canvas.gameObject.SetActive(visible);
            if (label.group != null) label.group.alpha = alpha;
        }
    }

    private void RescanStations()
    {
        BindNamed("CustomerCounter", "Customer Counter");
        BindNamed("ComputerTerminal", "Office PC");
        BindNamed("Weapons_Bench_Temp", "Weapons Bench");
        BindNamed("ResearchStation", "Research Station");
        BindNamed("GunRack", "Gun Rack");
        BindNamed("BackDoor", "Back Door");
        BindNamed("StartNightBell", RunRules.StartNightBellLabel);

        AmmoPressStation[] presses = FindObjectsByType<AmmoPressStation>(FindObjectsSortMode.None);
        for (int i = 0; i < presses.Length; i++)
        {
            if (presses[i] == null) continue;
            BindTransform(presses[i].transform, "Ammo Press");
        }
    }

    private void BindNamed(string objectName, string caption)
    {
        GameObject go = GameObject.Find(objectName);
        if (go != null) BindTransform(go.transform, caption);
    }

    private void BindTransform(Transform target, string caption)
    {
        for (int i = 0; i < labels.Count; i++)
        {
            if (labels[i].target == target)
            {
                if (labels[i].text != null) labels[i].text.text = caption;
                return;
            }
        }

        labels.Add(CreateLabel(target, caption));
    }

    private StationLabel CreateLabel(Transform target, string caption)
    {
        GameObject root = new GameObject("StationLabel_" + caption);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 20;
        CanvasGroup group = root.AddComponent<CanvasGroup>();
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(220f, 42f);
        root.transform.localScale = Vector3.one * 0.012f;

        GameObject pill = new GameObject("Pill");
        pill.transform.SetParent(root.transform, false);
        Image image = pill.AddComponent<Image>();
        image.sprite = pillSprite;
        image.color = new Color(0.051f, 0.071f, 0.098f, 0.85f);
        image.type = Image.Type.Sliced;
        RectTransform pillRt = image.rectTransform;
        pillRt.anchorMin = Vector2.zero;
        pillRt.anchorMax = Vector2.one;
        pillRt.offsetMin = Vector2.zero;
        pillRt.offsetMax = Vector2.zero;

        Text text = UiFactory.CreateText(root.transform, "Caption", caption, 22, TextAnchor.MiddleCenter);
        text.color = new Color(0.910f, 0.945f, 0.980f, 1f);
        RectTransform tr = text.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        return new StationLabel
        {
            target = target,
            canvas = canvas,
            group = group,
            text = text
        };
    }

    private static float LabelHeight(Transform target)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null)
            return renderer.bounds.extents.y + RunRules.StationLabelHeight;
        return 1.2f + RunRules.StationLabelHeight;
    }

    private static Sprite MakePillSprite()
    {
        Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        Color white = Color.white;
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                tex.SetPixel(x, y, white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, 8f, 8f), new Vector2(0.5f, 0.5f), 8f);
    }
}
