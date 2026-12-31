using System;
using System.IO;

public static class DemoCoreFoundationTests
{
    private static int failures;

    public static int Main()
    {
        TestMainCameraAndUniquePlayerTags();
        TestContinuousUiFireLock();
        TestYardPrepToStartNight();
        TestAutoSearCatalogInclusion();
        TestZombieRepathThrottling();
        TestDemoVsCampaignParity();
        TestPausePlacementAndWages();
        TestSourceAndProjectSettings();

        if (failures > 0)
        {
            Console.WriteLine("FAILED: " + failures + " assertion(s)");
            return 1;
        }

        Console.WriteLine("All demo core foundation logic tests passed.");
        return 0;
    }

    private static void TestMainCameraAndUniquePlayerTags()
    {
        AssertTrue(RunRules.CameraHasMainCameraTag("MainCamera"), "player camera uses MainCamera");
        AssertTrue(!RunRules.CameraHasMainCameraTag("Player"), "camera is not tagged Player");
        AssertTrue(RunRules.OnlyPlayerRootHasPlayerTag("Player", "MainCamera"), "only the player root is tagged Player");
        AssertTrue(!RunRules.OnlyPlayerRootHasPlayerTag("Player", "Player"), "duplicate Player tags are invalid");
        AssertTrue(RunRules.UniquePlayerTagCountIsValid(1), "exactly one Player tag is valid");
        AssertTrue(!RunRules.UniquePlayerTagCountIsValid(2), "two Player tags are ambiguous");
        AssertTrue(!RunRules.UniquePlayerTagCountIsValid(0), "missing Player tag is invalid");
    }

    private static void TestContinuousUiFireLock()
    {
        AssertTrue(RunRules.WeaponFireBlockedByUi(true), "open UI blocks weapon fire");
        AssertTrue(!RunRules.WeaponFireBlockedByUi(false), "closed UI allows weapon fire");

        bool uiOpen = true;
        int blockedFrames = 0;
        for (int frame = 0; frame < 12; frame++)
        {
            if (RunRules.WeaponFireBlockedByUi(uiOpen)) blockedFrames++;
        }
        AssertEqual(12, blockedFrames, "fire stays blocked for the entire time UI is open");

        uiOpen = false;
        AssertTrue(!RunRules.WeaponFireBlockedByUi(uiOpen), "fire resumes only after UI closes");
    }

    private static void TestYardPrepToStartNight()
    {
        AssertTrue(!RunRules.BackDoorStartsNight(), "Back Door no longer starts the night");
        AssertTrue(!RunRules.RackLocksOnBackDoor(GamePhase.AfterHours), "Back Door does not lock the rack");
        AssertTrue(RunRules.CanTravelThroughBackDoor(GamePhase.AfterHours), "After Hours can enter the yard");
        AssertTrue(RunRules.CanTravelThroughBackDoor(GamePhase.YardPrep), "Yard Prep can walk back to the shop");
        AssertTrue(!RunRules.CanTravelThroughBackDoor(GamePhase.DayShift), "Back Door stays locked during the day");
        AssertTrue(!RunRules.CanTravelThroughBackDoor(GamePhase.NightDefense), "Back Door stays locked at night");

        AssertEqual((int)GamePhase.YardPrep, (int)RunRules.PhaseAfterBackDoorTravel(GamePhase.AfterHours), "Back Door travel enters Yard Prep");
        AssertEqual((int)GamePhase.YardPrep, (int)RunRules.PhaseAfterBackDoorTravel(GamePhase.YardPrep), "returning through the door stays in Yard Prep");

        AssertTrue(RunRules.CanPlaceDefenses(GamePhase.YardPrep), "Yard Prep allows defense placement");
        AssertTrue(RunRules.CanPlaceDefenses(GamePhase.AfterHours), "After Hours still allows defense placement");
        AssertTrue(!RunRules.CanPlaceDefenses(GamePhase.NightDefense), "night defense does not use prep placement");

        AssertTrue(!RunRules.CanStartNight(GamePhase.YardPrep, 0), "Start Night requires at least one rack gun");
        AssertTrue(RunRules.CanStartNight(GamePhase.YardPrep, 1), "Start Night accepts a filled rack slot");
        AssertTrue(!RunRules.CanStartNight(GamePhase.AfterHours, 2), "Start Night bell refuses during After Hours");
        AssertTrue(!RunRules.CanStartNight(GamePhase.DayShift, 3), "Start Night is unavailable during Day Shift");
        AssertTrue(RunRules.RackLocksOnStartNight(GamePhase.YardPrep), "Start Night locks the 3-slot loadout");
        AssertTrue(!RunRules.RackLocksOnStartNight(GamePhase.AfterHours), "After Hours does not lock the rack");
        AssertEqual(1, RunRules.FirstOccupiedRackSlot(false, true, false), "Start Night equips the first occupied rack slot");
    }

