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
    private GameObject mainMenuPanel;
    private bool mainMenuVisible;
    private GameObject controlsPanel;
    private bool controlsVisible;
    private bool controlsFromPause;

    private GameObject crosshairRoot;
    private Image[] hitmarkerTicks;
    private float hitmarkerUntil;
    private bool hitmarkerKill;
    private int hitmarkerPulse;
    private GameObject hpRoot;
    private Image hpFill;
    private Text hpLabel;
    private Image[] damageEdges;
    private float damageFlashUntil;
    private GameObject weaponCard;
    private Text weaponSlotText;
    private Text weaponAmmoText;
    private Text weaponDamageText;
    private Image ammoBadge;
    private Text ammoBadgeText;
    private GameObject phasePill;
    private Text phasePillText;
    private Text pauseAudioLabel;
    private PlayerHealth boundHealth;
    private bool subscribedEnemyEvents;
    private int lastHeardWave;
    private DefensePlacer cachedPlacer;
    private Attack cachedAttack;
    private NightWaveSpawner cachedSpawner;

    private static readonly Color PanelColor = new Color(0.051f, 0.071f, 0.098f, 0.85f);
    private static readonly Color TextColor = new Color(0.910f, 0.945f, 0.980f, 1f);
    private static readonly Color AccentColor = new Color(0.486f, 0.769f, 0.980f, 1f);
    private static readonly Color HpFillColor = new Color(0.878f, 0.322f, 0.322f, 1f);
    private static readonly Color HitmarkerColor = new Color(1f, 0.420f, 0.420f, 1f);

    private void Awake()
    {
        Instance = this;
        RestoreRunningTimeScale();
        EnsureEventSystem();
        BuildHud();
        SubscribeEnemyEvents();
    }

    private void OnEnable()
    {
        SubscribeEnemyEvents();
    }

    private void Start()
    {
        BindPlayerHealth();
        if (RunRules.ShouldShowMainMenuOnLaunch())
            ShowMainMenu();
    }

    private void OnDisable()
    {
        UnsubscribeEnemyEvents();
        UnbindPlayerHealth();
    }

    private void OnDestroy()
    {
        UnsubscribeEnemyEvents();
        UnbindPlayerHealth();
    }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null && statusText != null)
        {
            string stone = gm.Stone != null && gm.Stone.held ? " | Stone" : "";
            string defense = "";
            DefensePlacer placer = ResolveCached(ref cachedPlacer);
            if (placer != null)
            {
                defense = "\nDefense G: " + (placer.placing ? "ON" : "OFF") +
                          "  Active " + placer.selected + "  [5-8]" +
                          (placer.placing ? "  Q/Z/scroll rotate" : "");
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

        RefreshCombatHud(gm);
        BindPlayerHealth();
        MaybePlayWaveHorn(gm);

        if (Input.GetKeyDown(KeyCode.Escape))
            HandleEscape(gm);
    }

    private void LateUpdate()
    {
        if (mainMenuVisible)
        {
            SetUiOpen(true);
            Time.timeScale = RunRules.PauseTimeScale(true);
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

    public void ShowHitmarker(bool killed)
    {
        hitmarkerKill = killed;
        hitmarkerPulse++;
        float duration = killed ? RunRules.HitmarkerKillSeconds : RunRules.HitmarkerHitSeconds;
        hitmarkerUntil = Time.unscaledTime + duration;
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

    private void HandleEscape(GunsmithGameManager gm)
    {
        bool victoryOrDefeat = gm != null && (gm.Phase == GamePhase.Victory || gm.Phase == GamePhase.Defeat);
        if (controlsVisible)
        {
            HideControls();
            return;
        }

        EscapeMenuAction action = RunRules.ResolveEscape(pauseVisible, AnyStationUiOpen(), victoryOrDefeat, mainMenuVisible);
        if (action == EscapeMenuAction.ClosePause)
            HidePauseMenu();
        else if (action == EscapeMenuAction.CloseStationUi)
        {
            CloseAllStationUis();
            SetUiOpen(false);
        }
        else if (action == EscapeMenuAction.OpenPause)
            ShowPauseMenu();
    }

    private void ShowEnd(GamePhase phase)
    {
        if (endPanel == null) return;
        CloseAllStationUis();
        HideMainMenuVisual();
        endPanel.SetActive(true);
        endScreenVisible = true;
        SetUiOpen(true);
        if (endText != null)
        {
            GunsmithGameManager endGm = GunsmithGameManager.Instance;
            int nightReached = endGm != null ? endGm.Day : 1;
            endText.text = phase == GamePhase.Victory
                ? EndScreenUI.VictoryCopy()
                : EndScreenUI.DefeatCopy(nightReached);
        }
    }

    private void RestartRun()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        HideEndScreen();
        RestoreRunningTimeScale();
        SetUiOpen(false);
        gm.RestartFromEndScreen();
    }

    private void BuildHud()
    {
        Canvas canvas = UiFactory.CreateCanvas("ShopHudCanvas");
        canvas.transform.SetParent(transform, false);

        statusText = UiFactory.CreateText(canvas.transform, "Status", "", 22, TextAnchor.UpperLeft);
        statusText.color = TextColor;
        RectTransform srt = statusText.rectTransform;
        srt.anchorMin = new Vector2(0f, 1f);
        srt.anchorMax = new Vector2(0f, 1f);
        srt.pivot = new Vector2(0f, 1f);
        srt.anchoredPosition = new Vector2(24f, -18f);
        srt.sizeDelta = new Vector2(780f, 110f);

        promptText = UiFactory.CreateText(canvas.transform, "Prompt", "", 24, TextAnchor.LowerCenter);
        promptText.color = TextColor;
        RectTransform prt = promptText.rectTransform;
        prt.anchorMin = new Vector2(0.5f, 0f);
        prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0f, 48f);
        prt.sizeDelta = new Vector2(900f, 40f);

        toastText = UiFactory.CreateText(canvas.transform, "Toast", "", 22, TextAnchor.UpperCenter);
        toastText.color = TextColor;
        RectTransform trt = toastText.rectTransform;
        trt.anchorMin = new Vector2(0.5f, 1f);
        trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -118f);
        trt.sizeDelta = new Vector2(900f, 40f);

        stoneText = UiFactory.CreateText(canvas.transform, "Stone", "", 18, TextAnchor.UpperRight);
        stoneText.color = TextColor;
        RectTransform rrt = stoneText.rectTransform;
        rrt.anchorMin = new Vector2(1f, 1f);
        rrt.anchorMax = new Vector2(1f, 1f);
        rrt.pivot = new Vector2(1f, 1f);
        rrt.anchoredPosition = new Vector2(-24f, -18f);
        rrt.sizeDelta = new Vector2(420f, 70f);
        stoneText.gameObject.SetActive(false);

        BuildPhasePill(canvas.transform);
        BuildCrosshair(canvas.transform);
        BuildHpBar(canvas.transform);
        BuildWeaponCard(canvas.transform);
        BuildDamageEdges(canvas.transform);

        endPanel = UiFactory.CreatePanel(canvas.transform, "EndPanel", new Vector2(680f, 320f));
        TintPanel(endPanel);
        endText = UiFactory.CreateText(endPanel.transform, "EndText", "", 28, TextAnchor.UpperCenter);
        endText.color = TextColor;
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

        BuildPausePanel(canvas.transform);
        BuildMainMenu(canvas.transform);
        BuildControlsPanel(canvas.transform);
    }

    private void BuildPhasePill(Transform canvas)
    {
        phasePill = UiFactory.CreatePanel(canvas, "PhasePill", new Vector2(860f, 42f));
        TintPanel(phasePill);
        RectTransform rt = phasePill.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -16f);
        phasePillText = UiFactory.CreateText(phasePill.transform, "PhasePillText", "", 20, TextAnchor.MiddleCenter);
        phasePillText.color = AccentColor;
        UiFactory.Stretch(phasePillText.rectTransform);
        phasePill.SetActive(false);
    }

    private void BuildCrosshair(Transform canvas)
    {
        crosshairRoot = new GameObject("Crosshair");
        crosshairRoot.transform.SetParent(canvas, false);
        RectTransform rt = crosshairRoot.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(48f, 48f);

        CreateCrosshairArm(crosshairRoot.transform, "ArmL", new Vector2(-14f, 0f), new Vector2(12f, 2f));
        CreateCrosshairArm(crosshairRoot.transform, "ArmR", new Vector2(14f, 0f), new Vector2(12f, 2f));
        CreateCrosshairArm(crosshairRoot.transform, "ArmU", new Vector2(0f, 14f), new Vector2(2f, 12f));
        CreateCrosshairArm(crosshairRoot.transform, "ArmD", new Vector2(0f, -14f), new Vector2(2f, 12f));

        hitmarkerTicks = new Image[4];
        hitmarkerTicks[0] = CreateCrosshairArm(crosshairRoot.transform, "HitL", new Vector2(-11f, 11f), new Vector2(10f, 3f));
        hitmarkerTicks[1] = CreateCrosshairArm(crosshairRoot.transform, "HitR", new Vector2(11f, 11f), new Vector2(10f, 3f));
        hitmarkerTicks[2] = CreateCrosshairArm(crosshairRoot.transform, "HitDL", new Vector2(-11f, -11f), new Vector2(10f, 3f));
        hitmarkerTicks[3] = CreateCrosshairArm(crosshairRoot.transform, "HitDR", new Vector2(11f, -11f), new Vector2(10f, 3f));
        for (int i = 0; i < hitmarkerTicks.Length; i++)
            hitmarkerTicks[i].gameObject.SetActive(false);
        crosshairRoot.SetActive(false);
    }

    private static Image CreateCrosshairArm(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = TextColor;
        RectTransform rt = image.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return image;
    }

    private void BuildHpBar(Transform canvas)
    {
        hpRoot = UiFactory.CreatePanel(canvas, "HpPanel", new Vector2(260f, 48f));
        TintPanel(hpRoot);
        RectTransform rt = hpRoot.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(24f, 24f);

        hpLabel = UiFactory.CreateText(hpRoot.transform, "HpLabel", "HP 0 / 0", 16, TextAnchor.UpperLeft);
        hpLabel.color = TextColor;
        RectTransform lrt = hpLabel.rectTransform;
        lrt.anchorMin = new Vector2(0f, 1f);
        lrt.anchorMax = new Vector2(1f, 1f);
        lrt.pivot = new Vector2(0f, 1f);
        lrt.anchoredPosition = new Vector2(8f, -4f);
        lrt.sizeDelta = new Vector2(-16f, 20f);

        GameObject barBg = new GameObject("HpBarBg");
        barBg.transform.SetParent(hpRoot.transform, false);
        Image bg = barBg.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
        RectTransform bgr = bg.rectTransform;
        bgr.anchorMin = new Vector2(0f, 0f);
        bgr.anchorMax = new Vector2(1f, 0f);
        bgr.pivot = new Vector2(0.5f, 0f);
        bgr.anchoredPosition = new Vector2(0f, 8f);
        bgr.sizeDelta = new Vector2(-16f, 24f);
        bgr.offsetMin = new Vector2(8f, 8f);
        bgr.offsetMax = new Vector2(-8f, 32f);

        GameObject fillGo = new GameObject("HpFill");
        fillGo.transform.SetParent(barBg.transform, false);
        hpFill = fillGo.AddComponent<Image>();
        hpFill.color = HpFillColor;
        RectTransform frt = hpFill.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = new Vector2(1f, 1f);
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        hpFill.type = Image.Type.Filled;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        hpFill.fillAmount = 1f;
    }

    private void BuildWeaponCard(Transform canvas)
    {
        weaponCard = UiFactory.CreatePanel(canvas, "WeaponCard", new Vector2(300f, 84f));
        TintPanel(weaponCard);
        RectTransform rt = weaponCard.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-24f, 24f);

        weaponSlotText = UiFactory.CreateText(weaponCard.transform, "Slot", "", 16, TextAnchor.UpperLeft);
        weaponSlotText.color = TextColor;
        RectTransform srt = weaponSlotText.rectTransform;
        srt.anchorMin = new Vector2(0f, 1f);
        srt.anchorMax = new Vector2(1f, 1f);
        srt.pivot = new Vector2(0f, 1f);
        srt.anchoredPosition = new Vector2(12f, -8f);
        srt.sizeDelta = new Vector2(-24f, 22f);

        weaponDamageText = UiFactory.CreateText(weaponCard.transform, "Damage", "", 14, TextAnchor.UpperRight);
        weaponDamageText.color = AccentColor;
        RectTransform drt = weaponDamageText.rectTransform;
        drt.anchorMin = new Vector2(0.55f, 1f);
        drt.anchorMax = new Vector2(1f, 1f);
        drt.pivot = new Vector2(1f, 1f);
        drt.anchoredPosition = new Vector2(-12f, -8f);
        drt.sizeDelta = new Vector2(-12f, 22f);

        weaponAmmoText = UiFactory.CreateText(weaponCard.transform, "Ammo", "", 28, TextAnchor.LowerLeft);
        weaponAmmoText.color = AccentColor;
        RectTransform art = weaponAmmoText.rectTransform;
        art.anchorMin = new Vector2(0f, 0f);
        art.anchorMax = new Vector2(0.7f, 0f);
        art.pivot = new Vector2(0f, 0f);
        art.anchoredPosition = new Vector2(12f, 10f);
        art.sizeDelta = new Vector2(180f, 40f);

        GameObject badgeGo = new GameObject("AmmoBadge");
        badgeGo.transform.SetParent(weaponCard.transform, false);
        ammoBadge = badgeGo.AddComponent<Image>();
        ammoBadge.color = TextColor;
        RectTransform brt = ammoBadge.rectTransform;
        brt.anchorMin = new Vector2(1f, 0.5f);
        brt.anchorMax = new Vector2(1f, 0.5f);
        brt.pivot = new Vector2(1f, 0.5f);
        brt.anchoredPosition = new Vector2(-12f, -8f);
        brt.sizeDelta = new Vector2(64f, 28f);
        ammoBadgeText = UiFactory.CreateText(badgeGo.transform, "BadgeLabel", "FMJ", 16, TextAnchor.MiddleCenter);
        ammoBadgeText.color = new Color(0.05f, 0.07f, 0.10f, 1f);
        UiFactory.Stretch(ammoBadgeText.rectTransform);
        weaponCard.SetActive(false);
    }

    private void BuildDamageEdges(Transform canvas)
    {
        damageEdges = new Image[4];
        damageEdges[0] = CreateEdge(canvas, "EdgeTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 28f));
        damageEdges[1] = CreateEdge(canvas, "EdgeBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f));
        damageEdges[2] = CreateEdge(canvas, "EdgeLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(28f, 0f));
        damageEdges[3] = CreateEdge(canvas, "EdgeRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(28f, 0f));
        SetDamageEdgeAlpha(0f);
    }

    private static Image CreateEdge(Transform canvas, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(canvas, false);
        Image image = go.AddComponent<Image>();
        image.color = new Color(0.85f, 0.12f, 0.12f, 0f);
        image.raycastTarget = false;
        RectTransform rt = image.rectTransform;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        return image;
    }

    private void BuildPausePanel(Transform canvas)
    {
        pausePanel = UiFactory.CreatePanel(canvas, "PausePanel", new Vector2(520f, 420f));
        TintPanel(pausePanel);
        Text pauseText = UiFactory.CreateText(pausePanel.transform, "PauseText", "PAUSED\nPress Escape or Resume to continue.", 26, TextAnchor.UpperCenter);
        pauseText.color = TextColor;
        RectTransform pauseTextRt = pauseText.rectTransform;
        pauseTextRt.anchorMin = new Vector2(0f, 1f);
        pauseTextRt.anchorMax = new Vector2(1f, 1f);
        pauseTextRt.pivot = new Vector2(0.5f, 1f);
        pauseTextRt.anchoredPosition = new Vector2(0f, -20f);
        pauseTextRt.sizeDelta = new Vector2(-32f, 80f);

        CreateMenuButton(pausePanel.transform, "Resume", 0, HidePauseMenu);
        CreateMenuButton(pausePanel.transform, "Controls", 1, () => ShowControls(true));
        Button audio = CreateMenuButton(pausePanel.transform, "Audio On/Off", 2, ToggleAudio);
        pauseAudioLabel = audio.GetComponentInChildren<Text>();
        CreateMenuButton(pausePanel.transform, "Restart Demo", 3, RestartDemoFromPause);
        CreateMenuButton(pausePanel.transform, "Main Menu", 4, ReturnToMainMenu);
        pausePanel.SetActive(false);
    }

    private void BuildMainMenu(Transform canvas)
    {
        mainMenuPanel = UiFactory.CreatePanel(canvas, "MainMenuPanel", new Vector2(640f, 460f));
        TintPanel(mainMenuPanel);
        Text eyebrow = UiFactory.CreateText(mainMenuPanel.transform, "Eyebrow", "Clanker Studios", 18, TextAnchor.UpperCenter);
        eyebrow.color = AccentColor;
        PlaceTop(eyebrow.rectTransform, -18f, 28f);
        Text title = UiFactory.CreateText(mainMenuPanel.transform, "Title", "GUNSMITH SIMULATOR", 36, TextAnchor.UpperCenter);
        title.color = TextColor;
        PlaceTop(title.rectTransform, -52f, 48f);
        Text subtitle = UiFactory.CreateText(mainMenuPanel.transform, "Subtitle", "5-Night Demo", 22, TextAnchor.UpperCenter);
        subtitle.color = AccentColor;
        PlaceTop(subtitle.rectTransform, -104f, 32f);

        CreateMenuButton(mainMenuPanel.transform, "Play 5-Night Demo", 0, PlayDemo, 168f);
        CreateMenuButton(mainMenuPanel.transform, "Controls", 1, () => ShowControls(false), 168f);
        CreateMenuButton(mainMenuPanel.transform, "Quit", 2, QuitGame, 168f);
        mainMenuPanel.SetActive(false);
    }

    private void BuildControlsPanel(Transform canvas)
    {
        controlsPanel = UiFactory.CreatePanel(canvas, "ControlsPanel", new Vector2(720f, 460f));
        TintPanel(controlsPanel);
        Text title = UiFactory.CreateText(controlsPanel.transform, "ControlsTitle", "CONTROLS", 28, TextAnchor.UpperCenter);
        title.color = AccentColor;
        PlaceTop(title.rectTransform, -18f, 36f);
        Text body = UiFactory.CreateText(controlsPanel.transform, "ControlsBody", RunRules.ControlsPanelText, 22, TextAnchor.UpperLeft);
        body.color = TextColor;
        RectTransform brt = body.rectTransform;
        brt.anchorMin = new Vector2(0f, 0f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.offsetMin = new Vector2(36f, 72f);
        brt.offsetMax = new Vector2(-36f, -64f);
        Button close = UiFactory.CreateButton(controlsPanel.transform, "Close", new Vector2(180f, 44f));
        RectTransform crt = close.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0f);
        crt.anchorMax = new Vector2(0.5f, 0f);
        crt.pivot = new Vector2(0.5f, 0f);
        crt.anchoredPosition = new Vector2(0f, 20f);
        close.onClick.AddListener(HideControls);
        controlsPanel.SetActive(false);
    }

    private static void PlaceTop(RectTransform rt, float y, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(-24f, height);
    }

    private Button CreateMenuButton(Transform parent, string label, int index, UnityEngine.Events.UnityAction action)
    {
        return CreateMenuButton(parent, label, index, action, 118f);
    }

    private Button CreateMenuButton(Transform parent, string label, int index, UnityEngine.Events.UnityAction action, float startY)
    {
        Button button = UiFactory.CreateButton(parent, label, new Vector2(280f, 44f));
        RectTransform rt = button.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 24f + (4 - index) * 52f);
        if (startY != 118f)
            rt.anchoredPosition = new Vector2(0f, startY - index * 56f);
        button.onClick.AddListener(action);
        return button;
    }

    private static void TintPanel(GameObject panel)
    {
        if (panel == null) return;
        Image image = panel.GetComponent<Image>();
        if (image != null) image.color = PanelColor;
    }

    private void ShowPauseMenu()
    {
        if (pausePanel == null || mainMenuVisible) return;
        pausePanel.SetActive(true);
        pauseVisible = true;
        RefreshAudioLabel();
        SetUiOpen(true);
        Time.timeScale = RunRules.PauseTimeScale(true);
    }

    private void HidePauseMenu()
    {
        pauseVisible = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (controlsVisible && controlsFromPause) HideControls();
        RestoreRunningTimeScale();
        if (!endScreenVisible && !AnyStationUiOpen() && !mainMenuVisible)
            SetUiOpen(false);
    }

    private void ShowMainMenu()
    {
        mainMenuVisible = true;
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        CloseAllStationUis();
        HidePauseMenuVisual();
        SetUiOpen(true);
        Time.timeScale = RunRules.PauseTimeScale(true);
    }

    private void HideMainMenuVisual()
    {
        mainMenuVisible = false;
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
    }

    private void HidePauseMenuVisual()
    {
        pauseVisible = false;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    private void PlayDemo()
    {
        RunRules.IsDemoMode = true;
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null) gm.StartNewRun();
        RunRules.MarkPlaySessionStarted();
        HideMainMenuVisual();
        HideControls();
        RestoreRunningTimeScale();
        SetUiOpen(false);
    }

    private void ShowControls(bool fromPause)
    {
        controlsFromPause = fromPause;
        controlsVisible = true;
        if (controlsPanel != null) controlsPanel.SetActive(true);
        SetUiOpen(true);
        Time.timeScale = RunRules.PauseTimeScale(true);
    }

    private void HideControls()
    {
        controlsVisible = false;
        if (controlsPanel != null) controlsPanel.SetActive(false);
        if (mainMenuVisible)
        {
            SetUiOpen(true);
            Time.timeScale = RunRules.PauseTimeScale(true);
            return;
        }
        if (pauseVisible)
        {
            SetUiOpen(true);
            Time.timeScale = RunRules.PauseTimeScale(true);
            return;
        }
        RestoreRunningTimeScale();
        if (!endScreenVisible && !AnyStationUiOpen())
            SetUiOpen(false);
    }

    private void ToggleAudio()
    {
        PlaceholderAudio.ToggleMute();
        RefreshAudioLabel();
    }

    private void RefreshAudioLabel()
    {
        if (pauseAudioLabel != null)
            pauseAudioLabel.text = PlaceholderAudio.Muted ? "Audio Off" : "Audio On";
    }

    private void RestartDemoFromPause()
    {
        RunRules.MarkPlaySessionStarted();
        RestoreRunningTimeScale();
        Time.timeScale = RunRules.TimeScaleAfterRestartOrMainMenu();
        SetUiOpen(false);
        HidePauseMenuVisual();
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null) gm.RestartFromEndScreen();
    }

    private void ReturnToMainMenu()
    {
        RunRules.MarkReturnToMainMenu();
        RestoreRunningTimeScale();
        Time.timeScale = RunRules.TimeScaleAfterRestartOrMainMenu();
        SetUiOpen(true);
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null) gm.RestartFromEndScreen();
    }

    private void QuitGame()
    {
        if (Application.isEditor) return;
        Application.Quit();
    }

    public static void RestoreRunningTimeScale()
    {
        Time.timeScale = RunRules.PauseTimeScale(false);
    }

    private void RefreshCombatHud(GunsmithGameManager gm)
    {
        bool menuOrEnd = mainMenuVisible || pauseVisible || controlsVisible || endScreenVisible || AnyStationUiOpen();
        Attack attack = ResolveCached(ref cachedAttack);
        bool gunEquipped = attack != null && attack.currentWeapon != null;
        PlayerHealth health = boundHealth;
        bool dead = health != null && health.IsDead;
        bool combatCapable = RunRules.CombatHudCapable(gunEquipped, dead, menuOrEnd);
        bool showCrosshair = RunRules.CrosshairVisible(IsUiOpen || menuOrEnd, combatCapable);

        if (crosshairRoot != null) crosshairRoot.SetActive(showCrosshair);
        bool markerOn = showCrosshair && Time.unscaledTime < hitmarkerUntil;
        if (hitmarkerTicks != null)
        {
            Color c = hitmarkerKill ? new Color(1f, 0.92f, 0.92f, 1f) : HitmarkerColor;
            Vector2 size = hitmarkerKill ? new Vector2(14f, 4f) : new Vector2(10f, 3f);
            for (int i = 0; i < hitmarkerTicks.Length; i++)
            {
                if (hitmarkerTicks[i] == null) continue;
                hitmarkerTicks[i].gameObject.SetActive(markerOn);
                hitmarkerTicks[i].color = c;
                hitmarkerTicks[i].rectTransform.sizeDelta = size;
            }
        }

        if (hpRoot != null)
        {
            bool showHp = !mainMenuVisible;
            hpRoot.SetActive(showHp);
            if (showHp && health != null)
            {
                int max = Mathf.Max(1, Mathf.RoundToInt(health.MaxHealth));
                int cur = Mathf.Clamp(Mathf.RoundToInt(health.CurrentHealth), 0, max);
                if (hpLabel != null) hpLabel.text = RunRules.HpLabel(cur, max);
                if (hpFill != null) hpFill.fillAmount = max > 0 ? (float)cur / max : 0f;
            }
        }

        RefreshWeaponCard(gm, gunEquipped && !mainMenuVisible);
        RefreshPhasePill(gm);
        RefreshDamageFlash();
    }

    private void RefreshWeaponCard(GunsmithGameManager gm, bool show)
    {
        if (weaponCard == null) return;
        weaponCard.SetActive(show);
        if (!show) return;

        Attack attack = ResolveCached(ref cachedAttack);
        CraftedWeapon weapon = attack != null ? attack.currentWeapon : null;
        if (weapon == null)
        {
            weaponCard.SetActive(false);
            return;
        }

        int slot = 1;
        if (gm != null && gm.EquippedRackSlot >= 0) slot = gm.EquippedRackSlot + 1;
        if (weaponSlotText != null)
            weaponSlotText.text = RunRules.WeaponCardSlotLine(slot, string.IsNullOrEmpty(weapon.weaponName) ? "Weapon" : weapon.weaponName);

        int mag = weapon.currentAmmoInMag;
        int reserve = 0;
        Inventory inventory = gm != null ? gm.PlayerInventory : null;
        if (inventory == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) inventory = player.GetComponent<Inventory>();
        }
        CaliberData caliber = weapon.GetCaliber();
        if (inventory != null && caliber != null)
            reserve = inventory.GetAmmoCount(caliber, weapon.GetReserveAmmoType());
        if (weaponAmmoText != null)
            weaponAmmoText.text = mag < 0 ? "∞ / " + reserve : mag + " / " + reserve;
        WeaponStats stats = weapon.CalculateFinalStats();
        if (weaponDamageText != null)
            weaponDamageText.text = stats != null && stats.isComplete ? "DMG " + stats.finalDamage.ToString("0.0") : "";

        EnumsAmmoTypeForCost badgeType = ToCostType(weapon.GetReserveAmmoType());
        if (ammoBadgeText != null) ammoBadgeText.text = RunRules.AmmoBadgeLabel(badgeType);
        if (ammoBadge != null) ammoBadge.color = AmmoBadgeColor(badgeType);
    }

    private void RefreshPhasePill(GunsmithGameManager gm)
    {
        if (phasePill == null || phasePillText == null) return;
        if (gm == null || mainMenuVisible)
        {
            phasePill.SetActive(false);
            return;
        }

        int waveNumber = 0;
        int waveCount = 0;
        int zombiesLeft = 0;
        NightWaveSpawner spawner = ResolveCached(ref cachedSpawner);
        if (spawner != null)
        {
            waveNumber = spawner.CurrentWave;
            waveCount = spawner.WaveCount;
            zombiesLeft = spawner.ZombiesAlive;
        }

        if (gm.Phase == GamePhase.NightDefense && waveNumber <= 0)
        {
            phasePill.SetActive(false);
            return;
        }

        string text = RunRules.PhasePillText(gm.Phase, gm.Day, RunRules.TotalNights, waveNumber, waveCount, zombiesLeft);
        bool show = !string.IsNullOrEmpty(text);
        phasePill.SetActive(show);
        if (show) phasePillText.text = text;
    }

    private void RefreshDamageFlash()
    {
        float remaining = damageFlashUntil - Time.unscaledTime;
        float alpha = 0f;
        if (remaining > 0f)
            alpha = Mathf.Clamp01(remaining / RunRules.DamageFlashSeconds) * 0.55f;
        SetDamageEdgeAlpha(alpha);
    }

    private void SetDamageEdgeAlpha(float alpha)
    {
        if (damageEdges == null) return;
        for (int i = 0; i < damageEdges.Length; i++)
        {
            if (damageEdges[i] == null) continue;
            Color c = damageEdges[i].color;
            c.a = alpha;
            damageEdges[i].color = c;
        }
    }

    private void MaybePlayWaveHorn(GunsmithGameManager gm)
    {
        if (gm == null || gm.Phase != GamePhase.NightDefense)
        {
            lastHeardWave = 0;
            return;
        }
        NightWaveSpawner spawner = ResolveCached(ref cachedSpawner);
        if (spawner == null) return;
        int wave = spawner.CurrentWave;
        if (wave > 1 && wave != lastHeardWave)
            PlaceholderAudio.PlayNightHorn();
        lastHeardWave = wave;
    }

    private static T ResolveCached<T>(ref T cached) where T : Object
    {
        if (cached == null) cached = FindFirstObjectByType<T>();
        return cached;
    }

    private void BindPlayerHealth()
    {
        if (boundHealth != null) return;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        boundHealth = player.GetComponent<PlayerHealth>();
        if (boundHealth != null) boundHealth.Damaged += OnPlayerDamaged;
    }

    private void UnbindPlayerHealth()
    {
        if (boundHealth != null) boundHealth.Damaged -= OnPlayerDamaged;
        boundHealth = null;
    }

    private void OnPlayerDamaged()
    {
        damageFlashUntil = Time.unscaledTime + RunRules.DamageFlashSeconds;
    }

    private void SubscribeEnemyEvents()
    {
        if (subscribedEnemyEvents) return;
        EnemyHealth.Damaged += OnEnemyDamaged;
        EnemyHealth.Killed += OnEnemyKilled;
        subscribedEnemyEvents = true;
    }

    private void UnsubscribeEnemyEvents()
    {
        if (!subscribedEnemyEvents) return;
        EnemyHealth.Damaged -= OnEnemyDamaged;
        EnemyHealth.Killed -= OnEnemyKilled;
        subscribedEnemyEvents = false;
    }

    private void OnEnemyDamaged(EnemyHealth enemy, float damageDealt)
    {
        ShowHitmarker(false);
    }

    private void OnEnemyKilled(EnemyHealth enemy)
    {
        ShowHitmarker(true);
    }

    private static EnumsAmmoTypeForCost ToCostType(Enums.AmmoType ammoType)
    {
        if (ammoType == Enums.AmmoType.HP) return EnumsAmmoTypeForCost.HollowPoint;
        if (ammoType == Enums.AmmoType.AP) return EnumsAmmoTypeForCost.AP;
        if (ammoType == Enums.AmmoType.Incendiary) return EnumsAmmoTypeForCost.Incendiary;
        return EnumsAmmoTypeForCost.FMJ;
    }

    private static Color AmmoBadgeColor(EnumsAmmoTypeForCost ammoType)
    {
        switch (ammoType)
        {
            case EnumsAmmoTypeForCost.HollowPoint: return new Color(0.961f, 0.651f, 0.137f, 1f);
            case EnumsAmmoTypeForCost.AP: return AccentColor;
            case EnumsAmmoTypeForCost.Incendiary: return new Color(1f, 0.420f, 0.290f, 1f);
            default: return TextColor;
        }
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
