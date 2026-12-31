using System;

public static class DemoNightQaTests
{
    private static int failures;

    public static int Main()
    {
        TestRangedShotsOnly();
        TestHitAndKillAttribution();
        TestLogLineIncludesCashAndNineMmStock();
        TestDemoModeGateInSource();

        if (failures > 0)
        {
            Console.WriteLine("FAILED: " + failures + " assertion(s)");
            return 1;
        }

        Console.WriteLine("All demo QA logger tests passed.");
        return 0;
    }

    private static void TestRangedShotsOnly()
    {
        DemoNightQaCounters counters = new DemoNightQaCounters();
        counters.RecordShot(false);
        AssertEqual(0, counters.ShotsFired, "melee and fist swings are not shots");
        counters.RecordShot(true);
        counters.RecordShot(true);
        AssertEqual(2, counters.ShotsFired, "ranged rounds increment shots fired");
    }

    private static void TestHitAndKillAttribution()
    {
        DemoNightQaCounters counters = new DemoNightQaCounters();
        counters.RecordHit(DamageSource.PlayerWeapon);
        counters.RecordHit(DamageSource.PlayerWeapon);
        counters.RecordHit(DamageSource.Defense);
        counters.RecordHit(DamageSource.Unknown);
        counters.RecordKill(DamageSource.PlayerWeapon);
        counters.RecordKill(DamageSource.Defense);
        counters.RecordKill(DamageSource.Defense);
        counters.RecordKill(DamageSource.Unknown);

        AssertEqual(2, counters.PlayerHits, "player weapon hits stay in the player bucket");
        AssertEqual(1, counters.DefenseHits, "turret, mine, and trap hits stay in the defense bucket");
        AssertEqual(1, counters.PlayerKills, "player weapon kills stay in the player bucket");
        AssertEqual(2, counters.DefenseKills, "defense kills stay in the defense bucket");
    }

    private static void TestLogLineIncludesCashAndNineMmStock()
    {
        DemoNightQaCounters counters = new DemoNightQaCounters();
        counters.RecordShot(true);
        counters.RecordHit(DamageSource.PlayerWeapon);
        counters.RecordHit(DamageSource.Defense);
        counters.RecordKill(DamageSource.Defense);
        string line = DemoNightQaCounters.FormatLine(3, 42.25f, counters, 17, 640, 90);
        AssertTrue(line.IndexOf("[DemoQA] Night 3:", StringComparison.Ordinal) >= 0, "log keeps the DemoQA night prefix");
        AssertTrue(line.IndexOf("shots fired 1", StringComparison.Ordinal) >= 0, "log prints shots fired");
        AssertTrue(line.IndexOf("player hits 1", StringComparison.Ordinal) >= 0, "log prints player hits");
        AssertTrue(line.IndexOf("defense hits 1", StringComparison.Ordinal) >= 0, "log prints defense hits");
        AssertTrue(line.IndexOf("player kills 0", StringComparison.Ordinal) >= 0, "log prints player kills");
        AssertTrue(line.IndexOf("defense kills 1", StringComparison.Ordinal) >= 0, "log prints defense kills");
        AssertTrue(line.IndexOf("cash $640", StringComparison.Ordinal) >= 0, "log prints cash on hand");
        AssertTrue(line.IndexOf("9mm stock 90", StringComparison.Ordinal) >= 0, "log prints 9mm inventory stock");
    }

    private static void TestDemoModeGateInSource()
    {
        string root = FindRepoRoot();
        AssertTrue(root != null, "repo root found for DemoQA source audit");
        if (root == null) return;

        string qa = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Assets/Scripts/Core/DemoNightQa.cs"));
        AssertTrue(qa.IndexOf("RunRules.IsDemoMode", StringComparison.Ordinal) >= 0, "DemoQA logger is gated on demo mode");

        string attack = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Assets/Scripts/Weapons/Attack.cs"));
        AssertTrue(attack.IndexOf("if (!isMeleeAttack)", StringComparison.Ordinal) >= 0, "Attack records shots only for ranged fire");
        AssertTrue(attack.IndexOf("DemoNightQa.RecordShot()", StringComparison.Ordinal) >= 0, "Attack still reports ranged shots to DemoQA");
        AssertTrue(attack.IndexOf("CombatViewmodel.NotifyFired()", StringComparison.Ordinal) >= 0, "Epsilon shot SFX hook stays in place");
    }

    private static string FindRepoRoot()
    {
        string dir = System.IO.Directory.GetCurrentDirectory();
        for (int i = 0; i < 6; i++)
        {
            if (System.IO.File.Exists(System.IO.Path.Combine(dir, "Assets/Scripts/Core/RunRules.cs"))) return dir;
            dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(dir, ".."));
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
}