    private static void TestAutoSearCatalogInclusion()
    {
        RunRules.IsDemoMode = true;
        RunRules.AllowAutoSearInDemo = true;
        AssertTrue(!RunRules.CatalogShouldIncludeAutoSear(true, 3), "demo AutoSear stays hidden before Day 4");
        AssertTrue(RunRules.CatalogShouldIncludeAutoSear(true, 4), "demo AutoSear appears on Day 4");
        AssertTrue(!RunRules.CatalogShouldIncludeAutoSear(false, 4), "missing AutoSear asset stays out of the shop");

        RunRules.AllowAutoSearInDemo = false;
        AssertTrue(!RunRules.CatalogShouldIncludeAutoSear(true, 4), "demo toggle can hide AutoSear");

        RunRules.IsDemoMode = false;
        AssertTrue(RunRules.CatalogShouldIncludeAutoSear(true, 1), "campaign still offers AutoSear when the demo toggle is off");
        RunRules.IsDemoMode = true;
        RunRules.AllowAutoSearInDemo = true;
    }

    private static void TestZombieRepathThrottling()
    {
        AssertTrue(RunRules.ShouldRefreshBarricadeScan(1.0f, -999f, 0.2f), "first barricade scan runs immediately");
        AssertTrue(!RunRules.ShouldRefreshBarricadeScan(1.05f, 1.0f, 0.2f), "scans wait for repathInterval");
        AssertTrue(RunRules.ShouldRefreshBarricadeScan(1.20f, 1.0f, 0.2f), "scans resume after repathInterval");
        AssertTrue(RunRules.ShouldRefreshBarricadeScan(1.01f, 1.0f, 0f), "zero interval always refreshes");
    }

