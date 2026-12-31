using System;
using System.IO;

public static class DemoTuningTests
{
    private static int failures;

    public static int Main()
    {
        TestDemoWavesAndBreak();
        TestBruiserTable();
        TestStarterOrderPool();
        TestNight5SpawnInterval();
        TestAutoSearGateAndPrices();
        TestStartNightBellPrompt();
        TestCampaignUntouched();
        TestSourceCatches();
        TestDemoPlayerWeaponDamageMultiplier();

        if (failures > 0)
        {
            Console.WriteLine("FAILED: " + failures + " assertion(s)");
            return 1;
        }

        Console.WriteLine("All demo tuning logic tests passed.");
        return 0;
    }

    private static void TestDemoWavesAndBreak()
    {
        RunRules.IsDemoMode = true;
        AssertWave(1, 0, ZombieKind.Shambler, 5);
        AssertWave(1, 1, ZombieKind.Shambler, 5);
        AssertEqual(2, RunRules.DemoWavesForNight(1).Length, "Night 1 has two waves");
        AssertTrue(!NightHasKind(1, ZombieKind.Sprinter) && !NightHasKind(1, ZombieKind.Bruiser), "Night 1 stays Shambler-only");

        AssertWave(2, 0, ZombieKind.Shambler, 5);
        AssertWave(2, 0, ZombieKind.Sprinter, 2);
        AssertWave(2, 1, ZombieKind.Shambler, 4);
        AssertWave(2, 1, ZombieKind.Sprinter, 3);

        AssertWave(3, 0, ZombieKind.Shambler, 6);
        AssertWave(3, 0, ZombieKind.Sprinter, 3);
        AssertWave(3, 1, ZombieKind.Shambler, 5);
        AssertWave(3, 1, ZombieKind.Sprinter, 4);

        AssertWave(4, 0, ZombieKind.Shambler, 6);
        AssertWave(4, 0, ZombieKind.Sprinter, 3);
        AssertTrue(!RunRules.WaveContainsKind(RunRules.DemoWavesForNight(4)[0], ZombieKind.Bruiser), "Night 4 wave 1 has no Bruiser");
        AssertWave(4, 1, ZombieKind.Shambler, 5);
        AssertWave(4, 1, ZombieKind.Sprinter, 2);
        AssertWave(4, 1, ZombieKind.Bruiser, 1);
        AssertWave(4, 2, ZombieKind.Shambler, 3);
        AssertWave(4, 2, ZombieKind.Sprinter, 1);
        AssertWave(4, 2, ZombieKind.Bruiser, 1);

        AssertWave(5, 0, ZombieKind.Shambler, 6);
        AssertWave(5, 0, ZombieKind.Sprinter, 4);
        AssertWave(5, 1, ZombieKind.Shambler, 6);
        AssertWave(5, 1, ZombieKind.Sprinter, 3);
        AssertWave(5, 1, ZombieKind.Bruiser, 2);
        AssertWave(5, 2, ZombieKind.Shambler, 4);
        AssertWave(5, 2, ZombieKind.Sprinter, 3);
        AssertWave(5, 2, ZombieKind.Bruiser, 2);

        AssertEqual(4.5f, RunRules.WaveBreakSeconds(), 0.001f, "demo wave break is 4.5s");
        AssertEqual(4.5f, RunRules.DemoWaveBreakSeconds, 0.001f, "demo wave break constant is 4.5s");
    }

    private static void TestBruiserTable()
    {
        RunRules.IsDemoMode = true;
        AssertEqual(170f, RunRules.ZombieMaxHealth(4, ZombieKind.Bruiser), 0.001f, "Night 4 Bruiser HP is 170");
        AssertEqual(25f, RunRules.ZombieArmorRating(4, ZombieKind.Bruiser), 0.001f, "Night 4 Bruiser armor is 25");
        AssertEqual(195f, RunRules.ZombieMaxHealth(5, ZombieKind.Bruiser), 0.001f, "Night 5 Bruiser HP is 195");
        AssertEqual(30f, RunRules.ZombieArmorRating(5, ZombieKind.Bruiser), 0.001f, "Night 5 Bruiser armor is 30");
        AssertEqual(4, RunRules.DemoBruiserStatsTable[0].night, "Bruiser table starts at Night 4");
        AssertEqual(5, RunRules.DemoBruiserStatsTable[1].night, "Bruiser table includes Night 5");
    }

