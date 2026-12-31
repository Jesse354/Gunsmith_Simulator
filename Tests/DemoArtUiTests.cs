using System;
using System.IO;

public static class DemoArtUiTests
{
    private static int failures;

    public static int Main()
    {
        TestEscapePriority();
        TestTimeScaleRestore();
        TestPhasePillText();
        TestCrosshairHiddenWhileUiOpen();
        TestPlayStartsFreshRunAndGatesProgression();
        TestSourceCatches();

        if (failures > 0)
        {
            Console.WriteLine("FAILED: " + failures + " assertion(s)");
            return 1;
        }

        Console.WriteLine("All demo art/UI logic tests passed.");
        return 0;
    }

    private static void TestEscapePriority()
    {
        AssertEqual((int)EscapeMenuAction.None, (int)RunRules.ResolveEscape(false, false, false, true), "main menu ignores Escape pause");
        AssertEqual((int)EscapeMenuAction.ClosePause, (int)RunRules.ResolveEscape(true, true, false, false), "visible pause closes before station UI");
        AssertEqual((int)EscapeMenuAction.ClosePause, (int)RunRules.ResolveEscape(true, false, false, false), "Escape closes pause first");
        AssertEqual((int)EscapeMenuAction.CloseStationUi, (int)RunRules.ResolveEscape(false, true, false, false), "Escape closes station UI when pause is hidden");
        AssertEqual((int)EscapeMenuAction.OpenPause, (int)RunRules.ResolveEscape(false, false, false, false), "Escape opens pause during a live run");
        AssertEqual((int)EscapeMenuAction.None, (int)RunRules.ResolveEscape(false, false, true, false), "Victory/Defeat do not open pause");
    }

    private static void TestTimeScaleRestore()
    {
        AssertEqual(1f, RunRules.TimeScaleAfterRestartOrMainMenu(), 0.001f, "Restart/Main Menu restore timeScale to 1");
        AssertEqual(1f, RunRules.PauseTimeScale(false), 0.001f, "running timeScale stays 1");
        AssertEqual(0f, RunRules.PauseTimeScale(true), 0.001f, "menus keep timeScale at 0");

        RunRules.MarkPlaySessionStarted();
        AssertTrue(!RunRules.ShouldShowMainMenuOnLaunch(), "Restart Demo skips the launch menu");
        RunRules.MarkReturnToMainMenu();
        AssertTrue(RunRules.ShouldShowMainMenuOnLaunch(), "Main Menu returns to the launch screen");
        RunRules.SessionHasStartedPlay = false;
        RunRules.PendingShowMainMenu = false;
        AssertTrue(RunRules.ShouldShowMainMenuOnLaunch(), "fresh launch shows the main menu");
    }

    private static void TestPhasePillText()
    {
        AssertEqual(RunRules.YardPrepPhasePill, RunRules.PhasePillText(GamePhase.YardPrep, 1, 5, 0, 2, 0), "Yard Prep pill uses the placement/bell copy");
        AssertEqual("Night 1/5 · Wave 1/2 · Zombies Left: 5", RunRules.PhasePillText(GamePhase.NightDefense, 1, 5, 1, 2, 5), "Night Defense pill prints wave and remaining zombies");
        AssertEqual("Night 4/5 · Wave 2/3 · Zombies Left: 0", RunRules.PhasePillText(GamePhase.NightDefense, 4, 5, 2, 3, 0), "later waves keep the same pill format");
        AssertEqual("", RunRules.PhasePillText(GamePhase.NightDefense, 1, 5, 0, 2, 0), "wave pill hides when CurrentWave is 0");
        AssertEqual("", RunRules.PhasePillText(GamePhase.DayShift, 1, 5, 1, 2, 5), "day shift hides the combat phase pill");
        AssertEqual("Start Night Bell", RunRules.StartNightBellLabel, "bell label stays exact");
        AssertTrue(RunRules.ControlsPanelText.IndexOf("WASD — Move", StringComparison.Ordinal) >= 0, "controls list movement");
        AssertTrue(RunRules.ControlsPanelText.IndexOf("Q / Z or Scroll — Rotate defense (Yard Prep)", StringComparison.Ordinal) >= 0, "controls list defense rotate");
    }