    private static void TestDemoVsCampaignParity()
    {
        RunRules.IsDemoMode = true;
        AssertTrue(RunRules.IsDemoMode, "demo mode defaults on for this branch");
        AssertEqual(5, RunRules.TotalNights, "demo lasts 5 nights");
        AssertEqual(5, RunRules.ClampDay(9), "demo days clamp to night 5");
        AssertTrue(RunRules.IsVictoryNight(5), "surviving night 5 is demo victory");
        AssertTrue(!RunRules.IsVictoryNight(4), "night 4 is not demo victory");
        AssertTrue(RunRules.SketchyCustomerAppearsOnDay(3, false), "Day-3 Sketchy Customer window stays open");
        AssertTrue(!RunRules.SketchyCustomerAppearsOnDay(3, true), "Sketchy Customer appears only once");
        AssertTrue(!RunRules.SketchyCustomerAppearsOnDay(1, false), "Sketchy Customer does not appear on day 1");

        WaveSpawn[][] night1 = RunRules.DemoWavesForNight(1);
        AssertEqual(2, night1.Length, "Night 1 is two Shambler waves");
        AssertTrue(RunRules.WaveContainsKind(night1[0], ZombieKind.Shambler), "Night 1 is Shamblers");
        AssertTrue(!RunRules.WaveContainsKind(night1[0], ZombieKind.Sprinter), "Night 1 has no Sprinters");

        WaveSpawn[][] night2 = RunRules.DemoWavesForNight(2);
        AssertTrue(RunRules.WaveContainsKind(night2[0], ZombieKind.Shambler), "Night 2 keeps Shamblers");
        AssertTrue(RunRules.WaveContainsKind(night2[0], ZombieKind.Sprinter), "Night 2 adds Sprinters");
        AssertTrue(RunRules.ZombieMaxHealth(2, ZombieKind.Sprinter) < RunRules.ZombieMaxHealth(2, ZombieKind.Shambler), "Sprinters have lower HP");
        AssertTrue(RunRules.ZombieMoveSpeed(ZombieKind.Sprinter) > RunRules.ZombieMoveSpeed(ZombieKind.Shambler), "Sprinters are faster");

        WaveSpawn[][] night3 = RunRules.DemoWavesForNight(3);
        AssertTrue(RunRules.WaveContainsKind(night3[0], ZombieKind.Shambler) && RunRules.WaveContainsKind(night3[0], ZombieKind.Sprinter), "Night 3 mixes Shamblers and Sprinters");

        WaveSpawn[][] night4 = RunRules.DemoWavesForNight(4);
        AssertTrue(night4.Length >= 2 && RunRules.WaveContainsKind(night4[1], ZombieKind.Bruiser), "Night 4 introduces Armored Bruisers");
        AssertTrue(RunRules.ZombieArmorRating(4, ZombieKind.Bruiser) > 0f, "Bruisers are armored for AP / turret showcase");

        WaveSpawn[][] night5 = RunRules.DemoWavesForNight(5);
        AssertEqual(3, night5.Length, "Night 5 is a 3-wave demo finale");
        AssertTrue(RunRules.CountWaveZombies(night5) > RunRules.CountWaveZombies(night4), "finale is larger than night 4");
        AssertTrue(!RunRules.ShouldSpawnTankZombie(5, 8), "demo nights do not use campaign tanks");

        RunRules.IsDemoMode = false;
        AssertEqual(30, RunRules.TotalNights, "campaign lasts 30 nights");
        AssertEqual(30, RunRules.ClampDay(40), "campaign days clamp to night 30");
        AssertTrue(RunRules.IsVictoryNight(30), "campaign victory is night 30");
        AssertTrue(!RunRules.IsVictoryNight(5), "night 5 is not campaign victory");
        AssertEqual(6, RunRules.ZombiesForNight(1), "campaign night 1 keeps 4 + day * 2");
        AssertEqual(80, RunRules.ZombiesForNight(30), "campaign night 30 stays a massive horde");
        AssertTrue(RunRules.ShouldSpawnTankZombie(8, 8), "campaign tanks still start on night 8");
        AssertEqual(0.55f, RunRules.NightSpawnInterval(30), 0.001f, "campaign night 30 pacing is unchanged");
        AssertEqual(25f, RunRules.ZombieAttackDamage(30), 0.001f, "campaign night 30 damage cap is unchanged");
        AssertTrue(RunRules.SketchyCustomerAppearsOnDay(3, false), "campaign keeps the Day-3 Sketchy Customer");
        WaveSpawn[][] campaignNight5 = RunRules.CampaignWavesForNight(5);
        AssertEqual(1, campaignNight5.Length, "campaign nights stay a single spawn stream");
        AssertEqual(14, campaignNight5[0][0].count, "campaign night 5 keeps 4 + 5 * 2 zombies");

        RunRules.IsDemoMode = true;
    }

