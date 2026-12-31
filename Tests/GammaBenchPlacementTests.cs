using System;
using System.IO;

public static class GammaBenchPlacementTests
{
    private static int failures;

    public static int Main()
    {
        TestJobFlowRules();
        TestSourceCatches();

        if (failures > 0)
        {
            Console.WriteLine("FAILED: " + failures + " assertion(s)");
            return 1;
        }

        Console.WriteLine("All gamma bench placement source tests passed.");
        return 0;
    }

    private static void TestJobFlowRules()
    {
        AssertTrue(RunRules.CustomerOrderUsesBench(CustomerOrderType.Repair), "repair orders go to the bench");
        AssertTrue(RunRules.CustomerOrderUsesBench(CustomerOrderType.SwapParts), "swap orders go to the bench");
        AssertTrue(!RunRules.CustomerOrderUsesBench(CustomerOrderType.BuyParts), "part sales stay instant at the counter");
        AssertTrue(!RunRules.CustomerOrderUsesBench(CustomerOrderType.SketchyHelp), "sketchy help does not use the bench");
        AssertTrue(RunRules.CanAcceptBenchJob(false), "a free bench can accept a job");
        AssertTrue(!RunRules.CanAcceptBenchJob(true), "a busy bench blocks a second accept");
        AssertEqual(15f, RunRules.DefenseKeyRotateDegrees, 0.001f, "Q/Z rotate the preview 15 degrees");
        AssertEqual(12f, RunRules.DefensePlaceRange, 0.001f, "placement preview uses the existing 12m range");
        AssertTrue(RunRules.ControlsPanelText.IndexOf("Q / Z or Scroll — Rotate defense (Yard Prep)", StringComparison.Ordinal) >= 0, "Epsilon controls copy still lists Q/Z/scroll rotate");

        RunRules.SessionHasStartedPlay = false;
        RunRules.PendingShowMainMenu = false;
        AssertTrue(RunRules.MainMenuHoldsGameplay(), "launch menu holds gameplay");
        AssertTrue(!RunRules.BenchJobActionsAllowed(RunRules.MainMenuHoldsGameplay()), "Accept/Complete stay blocked while the main menu holds");
        AssertTrue(!RunRules.DefensePlacementInputAllowed(RunRules.MainMenuHoldsGameplay()), "placement stays blocked while the main menu holds");
        RunRules.MarkPlaySessionStarted();
        AssertTrue(RunRules.BenchJobActionsAllowed(RunRules.MainMenuHoldsGameplay()), "Play releases bench job actions");
        AssertTrue(RunRules.DefensePlacementInputAllowed(RunRules.MainMenuHoldsGameplay()), "Play releases placement input");
        RunRules.SessionHasStartedPlay = false;
        RunRules.PendingShowMainMenu = false;

        AssertEqual(0, RunRules.DefensePreviewLayer, "preview uses the default camera layer");
        AssertTrue(RunRules.DefensePreviewLayer != RunRules.ViewmodelLayer, "preview is not on the Viewmodel layer");
    }