    private static void TestCrosshairHiddenWhileUiOpen()
    {
        AssertTrue(!RunRules.CrosshairVisible(true, true), "crosshair hides while UI is open");
        AssertTrue(RunRules.CrosshairVisible(false, true), "crosshair shows in a combat-capable state");
        AssertTrue(!RunRules.CrosshairVisible(false, false), "crosshair hides when not combat-capable");
        AssertTrue(!RunRules.CombatHudCapable(true, false, true), "menus keep combat HUD inactive");
        AssertTrue(RunRules.CombatHudCapable(true, false, false), "equipped gun with closed UI is combat-capable");
        AssertTrue(!RunRules.CombatHudCapable(false, false, false), "unarmed is not combat-capable");
        AssertTrue(RunRules.StationLabelVisible(9.5f), "station labels stay visible inside 10m");
        AssertTrue(!RunRules.StationLabelVisible(10.1f), "station labels hide beyond 10m");
        AssertEqual("HP 80 / 1000", RunRules.HpLabel(80, 1000), "HP label reads the actual max");
        AssertEqual("Slot 2 · Starter Pistol", RunRules.WeaponCardSlotLine(2, "Starter Pistol"), "weapon card prints slot and name");
        AssertEqual("FMJ", RunRules.AmmoBadgeLabel(EnumsAmmoTypeForCost.FMJ), "FMJ badge");
        AssertEqual("HP", RunRules.AmmoBadgeLabel(EnumsAmmoTypeForCost.HollowPoint), "HP badge");
        AssertEqual("AP", RunRules.AmmoBadgeLabel(EnumsAmmoTypeForCost.AP), "AP badge");
        AssertEqual("INC", RunRules.AmmoBadgeLabel(EnumsAmmoTypeForCost.Incendiary), "INC badge");
    }

    private static void TestPlayStartsFreshRunAndGatesProgression()
    {
        RunRules.SessionHasStartedPlay = false;
        RunRules.PendingShowMainMenu = false;
        AssertTrue(RunRules.MainMenuHoldsGameplay(), "launch main menu holds gameplay");
        AssertTrue(!RunRules.CustomerDirectorMayProgress(RunRules.MainMenuHoldsGameplay()), "customers stay gated behind the main menu");
        AssertTrue(!RunRules.DayNightProgressionAllowed(RunRules.MainMenuHoldsGameplay()), "day/night progression stays gated behind the main menu");

        RunRules.IsDemoMode = true;
        RunRules.MarkPlaySessionStarted();
        AssertTrue(!RunRules.MainMenuHoldsGameplay(), "Play releases the main-menu hold");
        AssertTrue(RunRules.CustomerDirectorMayProgress(RunRules.MainMenuHoldsGameplay()), "customers may start after Play");
        AssertTrue(RunRules.DayNightProgressionAllowed(RunRules.MainMenuHoldsGameplay()), "day/night progression may start after Play");
        AssertTrue(RunRules.IsDemoMode, "Play keeps demo rules applied");

        RunRules.MarkReturnToMainMenu();
        AssertTrue(RunRules.MainMenuHoldsGameplay(), "returning to the main menu holds gameplay again");
        RunRules.SessionHasStartedPlay = false;
        RunRules.PendingShowMainMenu = false;
    }

