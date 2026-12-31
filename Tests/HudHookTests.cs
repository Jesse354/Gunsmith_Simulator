using System;
using System.IO;

public static class HudHookTests
{
    private static int failures;
    private static int damagedCount;
    private static int killedCount;
    private static float lastDamage;
    private static EnemyHealth lastDamaged;
    private static EnemyHealth lastKilled;

    public static int Main()
    {
        TestAccessorNamesExist();
        TestWaveAccessors();
        TestDamageAndKillEventsFireOnce();

        if (failures > 0)
        {
            Console.WriteLine("FAILED: " + failures + " assertion(s)");
            return 1;
        }

        Console.WriteLine("All HUD hook logic tests passed.");
        return 0;
    }

    private static void TestAccessorNamesExist()
    {
        string root = FindRepoRoot();
        AssertTrue(root != null, "repo root found for HUD hook audit");
        if (root == null) return;

        string spawner = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/NightWaveSpawner.cs"));
        AssertTrue(spawner.IndexOf("public int CurrentWave", StringComparison.Ordinal) >= 0, "NightWaveSpawner exposes CurrentWave");
        AssertTrue(spawner.IndexOf("public int WaveCount", StringComparison.Ordinal) >= 0, "NightWaveSpawner exposes WaveCount");
        AssertTrue(spawner.IndexOf("public int ZombiesAlive", StringComparison.Ordinal) >= 0, "NightWaveSpawner exposes ZombiesAlive");

        string enemy = File.ReadAllText(Path.Combine(root, "Assets/Scripts/EnemyAI/EnemyHealth.cs"));
        AssertTrue(enemy.IndexOf("public static event System.Action<EnemyHealth, float> Damaged", StringComparison.Ordinal) >= 0, "EnemyHealth exposes static Damaged");
        AssertTrue(enemy.IndexOf("public static event System.Action<EnemyHealth> Killed", StringComparison.Ordinal) >= 0, "EnemyHealth exposes static Killed");
    }

    private static void TestWaveAccessors()
    {
        RunRules.IsDemoMode = true;
        NightWaveSpawner spawner = new NightWaveSpawner();
        AssertEqual(0, spawner.CurrentWave, "CurrentWave is 0 before the first wave");
        AssertEqual(0, spawner.WaveCount, "WaveCount is 0 before a night starts");
        AssertEqual(0, spawner.ZombiesAlive, "ZombiesAlive is 0 with no living enemies");

        spawner.BeginNight(1);
        AssertEqual(1, spawner.CurrentWave, "CurrentWave is 1-based once the night starts");
        AssertEqual(2, spawner.WaveCount, "Night 1 has two waves");

        spawner.BeginNight(5);
        AssertEqual(1, spawner.CurrentWave, "starting a new night resets CurrentWave to 1");
        AssertEqual(3, spawner.WaveCount, "Night 5 has three waves");

        spawner.StopNight();
        AssertEqual(0, spawner.CurrentWave, "CurrentWave returns to 0 after the night stops");
        AssertEqual(3, spawner.WaveCount, "WaveCount stays readable after the night stops");
    }

    private static void TestDamageAndKillEventsFireOnce()
    {
        EnemyHealth.Damaged -= OnDamaged;
        EnemyHealth.Killed -= OnKilled;
        EnemyHealth.Damaged += OnDamaged;
        EnemyHealth.Killed += OnKilled;

        EnemyHealth enemy = new EnemyHealth();
        enemy.Configure(50f, 0f);

        ResetEventCounts();
        enemy.TakeDamage(new DamageInfo { damage = 10f, armorPen = 0f });
        AssertEqual(1, damagedCount, "Damaged fires once for a living hit");
        AssertEqual(0, killedCount, "Killed does not fire for non-lethal damage");
        AssertTrue(lastDamaged == enemy, "Damaged reports the hit enemy");
        AssertEqual(10f, lastDamage, 0.001f, "Damaged reports damage after armor");

        ResetEventCounts();
        enemy.TakeDamage(new DamageInfo { damage = 100f, armorPen = 0f });
        AssertEqual(1, damagedCount, "lethal damage raises Damaged once");
        AssertEqual(1, killedCount, "lethal damage raises Killed once");
        AssertTrue(enemy.IsDead, "lethal damage marks the enemy dead");
        AssertTrue(lastKilled == enemy, "Killed reports the dead enemy");

        ResetEventCounts();
        enemy.TakeDamage(new DamageInfo { damage = 25f, armorPen = 0f });
        AssertEqual(0, damagedCount, "Damaged does not fire for hits on an already dead enemy");
        AssertEqual(0, killedCount, "Killed does not fire again for hits on an already dead enemy");

        EnemyHealth armored = new EnemyHealth();
        armored.Configure(80f, 50f);
        ResetEventCounts();
        armored.TakeDamage(new DamageInfo { damage = 20f, armorPen = 0f });
        AssertEqual(1, damagedCount, "armored hits still raise Damaged once");
        AssertTrue(lastDamage < 20f, "Damaged reports the post-armor amount");
        AssertEqual(0, killedCount, "non-lethal armored hits do not raise Killed");

        EnemyHealth.Damaged -= OnDamaged;
        EnemyHealth.Killed -= OnKilled;
    }

    private static void OnDamaged(EnemyHealth enemy, float damage)
    {
        damagedCount++;
        lastDamaged = enemy;
        lastDamage = damage;
    }

    private static void OnKilled(EnemyHealth enemy)
    {
        killedCount++;
        lastKilled = enemy;
    }

    private static void ResetEventCounts()
    {
        damagedCount = 0;
        killedCount = 0;
        lastDamage = 0f;
        lastDamaged = null;
        lastKilled = null;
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