    private static void TestSourceCatches()
    {
        string root = FindRepoRoot();
        AssertTrue(root != null, "repo root found for source audit");
        if (root == null) return;

        string orderUi = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/CustomerOrderUI.cs"));
        AssertTrue(orderUi.IndexOf("Accept Job", StringComparison.Ordinal) >= 0, "repair/swap orders can be accepted");
        AssertTrue(orderUi.IndexOf("Fulfill Order", StringComparison.Ordinal) >= 0, "part sales stay instant at the counter");
        AssertTrue(orderUi.IndexOf("Decline / Turn Away", StringComparison.Ordinal) >= 0, "customers can still be turned away");
        AssertTrue(orderUi.IndexOf("TryAcceptCustomerOrder", StringComparison.Ordinal) >= 0, "accepting a job sets the bench order");

        string bench = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Shop/WeaponsBench.cs"));
        AssertTrue(bench.IndexOf("public ShopOrder ActiveOrder", StringComparison.Ordinal) >= 0, "bench tracks the accepted job");
        AssertTrue(bench.IndexOf("FulfillCustomerOrder", StringComparison.Ordinal) >= 0, "bench still fulfills customer orders");

        string benchUi = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/WeaponsBenchUI.cs"));
        AssertTrue(benchUi.IndexOf("Complete Job", StringComparison.Ordinal) >= 0, "bench UI can complete an accepted job");
        AssertTrue(benchUi.IndexOf("CompleteCurrentOrder", StringComparison.Ordinal) >= 0, "completing a job uses the director flow");
        AssertTrue(benchUi.IndexOf("Need the blueprint and a stock part.", StringComparison.Ordinal) >= 0, "missing blueprint or stock keeps the job open");

        string director = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Shop/CustomerDirector.cs"));
        AssertTrue(director.IndexOf("OrderPoolIncludesPart", StringComparison.Ordinal) >= 0, "demo starter order pool stays in place");
        AssertTrue(director.IndexOf("AbandonAcceptedJobAtClose", StringComparison.Ordinal) >= 0, "an unfinished accepted job is declined at day close");
        AssertTrue(director.IndexOf("DeclineCurrentOrder", StringComparison.Ordinal) >= 0, "day-close abandon uses the existing decline path");
        AssertTrue(director.IndexOf("CustomerDirectorMayProgress", StringComparison.Ordinal) >= 0, "CustomerDirector menu gate is preserved");

        string placer = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/DefensePlacer.cs"));
        AssertTrue(placer.IndexOf("Physics.CheckBox", StringComparison.Ordinal) >= 0, "placement preview uses CheckBox overlap");
        AssertTrue(placer.IndexOf("KeyCode.Q", StringComparison.Ordinal) >= 0, "Q rotates the preview");
        AssertTrue(placer.IndexOf("KeyCode.Z", StringComparison.Ordinal) >= 0, "Z rotates the preview");
        AssertTrue(placer.IndexOf("Mouse ScrollWheel", StringComparison.Ordinal) >= 0, "scroll rotates the preview");
        AssertTrue(placer.IndexOf("KeyCode.R", StringComparison.Ordinal) < 0, "R stays unbound for reload");
        AssertTrue(placer.IndexOf("KeyCode.E", StringComparison.Ordinal) < 0, "E stays unbound for station use");
        AssertTrue(placer.IndexOf("SpawnDefense(selected, point, yaw, null)", StringComparison.Ordinal) >= 0, "placement passes yaw through to spawn");
        AssertTrue(placer.IndexOf("ClearPlacementMode", StringComparison.Ordinal) >= 0, "clearing placement still exists");
        AssertTrue(placer.IndexOf("DestroyPreview", StringComparison.Ordinal) >= 0, "preview objects are destroyed when placement ends");
        AssertTrue(placer.IndexOf("DefensePreviewLayer", StringComparison.Ordinal) >= 0, "preview is assigned a camera-visible layer");
        AssertTrue(placer.IndexOf("ViewmodelLayer", StringComparison.Ordinal) < 0, "preview is not placed on the Viewmodel layer");
        AssertTrue(placer.IndexOf("DefensePlacementInputAllowed", StringComparison.Ordinal) >= 0, "placement respects the main-menu hold");
        AssertTrue(orderUi.IndexOf("BenchJobActionsAllowed", StringComparison.Ordinal) >= 0, "Accept Job respects the main-menu hold");
        AssertTrue(benchUi.IndexOf("BenchJobActionsAllowed", StringComparison.Ordinal) >= 0, "Complete Job respects the main-menu hold");

        string bell = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Shop/StartNightBell.cs"));
        AssertTrue(bell.IndexOf("Head out the Back Door to start Yard Prep.", StringComparison.Ordinal) >= 0, "demo-tuning bell prompt is preserved");
        AssertTrue(bell.IndexOf("ClearPlacementMode", StringComparison.Ordinal) >= 0, "bell start still clears placement mode");
        AssertTrue(bell.IndexOf("PlayNightHorn", StringComparison.Ordinal) >= 0, "Epsilon night horn stays on the bell");

        string hud = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/ShopHud.cs"));
        AssertTrue(hud.IndexOf("Play 5-Night Demo", StringComparison.Ordinal) >= 0, "Epsilon main menu copy is preserved");
        AssertTrue(hud.IndexOf("spawner.CurrentWave", StringComparison.Ordinal) >= 0, "HUD still reads CurrentWave");

        string bootstrap = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/ShopSceneBootstrap.cs"));
        AssertTrue(bootstrap.IndexOf("EnsurePresentation", StringComparison.Ordinal) >= 0, "Epsilon presentation bootstrap is preserved");
        AssertTrue(bootstrap.IndexOf("YardReadability.Ensure", StringComparison.Ordinal) >= 0, "yard readability bootstrap is preserved");

        AssertTrue(benchUi.IndexOf("UiFactory.CreateText", StringComparison.Ordinal) >= 0, "bench banner uses UiFactory styling");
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

    private static void AssertEqual(float expected, float actual, float epsilon, string message)
    {
        if (Math.Abs(expected - actual) <= epsilon) return;
        failures++;
        Console.WriteLine("ASSERT EQUAL failed: " + message + " expected " + expected + " got " + actual);
    }
}