    private static void TestSourceCatches()
    {
        string root = FindRepoRoot();
        AssertTrue(root != null, "repo root found for source audit");
        if (root == null) return;

        string hud = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/ShopHud.cs"));
        AssertTrue(hud.IndexOf("Play 5-Night Demo", StringComparison.Ordinal) >= 0, "main menu has Play 5-Night Demo");
        AssertTrue(hud.IndexOf("GUNSMITH SIMULATOR", StringComparison.Ordinal) >= 0, "main menu title is GUNSMITH SIMULATOR");
        AssertTrue(hud.IndexOf("Clanker Studios", StringComparison.Ordinal) >= 0, "main menu eyebrow is Clanker Studios");
        AssertTrue(hud.IndexOf("Restart Demo", StringComparison.Ordinal) >= 0, "pause menu has Restart Demo");
        AssertTrue(hud.IndexOf("Main Menu", StringComparison.Ordinal) >= 0, "pause menu has Main Menu");
        AssertTrue(hud.IndexOf("Audio On/Off", StringComparison.Ordinal) >= 0, "pause menu has Audio On/Off");
        AssertTrue(hud.IndexOf("spawner.CurrentWave", StringComparison.Ordinal) >= 0, "HUD reads NightWaveSpawner.CurrentWave");
        AssertTrue(hud.IndexOf("spawner.WaveCount", StringComparison.Ordinal) >= 0, "HUD reads NightWaveSpawner.WaveCount");
        AssertTrue(hud.IndexOf("spawner.ZombiesAlive", StringComparison.Ordinal) >= 0, "HUD reads NightWaveSpawner.ZombiesAlive");
        AssertTrue(hud.IndexOf("EnemyHealth.Damaged +=", StringComparison.Ordinal) >= 0, "HUD subscribes to EnemyHealth.Damaged");
        AssertTrue(hud.IndexOf("EnemyHealth.Killed +=", StringComparison.Ordinal) >= 0, "HUD subscribes to EnemyHealth.Killed");
        AssertTrue(hud.IndexOf("EnemyHealth.Damaged -=", StringComparison.Ordinal) >= 0, "HUD unsubscribes EnemyHealth.Damaged");
        AssertTrue(hud.IndexOf("OnDisable", StringComparison.Ordinal) >= 0, "HUD unsubscribes on disable");
        AssertTrue(hud.IndexOf("waveNumber <= 0", StringComparison.Ordinal) >= 0, "wave pill hides when CurrentWave is 0");
        AssertTrue(hud.IndexOf("IsUiOpen", StringComparison.Ordinal) >= 0, "crosshair respects IsUiOpen");
        AssertTrue(hud.IndexOf("hitmarkerPulse++", StringComparison.Ordinal) >= 0, "every hit retriggers the hitmarker");
        AssertTrue(hud.IndexOf("stats.finalDamage", StringComparison.Ordinal) >= 0, "weapon card reads already-scaled finalDamage");
        AssertTrue(hud.IndexOf("ApplyDemoPlayerWeaponDamage", StringComparison.Ordinal) < 0, "HUD does not apply demo damage scaling");
        AssertTrue(hud.IndexOf("DemoPlayerWeaponDamageMultiplier", StringComparison.Ordinal) < 0, "HUD does not multiply damage a second time");

        string spawner = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/NightWaveSpawner.cs"));
        AssertTrue(spawner.IndexOf("public int CurrentWave", StringComparison.Ordinal) >= 0, "integrator CurrentWave accessor remains");
        AssertTrue(spawner.IndexOf("public int WaveCount", StringComparison.Ordinal) >= 0, "integrator WaveCount accessor remains");
        AssertTrue(spawner.IndexOf("public int ZombiesAlive", StringComparison.Ordinal) >= 0, "integrator ZombiesAlive accessor remains");
        AssertTrue(spawner.IndexOf("CurrentWaveDefinition()", StringComparison.Ordinal) >= 0, "private wave helper stays CurrentWaveDefinition");

        string enemy = File.ReadAllText(Path.Combine(root, "Assets/Scripts/EnemyAI/EnemyHealth.cs"));
        AssertTrue(enemy.IndexOf("static event System.Action<EnemyHealth, float> Damaged", StringComparison.Ordinal) >= 0, "Damaged keeps the integrator signature");
        AssertTrue(enemy.IndexOf("static event System.Action<EnemyHealth> Killed", StringComparison.Ordinal) >= 0, "Killed keeps the integrator signature");

        string audio = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/PlaceholderAudio.cs"));
        AssertTrue(audio.IndexOf("AudioClip.Create", StringComparison.Ordinal) >= 0, "placeholder SFX are generated at runtime");
        AssertTrue(File.Exists(Path.Combine(root, "Assets/Scripts/UI/PlaceholderAudio.cs.meta")), "PlaceholderAudio has a meta file");
        AssertTrue(File.Exists(Path.Combine(root, "Assets/Scripts/UI/WorldStationLabels.cs.meta")), "WorldStationLabels has a meta file");
        AssertTrue(File.Exists(Path.Combine(root, "Assets/Scripts/Core/YardReadability.cs.meta")), "YardReadability has a meta file");
        AssertTrue(File.Exists(Path.Combine(root, "Assets/Scripts/Weapons/CombatViewmodel.cs.meta")), "CombatViewmodel has a meta file");

        string labels = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/WorldStationLabels.cs"));
        AssertTrue(labels.IndexOf("StartNightBellLabel", StringComparison.Ordinal) >= 0, "bell world label uses the exact Start Night Bell name");
        AssertTrue(labels.IndexOf("Customer Counter", StringComparison.Ordinal) >= 0, "customer counter is labeled");
        AssertTrue(labels.IndexOf("Office PC", StringComparison.Ordinal) >= 0, "office PC is labeled");
        AssertTrue(labels.IndexOf("Weapons Bench", StringComparison.Ordinal) >= 0, "weapons bench is labeled");
        AssertTrue(labels.IndexOf("Research Station", StringComparison.Ordinal) >= 0, "research station is labeled");
        AssertTrue(labels.IndexOf("Ammo Press", StringComparison.Ordinal) >= 0, "ammo presses are labeled");
        AssertTrue(labels.IndexOf("Gun Rack", StringComparison.Ordinal) >= 0, "gun rack is labeled");
        AssertTrue(labels.IndexOf("Back Door", StringComparison.Ordinal) >= 0, "back door is labeled");

        string yard = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/YardReadability.cs"));
        AssertTrue(yard.IndexOf("YardFencePost", StringComparison.Ordinal) >= 0, "yard fence posts exist");
        AssertTrue(yard.IndexOf("YardCoverBlock", StringComparison.Ordinal) >= 0, "yard cover blocks exist");
        AssertTrue(yard.IndexOf("ShopBreachZoneStrip", StringComparison.Ordinal) >= 0, "breach line strip exists");
        AssertTrue(yard.IndexOf("DestroyPropCollider", StringComparison.Ordinal) >= 0, "yard props destroy colliders before the nav bake");
        AssertTrue(yard.IndexOf("DestroyImmediate", StringComparison.Ordinal) >= 0, "yard prop colliders are destroyed immediately");
        AssertTrue(CountOccurrences(yard, "DestroyPropCollider(") >= 3, "posts, cover, and the breach strip all drop colliders");
        AssertTrue(yard.IndexOf("GetComponent<Collider>()", StringComparison.Ordinal) >= 0, "yard readability looks up colliders to remove them");

        string customers = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Shop/CustomerDirector.cs"));
        AssertTrue(customers.IndexOf("CustomerDirectorMayProgress", StringComparison.Ordinal) >= 0, "CustomerDirector is gated until the main menu closes");
        string gm = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/GunsmithGameManager.cs"));
        AssertTrue(gm.IndexOf("MainMenuHoldsGameplay", StringComparison.Ordinal) >= 0, "the run does not start behind the main menu");
        AssertTrue(hud.IndexOf("gm.StartNewRun()", StringComparison.Ordinal) >= 0, "Play starts a fresh run");

        string viewmodel = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Weapons/CombatViewmodel.cs"));
        AssertTrue(viewmodel.IndexOf("MaterialPropertyBlock", StringComparison.Ordinal) >= 0, "hit flash uses a shared property block");
        AssertTrue(viewmodel.IndexOf("renderer.material", StringComparison.Ordinal) < 0, "hit flash does not instance renderer materials");
        AssertTrue(viewmodel.IndexOf("GetCachedRenderers", StringComparison.Ordinal) >= 0, "hit flash caches enemy renderers");
        AssertTrue(viewmodel.IndexOf("enemyRenderers.Remove(enemy)", StringComparison.Ordinal) >= 0, "killed enemies drop out of the renderer cache");
        AssertTrue(viewmodel.IndexOf("ClearRendererCache", StringComparison.Ordinal) >= 0, "renderer cache clears on disable/destroy");
        AssertTrue(viewmodel.IndexOf("ViewmodelLayer = 8", StringComparison.Ordinal) >= 0, "viewmodel uses named layer 8");

        string tags = File.ReadAllText(Path.Combine(root, "ProjectSettings/TagManager.asset"));
        AssertTrue(tags.IndexOf("Viewmodel", StringComparison.Ordinal) >= 0, "TagManager names the Viewmodel layer");

        string bootstrap = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/ShopSceneBootstrap.cs"));
        AssertTrue(bootstrap.IndexOf("YardReadability.Ensure", StringComparison.Ordinal) >= 0, "bootstrap builds yard readability before nav bake");
        AssertTrue(bootstrap.IndexOf("EnsurePresentation", StringComparison.Ordinal) >= 0, "bootstrap creates the art/UI presentation layer");

        string build = File.ReadAllText(Path.Combine(root, "ProjectSettings/EditorBuildSettings.asset"));
        AssertTrue(build.IndexOf("hell_razer.unity", StringComparison.Ordinal) < 0, "hell_razer stays out of the demo build");
    }