    private static void TestPausePlacementAndWages()
    {
        AssertEqual(0f, RunRules.PauseTimeScale(true), 0.001f, "pause sets timeScale to 0");
        AssertEqual(1f, RunRules.PauseTimeScale(false), 0.001f, "unpause restores timeScale to 1");

        AssertTrue(RunRules.WeaponFireBlockedByDefensePlacement(true, false), "placing defenses blocks gunfire");
        AssertTrue(RunRules.WeaponFireBlockedByDefensePlacement(false, true), "the click that exits placement does not fire");
        AssertTrue(!RunRules.WeaponFireBlockedByDefensePlacement(false, false), "gunfire resumes after placement ends and the mouse is released");

        AssertEqual(40, RunRules.HireDayCost(RunRules.EmployeeWagePerDay), "hire charges one day's wage");
        AssertEqual(0, RunRules.EmployeesOwedWages(1, 1), "an employee hired today is not charged a second wage");
        AssertEqual(2, RunRules.EmployeesOwedWages(3, 1), "only employees hired before today owe the morning wage");
        AssertEqual(0, RunRules.WageBill(RunRules.EmployeesOwedWages(1, 1), 40), "hire-day wage bill stays zero after the hire charge");
        AssertEqual(40, RunRules.WageBill(RunRules.EmployeesOwedWages(1, 0), 40), "the next morning charges the same employee once");
        AssertEqual(1, RunRules.AffordableEmployees(50, RunRules.EmployeesOwedWages(3, 0), 40), "partial-wage retention still uses Cash / wage");
        AssertEqual(0, RunRules.AffordableEmployees(30, RunRules.EmployeesOwedWages(3, 1), 40), "partial-wage retention still applies to employees owed wages");

        AssertEqual("Yard Prep", RunRules.DisplayPhaseName(GamePhase.YardPrep), "HUD prints Yard Prep instead of the raw enum");
        AssertEqual("AfterHours", RunRules.DisplayPhaseName(GamePhase.AfterHours), "other phases keep their existing labels");

        AssertTrue(RunRules.IsYardSideOfBackDoor(RunRules.StartNightBellWorldZ), "Start Night bell is on the yard side of the Back Door");
        AssertTrue(!RunRules.IsYardSideOfBackDoor(-3f), "shop-side positions are not treated as yard");
        AssertEqual(-6.4f, RunRules.StartNightBellWorldZ, 0.001f, "bell stays at the confirmed yard spawn");

        AssertTrue(!RunRules.CanStartNight(GamePhase.AfterHours, 1), "bell refuses in AfterHours");
        AssertTrue(RunRules.CanStartNight(GamePhase.YardPrep, 1), "bell works in YardPrep");

        AssertTrue(RunRules.PlayerIsInYard(-5f, -5f, -3f), "YardSpawn counts as being in the yard");
        AssertTrue(!RunRules.PlayerIsInYard(-3f, -5f, -3f), "InsideSpawn counts as being in the shop");
        AssertTrue(RunRules.ShouldMovePlayerToYardOnNightStart(false), "night start moves a shop player into the yard");
        AssertTrue(!RunRules.ShouldMovePlayerToYardOnNightStart(true), "night start leaves a yard player in place");

        bool placing = true;
        bool suppress = false;
        AssertTrue(RunRules.WeaponFireBlockedByDefensePlacement(placing, suppress), "placement mode blocks fire");
        GamePhase night = GamePhase.NightDefense;
        if (RunRules.ShouldClearPlacementMode(night))
        {
            placing = false;
            suppress = false;
        }
        AssertTrue(!placing, "starting the night clears placement mode");
        AssertTrue(!RunRules.WeaponFireBlockedByDefensePlacement(placing, suppress), "the player can fire after night start clears placement");
        AssertTrue(RunRules.ShouldClearPlacementMode(GamePhase.NightDefense), "night defense cannot keep placement mode on");
        AssertTrue(!RunRules.ShouldClearPlacementMode(GamePhase.YardPrep), "Yard Prep can keep placement mode on");
    }

