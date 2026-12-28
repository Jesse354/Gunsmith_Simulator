using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShopHud : MonoBehaviour
{
    public static ShopHud Instance { get; private set; }
    public static bool UiOpen { get; private set; }

    public Text promptText;
    public Text statusText;
    public Text toastText;
    public Text stoneText;

    private float toastUntil;
    private GameObject endPanel;
    private Text endText;

    private void Awake()
    {
        Instance = this;
        EnsureEventSystem();
        BuildHud();
    }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null && statusText != null)
        {
            string stone = gm.Stone != null && gm.Stone.held ? " | Stone" : "";
            statusText.text = "Day " + gm.Day + "/30  $" + gm.Cash + "  " + gm.Phase + stone +
                              "\nPresses " + gm.OwnedAmmoPresses + "  Employees " + gm.HiredEmployees +
                              "  Rack " + gm.CountRackGuns() + "/3";
        }

        if (stoneText != null)
        {
            bool held = gm != null && gm.Stone != null && gm.Stone.held;
            stoneText.gameObject.SetActive(held);
            if (held) stoneText.text = RunRules.StoneItemName + "\n" + RunRules.StoneTooltip;
        }

        if (toastText != null && Time.time > toastUntil)
            toastText.text = "";

        if (gm != null && (gm.Phase == GamePhase.Victory || gm.Phase == GamePhase.Defeat))
            ShowEnd(gm.Phase);

        if (Input.GetKeyDown(KeyCode.Escape) && UiOpen)
            SetUiOpen(false);
    }

    public static void SetUiOpen(bool open)
    {
        UiOpen = open;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
        CameraMovement look = FindFirstObjectByType<CameraMovement>();
        if (look != null) look.uiBlocksLook = open;
        PlayerMovement move = FindFirstObjectByType<PlayerMovement>();
        if (move != null) move.uiBlocksMove = open;
        Attack attack = FindFirstObjectByType<Attack>();
        if (attack != null) attack.ignoreInputThisFrame = open;
    }

    public static void ShowToast(string message)
    {
        if (Instance == null || Instance.toastText == null) return;
        Instance.toastText.text = message;
        Instance.toastUntil = Time.time + 3f;
    }

    public void SetPrompt(string text)
    {
        if (promptText != null) promptText.text = text ?? "";
    }

    private void ShowEnd(GamePhase phase)
    {
        if (endPanel == null) return;
        endPanel.SetActive(true);
        SetUiOpen(true);
        if (endText != null)
        {
            endText.text = phase == GamePhase.Victory
                ? "VICTORY\nYou survived Night 30."
                : "RUN OVER\nThe shop resets to Day 1.";
        }
    }

    private void BuildHud()
    {
        Canvas canvas = UiFactory.CreateCanvas("ShopHudCanvas");
        canvas.transform.SetParent(transform, false);

        statusText = UiFactory.CreateText(canvas.transform, "Status", "", 22, TextAnchor.UpperLeft);
        RectTransform srt = statusText.rectTransform;
        srt.anchorMin = new Vector2(0f, 1f);
        srt.anchorMax = new Vector2(0f, 1f);
        srt.pivot = new Vector2(0f, 1f);
        srt.anchoredPosition = new Vector2(24f, -18f);
        srt.sizeDelta = new Vector2(700f, 80f);

        promptText = UiFactory.CreateText(canvas.transform, "Prompt", "", 24, TextAnchor.LowerCenter);
        RectTransform prt = promptText.rectTransform;
        prt.anchorMin = new Vector2(0.5f, 0f);
        prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0f, 48f);
        prt.sizeDelta = new Vector2(900f, 40f);

        toastText = UiFactory.CreateText(canvas.transform, "Toast", "", 22, TextAnchor.UpperCenter);
        RectTransform trt = toastText.rectTransform;
        trt.anchorMin = new Vector2(0.5f, 1f);
        trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -90f);
        trt.sizeDelta = new Vector2(900f, 40f);

        stoneText = UiFactory.CreateText(canvas.transform, "Stone", "", 18, TextAnchor.UpperRight);
        RectTransform rrt = stoneText.rectTransform;
        rrt.anchorMin = new Vector2(1f, 1f);
        rrt.anchorMax = new Vector2(1f, 1f);
        rrt.pivot = new Vector2(1f, 1f);
        rrt.anchoredPosition = new Vector2(-24f, -18f);
        rrt.sizeDelta = new Vector2(420f, 70f);
        stoneText.gameObject.SetActive(false);

        endPanel = UiFactory.CreatePanel(canvas.transform, "EndPanel", new Vector2(640f, 280f));
        endText = UiFactory.CreateText(endPanel.transform, "EndText", "", 32, TextAnchor.MiddleCenter);
        UiFactory.Stretch(endText.rectTransform);
        endPanel.SetActive(false);
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }
}