    private static string FindRepoRoot()
    {
        string dir = Directory.GetCurrentDirectory();
        for (int i = 0; i < 6; i++)
        {
            if (File.Exists(Path.Combine(dir, "Assets/Scripts/Core/RunRules.cs"))) return dir;
            dir = Path.GetFullPath(Path.Combine(dir, ".."));
        }
        return null;
    }

    private static int CountOccurrences(string text, string token)
    {
        int count = 0;
        int index = 0;
        while (true)
        {
            index = text.IndexOf(token, index, StringComparison.Ordinal);
            if (index < 0) return count;
            count++;
            index += token.Length;
        }
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (condition) return;
        failures++;
        Console.WriteLine("ASSERT TRUE failed: " + message);
    }

    private static void AssertEqual(int expected, int actual, string message)
    {
        if (expected == actual) return;
        failures++;
        Console.WriteLine("ASSERT EQUAL failed: " + message + " expected " + expected + " got " + actual);
    }

    private static void AssertEqual(string expected, string actual, string message)
    {
        if (expected == actual) return;
        failures++;
        Console.WriteLine("ASSERT EQUAL failed: " + message + " expected " + expected + " got " + actual);
    }

    private static void AssertEqual(float expected, float actual, float epsilon, string message)
    {
        if (Math.Abs(expected - actual) <= epsilon) return;
        failures++;
        Console.WriteLine("ASSERT EQUAL failed: " + message + " expected " + expected + " got " + actual);
    }
}
