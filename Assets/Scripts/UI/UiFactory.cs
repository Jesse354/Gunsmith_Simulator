using UnityEngine;
using UnityEngine.UI;

public static class UiFactory
{
    public static Font DefaultFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }

    public static Canvas CreateCanvas(string name)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static Text CreateText(Transform parent, string name, string content, int size, TextAnchor anchor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = DefaultFont();
        text.fontSize = size;
        text.color = new Color(0.90f, 0.95f, 1f, 1f);
        text.alignment = anchor;
        text.text = content;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform rt = text.rectTransform;
        rt.sizeDelta = new Vector2(800, 40);
        return text;
    }

    public static Button CreateButton(Transform parent, string label, Vector2 size)
    {
        GameObject go = new GameObject(label);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = new Color(0.16f, 0.22f, 0.30f, 0.95f);
        Button button = go.AddComponent<Button>();
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        Text text = CreateText(go.transform, "Label", label, 18, TextAnchor.MiddleCenter);
        RectTransform tr = text.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        return button;
    }

    public static GameObject CreatePanel(Transform parent, string name, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = new Color(0.07f, 0.10f, 0.14f, 0.94f);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        return go;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
