using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShopHud : MonoBehaviour
{
    public static ShopHud Instance { get; private set; }
    public static bool UiOpen { get; private set; }
    public static bool IsUiOpen
    {
        get { return UiOpen; }
    }

    public Text promptText;
    public Text statusText;
    public Text toastText;
    public Text stoneText;

    private float toastUntil;
    private GameObject endPanel;
    private Text endText;
    private bool endScreenVisible;
    private GameObject pausePanel;
    private bool pauseVisible;

    private void Awake()
    {
        Instance = this;
        RestoreRunningTimeScale();
        EnsureEventSystem();
        BuildHud();
    }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null && statusText != null)
        {
            string stone = gm.Stone != null && gm.Stone.held ? " | Stone" : "";
            string defense = "";
            DefensePlacer placer = FindFirstObjectByType<DefensePlacer>();
            if (placer != null)
            {
                defense = "\nDefense G: " + (placer.placing ? "ON" : "OFF") +
                          "  Active " + placer.selected + "  [5-8]";
            }
            statusText.text = "Day " + gm.Day + "/" + RunRules.TotalNights + "  $" + gm.Cash + "  " + RunRules.DisplayPhaseName(gm.Phase) + stone +
                              "\nPresses " + gm.OwnedAmmoPresses + "  Employees " + gm.HiredEmployees +
                              "  Rack " + gm.CountRackGuns() + "/3" + defense;
        }

        if (stoneText != null)
        {
            bool held = gm != null && gm.Stone != null && gm.Stone.held;
            stoneText.gameObject.SetActive(held);
            if (held) stoneText.text = RunRules.StoneItemName + "\n" + RunRules.StoneTooltip;
        }

        if (toastText != null && Time.unscaledTime > toastUntil)
            toastText.text = "";

        if (gm != null && (gm.Phase == GamePhase.Victory || gm.Phase == GamePhase.Defeat))
        {
            if (!endScreenVisible) ShowEnd(gm.Phase);
        }
        else if (endScreenVisible)
        {
            HideEndScreen();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (pauseVisible)
            {
                HidePauseMenu();
            }
            else if (AnyStationUiOpen())
            {
                CloseAllStationUis();
                SetUiOpen(false);
            }
            else if (gm == null || (gm.Phase != GamePhase.Victory && gm.Phase != GamePhase.Defeat))
            {
                ShowPauseMenu();
            }
        }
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
        if (attack != null && open) attack.ignoreInputThisFrame = true;
    }

    public static void ShowToast(string message)
    {
        if (Instance == null || Instance.toastText == null) return;
        Instance.toastText.text = message;
        Instance.toastUntil = Time.unscaledTime + 3f;
    }

    public void SetPrompt(string text)
    {
        if (promptText != null) promptText.text = text ?? "";
    }

    public void HideEndScreen()
    {
        endScreenVisible = false;
        if (endPanel != null) endPanel.SetActive(false);
        HidePauseMenu();
        RestoreRunningTimeScale();
        if (GunsmithGameManager.Instance == null ||
            (GunsmithGameManager.Instance.Phase != GamePhase.Victory &&
             GunsmithGameManager.Instance.Phase != GamePhase.Defeat))
            SetUiOpen(false);
    }

    public static void CloseAllStationUis()
    {
        CloseUi<WeaponsBenchUI>();
        CloseUi<ComputerTerminalUI>();
        CloseUi<ResearchStationUI>();
        CloseUi<AmmoPressUI>();
        CloseUi<GunRackUI>();
        CloseUi<CustomerOrderUI>();
    }

    private static void CloseUi<T>() where T : MonoBehaviour
    {
        T ui = FindFirstObjectByType<T>();
        if (ui == null) return;
        WeaponsBenchUI bench = ui as WeaponsBenchUI;
        if (bench != null) { bench.Close(); return; }
        ComputerTerminalUI pc = ui as ComputerTerminalUI;
        if (pc != null) { pc.Close(); return; }
        ResearchStationUI research = ui as ResearchStationUI;
        if (research != null) { research.Close(); return; }
        AmmoPressUI press = ui as AmmoPressUI;
        if (press != null) { press.Close(); return; }
        GunRackUI rack = ui as GunRackUI;
        if (rack != null) { rack.Close(); return; }
        CustomerOrderUI order = ui as CustomerOrderUI;
        if (order != null) order.Close();
    }

    private void ShowEnd(GamePhase phase)
    {
        if (endPanel == null) return;
        CloseAllStationUis();
        endPanel.SetActive(true);
        endScreenVisible = true;
        SetUiOpen(true);
        if (endText != null)
        {
            endText.text = phase == GamePhase.Victory
                ? "VICTORY\nYou survived Night " + RunRules.TotalNights + ".\nPress Restart or Enter to start a new run."
                : "RUN OVER\nThe shop fell. Press Restart or Enter to try again from Day 1.";
        }
    }

    private void RestartRun()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        HideEndScreen();
        gm.RestartFromEndScreen();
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
        srt.sizeDelta = new Vector2(780f, 110f);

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

        endPanel = UiFactory.CreatePanel(canvas.transform, "EndPanel", new Vector2(680f, 320f));
        endText = UiFactory.CreateText(endPanel.transform, "EndText", "", 28, TextAnchor.UpperCenter);
        RectTransform ert = endText.rectTransform;
        ert.anchorMin = new Vector2(0f, 0.35f);
        ert.anchorMax = new Vector2(1f, 1f);
        ert.offsetMin = new Vector2(24f, 0f);
        ert.offsetMax = new Vector2(-24f, -24f);

        Button restart = UiFactory.CreateButton(endPanel.transform, "Restart", new Vector2(200f, 44f));
        RectTransform rrtb = restart.GetComponent<RectTransform>();
        rrtb.anchorMin = new Vector2(0.5f, 0f);
        rrtb.anchorMax = new Vector2(0.5f, 0f);
        rrtb.pivot = new Vector2(0.5f, 0f);
        rrtb.anchoredPosition = new Vector2(0f, 28f);
        restart.onClick.AddListener(RestartRun);
        endPanel.SetActive(false);

        pausePanel = UiFactory.CreatePanel(canvas.transform, "PausePanel", new Vector2(520f, 240f));
        Text pauseText = UiFactory.CreateText(pausePanel.transform, "PauseText", "PAUSED\nPress Escape or Resume to continue.", 26, TextAnchor.UpperCenter);
        RectTransform pauseTextRt = pauseText.rectTransform;
        pauseTextRt.anchorMin = new Vector2(0f, 0.35f);
        pauseTextRt.anchorMax = new Vector2(1f, 1f);
        pauseTextRt.offsetMin = new Vector2(24f, 0f);
        pauseTextRt.offsetMax = new Vector2(-24f, -24f);
        Button resume = UiFactory.CreateButton(pausePanel.transform, "Resume", new Vector2(180f, 44f));
        RectTransform resumeRt = resume.GetComponent<RectTransform>();
        resumeRt.anchorMin = new Vector2(0.5f, 0f);
        resumeRt.anchorMax = new Vector2(0.5f, 0f);
        resumeRt.pivot = new Vector2(0.5f, 0f);
        resumeRt.anchoredPosition = new Vector2(0f, 28f);
        resume.onClick.AddListener(HidePauseMenu);
        pausePanel.SetActive(false);
    }

    private void ShowPauseMenu()
    {
        if (pausePanel == null) return;
        pausePanel.SetActive(true);
        pauseVisible = true;
        SetUiOpen(true);
        Time.timeScale = RunRules.PauseTimeScale(true);
    }

    private void HidePauseMenu()
    {
        pauseVisible = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        RestoreRunningTimeScale();
        if (!endScreenVisible && !AnyStationUiOpen())
            SetUiOpen(false);
    }

    public static void RestoreRunningTimeScale()
    {
        Time.timeScale = RunRules.PauseTimeScale(false);
    }

    private static bool AnyStationUiOpen()
    {
        return IsOpen<WeaponsBenchUI>() ||
               IsOpen<ComputerTerminalUI>() ||
               IsOpen<ResearchStationUI>() ||
               IsOpen<AmmoPressUI>() ||
               IsOpen<GunRackUI>() ||
               IsOpen<CustomerOrderUI>();
    }

    private static bool IsOpen<T>() where T : MonoBehaviour
    {
        T ui = FindFirstObjectByType<T>();
        if (ui == null) return false;
        WeaponsBenchUI bench = ui as WeaponsBenchUI;
        if (bench != null) return bench.IsOpen;
        ComputerTerminalUI pc = ui as ComputerTerminalUI;
        if (pc != null) return pc.IsOpen;
        ResearchStationUI research = ui as ResearchStationUI;
        if (research != null) return research.IsOpen;
        AmmoPressUI press = ui as AmmoPressUI;
        if (press != null) return press.IsOpen;
        GunRackUI rack = ui as GunRackUI;
        if (rack != null) return rack.IsOpen;
        CustomerOrderUI order = ui as CustomerOrderUI;
        return order != null && order.IsOpen;
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }
}