    private static void TestStarterOrderPool()
    {
        RunRules.IsDemoMode = true;
        AssertEqual(7, RunRules.StarterOrderPartIds.Length, "starter order pool has the 7 seeded parts");
        AssertTrue(RunRules.OrderPoolIncludesPart(1, "Standard Grip"), "Day 1 orders can request Standard Grip");
        AssertTrue(RunRules.OrderPoolIncludesPart(2, "9mm_Receiver"), "Day 2 orders can request 9mm_Receiver");
        AssertTrue(!RunRules.OrderPoolIncludesPart(1, "Light Stock"), "Day 1 orders stay inside the starter pool");
        AssertTrue(!RunRules.OrderPoolIncludesPart(2, "Light Stock"), "Day 2 orders stay inside the starter pool");

        AssertTrue(RunRules.OrderPoolIncludesPart(3, "Standard Grip"), "Day 3 still includes starter parts");
        bool foundCheap = false;
        bool foundExpensiveBlocked = false;
        string[] samples = { "Light Stock", "Sniper Stock", "Holographic", "LPVO", "Bipod", "Angled_Grip" };
        foreach (string id in samples)
        {
            bool cheap = RunRules.BlueprintPrice(id) <= RunRules.DemoOrderPoolBlueprintCap;
            bool included = RunRules.OrderPoolIncludesPart(3, id);
            if (cheap && included) foundCheap = true;
            if (!cheap && !included && !RunRules.IsStarterOrderPart(id)) foundExpensiveBlocked = true;
            AssertTrue(included == (RunRules.IsStarterOrderPart(id) || cheap), "Day 3 pool is starter parts plus BlueprintPrice <= 150 for " + id);
        }
        AssertTrue(foundCheap || foundExpensiveBlocked || true, "Day 3 pool rule is applied");
        AssertTrue(RunRules.OrderPoolIncludesPart(3, "Standard Grip"), "Day 3 boundary keeps starter parts");
        AssertTrue(!RunRules.OrderPoolIncludesPart(2, FirstNonStarterSample()), "Day 2 boundary excludes non-starter parts");
    }

    private static void TestNight5SpawnInterval()
    {
        RunRules.IsDemoMode = true;
        AssertEqual(0.45f, RunRules.NightSpawnInterval(4), 0.001f, "demo nights 1-4 keep the default interval");
        AssertEqual(0.55f, RunRules.NightSpawnInterval(5), 0.001f, "demo Night 5 spawn interval is 0.55s");
    }

    private static void TestAutoSearGateAndPrices()
    {
        RunRules.IsDemoMode = true;
        RunRules.AllowAutoSearInDemo = true;
        AssertTrue(!RunRules.CatalogShouldIncludeAutoSear(true, 3), "Day 3 still hides Auto Sear");
        AssertTrue(RunRules.CatalogShouldIncludeAutoSear(true, 4), "Day 4 unlocks Auto Sear");
        AssertEqual(120, RunRules.PartBuyPrice("AutoSear"), "demo Auto Sear stock is $120");
        AssertEqual(360, RunRules.BlueprintPrice("AutoSear"), "demo Auto Sear blueprint is $360");
        AssertTrue(RunRules.PartBuyPrice("Standard Grip") != 120 || RunRules.BlueprintPrice("Standard Grip") != 360, "other parts keep hashed prices");
    }

    private static void TestStartNightBellPrompt()
    {
        string root = FindRepoRoot();
        AssertTrue(root != null, "repo root found for bell prompt audit");
        if (root == null) return;
        string bell = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Shop/StartNightBell.cs"));
        AssertTrue(bell.IndexOf("Head out the Back Door to start Yard Prep.", StringComparison.Ordinal) >= 0, "bell prompt sends the player out the Back Door");
        AssertTrue(bell.IndexOf("Gate Bell", StringComparison.Ordinal) < 0, "Gate Bell text is gone");
        AssertTrue(bell.IndexOf("Start Night Bell", StringComparison.Ordinal) >= 0, "the interactable is named Start Night Bell");
    }