    private static void TestSourceAndProjectSettings()
    {
        string root = FindRepoRoot();
        AssertTrue(root != null, "repo root found for source audit");
        if (root == null) return;

        string prefab = File.ReadAllText(Path.Combine(root, "Assets/Prefabs/Player Character.prefab"));
        AssertTrue(prefab.IndexOf("m_Name: Camera", StringComparison.Ordinal) >= 0, "player prefab still has the FPS camera");
        int cameraName = prefab.IndexOf("m_Name: Camera", StringComparison.Ordinal);
        int cameraTag = prefab.IndexOf("m_TagString:", cameraName, StringComparison.Ordinal);
        AssertTrue(cameraTag >= 0 && prefab.Substring(cameraTag, 40).IndexOf("MainCamera", StringComparison.Ordinal) >= 0, "player camera is tagged MainCamera");
        int rootName = prefab.IndexOf("m_Name: Player Character", StringComparison.Ordinal);
        int rootTag = prefab.IndexOf("m_TagString:", rootName, StringComparison.Ordinal);
        AssertTrue(rootTag >= 0 && prefab.Substring(rootTag, 40).IndexOf("Player", StringComparison.Ordinal) >= 0, "player root stays tagged Player");

        string shop = File.ReadAllText(Path.Combine(root, "Assets/weapon_shop.unity"));
        AssertTrue(shop.IndexOf("value: MainCamera", StringComparison.Ordinal) >= 0, "weapon_shop overrides the camera tag to MainCamera");
        AssertTrue(shop.IndexOf("value: Player", StringComparison.Ordinal) >= 0, "weapon_shop keeps the player root tagged Player");

        string bootstrap = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/ShopSceneBootstrap.cs"));
        AssertTrue(bootstrap.IndexOf("EnsurePlayerAndCameraTags", StringComparison.Ordinal) >= 0, "bootstrap verifies camera and player tags at runtime");
        AssertTrue(bootstrap.IndexOf("StartNightBell", StringComparison.Ordinal) >= 0, "bootstrap creates the Start Night bell");
        AssertTrue(bootstrap.IndexOf("StartNightBellWorldZ", StringComparison.Ordinal) >= 0, "bell spawn uses the confirmed yard-side Z");
        AssertTrue(bootstrap.IndexOf("Time.timeScale = 1f", StringComparison.Ordinal) >= 0, "scene bootstrap restores timeScale on load");

        string attack = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Weapons/Attack.cs"));
        AssertTrue(attack.IndexOf("ShopHud.IsUiOpen", StringComparison.Ordinal) >= 0, "Attack checks IsUiOpen every frame");

        string hud = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/ShopHud.cs"));
        AssertTrue(hud.IndexOf("public static bool IsUiOpen", StringComparison.Ordinal) >= 0, "ShopHud exposes IsUiOpen");
        AssertTrue(hud.IndexOf("ShowPauseMenu", StringComparison.Ordinal) >= 0, "pause menu participates in the UI fire-lock");
        AssertTrue(hud.IndexOf("Time.timeScale = RunRules.PauseTimeScale(true)", StringComparison.Ordinal) >= 0, "pause sets timeScale to 0");
        AssertTrue(hud.IndexOf("RestoreRunningTimeScale", StringComparison.Ordinal) >= 0, "unpause and end-screen hide restore timeScale");
        AssertTrue(hud.IndexOf("Time.unscaledTime", StringComparison.Ordinal) >= 0, "pause-safe HUD timers use unscaled time");
        AssertTrue(hud.IndexOf("DisplayPhaseName", StringComparison.Ordinal) >= 0, "HUD uses the Yard Prep display name");

        string placer = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/DefensePlacer.cs"));
        AssertTrue(placer.IndexOf("SuppressFireUntilMouseUp", StringComparison.Ordinal) >= 0, "exiting placement suppresses the leftover click");
        AssertTrue(placer.IndexOf("ClearPlacementMode", StringComparison.Ordinal) >= 0, "placement mode can be cleared explicitly");
        AssertTrue(placer.IndexOf("placing = false", StringComparison.Ordinal) >= 0, "leaving a placeable phase turns placement off");
        AssertTrue(attack.IndexOf("WeaponFireBlockedByDefensePlacement", StringComparison.Ordinal) >= 0, "Attack blocks fire while placing defenses");

        string gm = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/GunsmithGameManager.cs"));
        AssertTrue(gm.IndexOf("HiredToday", StringComparison.Ordinal) >= 0, "hires made today are tracked");
        AssertTrue(gm.IndexOf("EmployeesOwedWages", StringComparison.Ordinal) >= 0, "morning wages skip employees already paid on hire");
        AssertTrue(gm.IndexOf("Time.timeScale = 1f", StringComparison.Ordinal) >= 0, "scene load, restart, and rewind restore timeScale");
        AssertTrue(gm.IndexOf("EnsurePlayerInYardForNight", StringComparison.Ordinal) >= 0, "night start moves the player into the yard");
        AssertTrue(gm.IndexOf("Reset HiredToday before PayEmployeeWages on purpose", StringComparison.Ordinal) >= 0, "HiredToday reset order is documented");

        string snap = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/RunSnapshot.cs"));
        AssertTrue(snap.IndexOf("hiredToday", StringComparison.Ordinal) >= 0, "HiredToday is captured in the run snapshot");

        string door = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Shop/BackDoor.cs"));
        AssertTrue(door.IndexOf("TryBeginNight", StringComparison.Ordinal) < 0, "Back Door no longer starts the night");
        AssertTrue(door.IndexOf("TryEnterYardPrep", StringComparison.Ordinal) >= 0, "Back Door enters Yard Prep");

        string bell = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Shop/StartNightBell.cs"));
        AssertTrue(bell.IndexOf("TryBeginNight", StringComparison.Ordinal) >= 0, "Start Night bell begins the wave");
        AssertTrue(bell.IndexOf("EnsurePlayerInYardForNight", StringComparison.Ordinal) >= 0, "bell start moves the player to the yard");
        AssertTrue(bell.IndexOf("ClearPlacementMode", StringComparison.Ordinal) >= 0, "bell start clears defense placement mode");
        AssertTrue(File.Exists(Path.Combine(root, "Assets/Scripts/Shop/StartNightBell.cs.meta")), "Start Night bell has a meta file");

        string pc = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/ComputerTerminalUI.cs"));
        AssertTrue(pc.IndexOf("CatalogShouldIncludeAutoSear", StringComparison.Ordinal) >= 0, "PC catalog can include AutoSear");
        AssertTrue(pc.IndexOf("Buy Ammo Press $", StringComparison.Ordinal) >= 0, "Buy Ammo Press shows a price");
        AssertTrue(pc.IndexOf("Hire Employee $", StringComparison.Ordinal) >= 0, "Hire Employee shows a price");

        string zombie = File.ReadAllText(Path.Combine(root, "Assets/Scripts/EnemyAI/ZombieAI.cs"));
        AssertTrue(zombie.IndexOf("RefreshBlockingBarricade", StringComparison.Ordinal) >= 0, "barricade detection is throttled");
        AssertTrue(zombie.IndexOf("repathInterval", StringComparison.Ordinal) >= 0, "throttle uses repathInterval");

        string project = File.ReadAllText(Path.Combine(root, "ProjectSettings/ProjectSettings.asset"));
        AssertTrue(project.IndexOf("companyName: Clanker Studios", StringComparison.Ordinal) >= 0, "company is Clanker Studios");
        AssertTrue(project.IndexOf("productName: Gunsmith Simulator", StringComparison.Ordinal) >= 0, "product is Gunsmith Simulator");
        AssertTrue(project.IndexOf("DefaultCompany", StringComparison.Ordinal) < 0, "DefaultCompany leftover is gone");
        AssertTrue(project.IndexOf("Hell Razer", StringComparison.Ordinal) < 0, "Hell Razer leftover is gone from ProjectSettings");

        string build = File.ReadAllText(Path.Combine(root, "ProjectSettings/EditorBuildSettings.asset"));
        AssertTrue(build.IndexOf("weapon_shop.unity", StringComparison.Ordinal) >= 0, "weapon_shop remains in the demo build");
        AssertTrue(build.IndexOf("hell_razer.unity", StringComparison.Ordinal) < 0, "hell_razer is removed from the demo build");

        string builder = File.ReadAllText(Path.Combine(root, "Assets/Editor/BuildWindowsDemo.cs"));
        AssertTrue(builder.IndexOf("Clanker Studios/Build Windows 5-Night Demo", StringComparison.Ordinal) >= 0, "Windows demo menu item exists");
        AssertTrue(builder.IndexOf("BuildFromCommandLine", StringComparison.Ordinal) >= 0, "CLI build entry point exists");
        AssertTrue(File.Exists(Path.Combine(root, "Assets/Editor/BuildWindowsDemo.cs.meta")), "build script has a meta file");
        AssertTrue(File.Exists(Path.Combine(root, "Assets/Editor.meta")), "Editor folder has a meta file");

        string lighting = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/CampaignBalance.cs"));
        AssertTrue(lighting.IndexOf("DaySunColor = new Color(0.78f, 0.88f, 1f, 1f)", StringComparison.Ordinal) >= 0, "day sun stays bluish-white");
        AssertTrue(RunRules.LightingIsBluishWhite(0.78f, 0.88f, 1f), "lighting helper still requires bluish-white");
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