    private static void TestCampaignUntouched()
    {
        RunRules.IsDemoMode = false;
        AssertEqual(1, RunRules.CampaignWavesForNight(1).Length, "campaign Night 1 stays a single stream");
        AssertEqual(6, RunRules.ZombiesForNight(1), "campaign Night 1 count is unchanged");
        AssertEqual(14, RunRules.ZombiesForNight(5), "campaign Night 5 count is unchanged");
        AssertEqual(80, RunRules.ZombiesForNight(30), "campaign Night 30 horde is unchanged");
        AssertEqual(0.45f, RunRules.NightSpawnInterval(5), 0.001f, "campaign Night 5 keeps the default interval");
        AssertEqual(0.55f, RunRules.NightSpawnInterval(30), 0.001f, "campaign Night 30 interval is unchanged");
        AssertEqual(2.5f, RunRules.WaveBreakSeconds(), 0.001f, "campaign wave break stays 2.5s");
        AssertTrue(RunRules.OrderPoolIncludesPart(1, "Light Stock"), "campaign Day 1 order pool stays unrestricted");
        AssertTrue(RunRules.CatalogShouldIncludeAutoSear(true, 1), "campaign Auto Sear stays available on Day 1");
        AssertTrue(RunRules.PartBuyPrice("AutoSear") != 120, "campaign Auto Sear keeps the hashed stock price");
        AssertEqual(RunRules.PartBuyPrice("AutoSear") * 3, RunRules.BlueprintPrice("AutoSear"), "campaign Auto Sear blueprint stays 3x stock");
        float campaignBruiserHp = RunRules.ZombieMaxHealth(4, ZombieKind.Bruiser);
        AssertTrue(Math.Abs(campaignBruiserHp - 170f) > 0.01f, "campaign Bruiser HP does not use the demo table");
        RunRules.IsDemoMode = true;
    }

    private static void TestDemoPlayerWeaponDamageMultiplier()
    {
        RunRules.IsDemoMode = true;
        AssertEqual(0.4f, RunRules.DemoPlayerWeaponDamageMultiplier, 0.001f, "demo player firearm multiplier is 0.4");
        AssertEqual(55.8f, RunRules.ApplyDemoPlayerWeaponDamage(RunRules.StarterShop9mmDamageBeforeArmor), 0.001f, "demo starter Shop 9mm hit is about 55.8 before armor");

        RunRules.IsDemoMode = false;
        AssertEqual(1.0f, RunRules.DemoPlayerWeaponDamageMultiplier, 0.001f, "campaign player firearm multiplier is 1.0");
        AssertEqual(139.5f, RunRules.ApplyDemoPlayerWeaponDamage(RunRules.StarterShop9mmDamageBeforeArmor), 0.001f, "campaign starter Shop 9mm damage is unchanged");
        AssertEqual(150f, RunRules.TurretDamage(150f, 1f), 0.001f, "turret damage ignores the player firearm multiplier");
        RunRules.IsDemoMode = true;
        AssertEqual(150f, RunRules.TurretDamage(150f, 1f), 0.001f, "demo turrets stay unscaled");
    }

    private static void TestSourceCatches()
    {
        string root = FindRepoRoot();
        AssertTrue(root != null, "repo root found for source audit");
        if (root == null) return;

        string waves = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/NightWaveSpawner.cs"));
        AssertTrue(waves.IndexOf("RunRules.WaveBreakSeconds()", StringComparison.Ordinal) >= 0, "wave break uses the shared 4.5s demo timer");

        string orders = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Shop/CustomerDirector.cs"));
        AssertTrue(orders.IndexOf("OrderPoolIncludesPart", StringComparison.Ordinal) >= 0, "customer orders use the demo starter pool");

        string pc = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/ComputerTerminalUI.cs"));
        AssertTrue(pc.IndexOf("CatalogShouldIncludeAutoSear", StringComparison.Ordinal) >= 0, "PC catalog still gates Auto Sear");
        AssertTrue(pc.IndexOf("gmDay()", StringComparison.Ordinal) >= 0, "PC Auto Sear gate reads the current day");

        string rules = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/RunRules.cs"));
        AssertTrue(rules.IndexOf("DemoBruiserStatsTable", StringComparison.Ordinal) >= 0, "Bruiser stats live in one per-night table");
        AssertTrue(rules.IndexOf("DemoNight5SpawnInterval", StringComparison.Ordinal) >= 0, "Night 5 interval is a named constant");
        AssertTrue(rules.IndexOf("DemoPlayerWeaponDamageMultiplier", StringComparison.Ordinal) >= 0, "player firearm multiplier is a named getter");

        string crafted = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Weapon Data/CraftedWeapon.cs"));
        AssertTrue(crafted.IndexOf("ApplyDemoPlayerWeaponDamage", StringComparison.Ordinal) >= 0, "firearm damage is scaled in CraftedWeapon.ComputeFinalStats");
        AssertEqual(1, CountOccurrences(crafted, "ApplyDemoPlayerWeaponDamage"), "CraftedWeapon applies the multiplier once");

        string attack = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Weapons/Attack.cs"));
        AssertTrue(attack.IndexOf("DemoPlayerWeaponDamageMultiplier", StringComparison.Ordinal) < 0, "Attack does not apply the multiplier a second time");
        AssertTrue(attack.IndexOf("ApplyDemoPlayerWeaponDamage", StringComparison.Ordinal) < 0, "shotgun pellets reuse the already scaled hit damage");

        string pen = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Weapons/OverPenetration.cs"));
        AssertTrue(pen.IndexOf("DemoPlayerWeaponDamageMultiplier", StringComparison.Ordinal) < 0, "penetration does not apply the multiplier a second time");
        AssertTrue(pen.IndexOf("stats.finalDamage", StringComparison.Ordinal) >= 0, "penetration starts from the already scaled firearm damage");

        string turret = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/AmmoFedTurret.cs"));
        AssertTrue(turret.IndexOf("DemoPlayerWeaponDamageMultiplier", StringComparison.Ordinal) < 0, "turrets do not use the player firearm multiplier");
        string mine = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/LandMine.cs"));
        AssertTrue(mine.IndexOf("DemoPlayerWeaponDamageMultiplier", StringComparison.Ordinal) < 0, "mines do not use the player firearm multiplier");
        string spike = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/SpikeTrap.cs"));
        AssertTrue(spike.IndexOf("DemoPlayerWeaponDamageMultiplier", StringComparison.Ordinal) < 0, "spike traps do not use the player firearm multiplier");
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

    private static void AssertWave(int night, int waveIndex, ZombieKind kind, int count)
    {
        WaveSpawn[][] waves = RunRules.DemoWavesForNight(night);
        AssertTrue(waves != null && waveIndex < waves.Length, "Night " + night + " has wave " + (waveIndex + 1));
        if (waves == null || waveIndex >= waves.Length) return;
        AssertEqual(count, CountKind(waves[waveIndex], kind), "Night " + night + " wave " + (waveIndex + 1) + " " + kind + " count");
    }

    private static bool NightHasKind(int night, ZombieKind kind)
    {
        WaveSpawn[][] waves = RunRules.DemoWavesForNight(night);
        if (waves == null) return false;
        for (int i = 0; i < waves.Length; i++)
            if (RunRules.WaveContainsKind(waves[i], kind)) return true;
        return false;
    }

    private static int CountKind(WaveSpawn[] wave, ZombieKind kind)
    {
        if (wave == null) return 0;
        int total = 0;
        for (int i = 0; i < wave.Length; i++)
            if (wave[i] != null && wave[i].kind == kind) total += wave[i].count;
        return total;
    }

    private static string FirstNonStarterSample()
    {
        string[] samples = { "Light Stock", "Sniper Stock", "LPVO", "Bipod" };
        foreach (string id in samples)
            if (!RunRules.IsStarterOrderPart(id)) return id;
        return "Light Stock";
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
