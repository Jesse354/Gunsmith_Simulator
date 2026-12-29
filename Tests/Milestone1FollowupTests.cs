using System;
using System.IO;

public static class Milestone1FollowupTests
{
    private static int failures;

    public static int Main()
    {
        RunRules.IsDemoMode = false;
        TestVerifiedMilestoneFixes();
        TestDeterministicPricingAndPayouts();
        TestDeclineAndWagesAndAmmo();
        TestCombatPacingAndLivingChecks();
        TestPlaceholderAndBrandingHelpers();
        TestSourceCatches();

        if (failures > 0)
        {
            Console.WriteLine("FAILED: " + failures + " assertion(s)");
            return 1;
        }

        Console.WriteLine("All Milestone 1 follow-up logic tests passed.");
        return 0;
    }

    private static void TestVerifiedMilestoneFixes()
    {
        AssertTrue(RunRules.ShouldRestoreSceneAfterSnapshot(true), "stone rewind restores scene after snapshot");
        AssertEqual(1, RunRules.FirstOccupiedRackSlot(false, true, false), "night start uses first occupied rack slot, including slot 2");
        AssertEqual(0, RunRules.FirstOccupiedRackSlot(true, true, false), "slot 1 still wins when occupied");
        AssertEqual(7, RunRules.SyncMagazineAmmo(7), "rack swap writes magazine ammo back");
        AssertTrue(RunRules.CanUseStone(true, 3, 4), "stone can rewind on a later day");
        AssertTrue(!RunRules.CanUseStone(true, 3, 3), "stone cannot rewind on the day it was received");
    }

    private static void TestDeterministicPricingAndPayouts()
    {
        int grip = RunRules.PartBuyPrice("Standard Grip");
        int gripAgain = RunRules.PartBuyPrice("Standard Grip");
        AssertEqual(grip, gripAgain, "part prices are deterministic");
        AssertTrue(grip >= 25 && grip <= 25 + 3 * 12 + 14, "part price stays in the hashed tier band");
        AssertTrue(RunRules.PartBuyPrice(null) == RunRules.DefaultPartBuyPrice, "empty part id uses default price");

        uint hash = RunRules.StableHash("Standard Grip");
        AssertTrue(hash != 0, "unsigned hash is populated");
        AssertTrue(hash == RunRules.StableHash("Standard Grip"), "unsigned hash is stable");

        string[] parts = { "Standard Grip", "9mm_Receiver", "R_Short_OneInNine_Fair", "Hollow Point", "Fixed Stock" };
        CustomerOrderType[] types = { CustomerOrderType.Repair, CustomerOrderType.SwapParts, CustomerOrderType.BuyParts };
        for (int d = 1; d <= 30; d++)
        {
            foreach (var part in parts)
            {
                foreach (var type in types)
                {
                    int payout = RunRules.CustomerPayout(type, part, d);
                    int expected = RunRules.PartBuyPrice(part) + RunRules.CustomerOrderMargin(type) + d * 3;
                    AssertEqual(expected, payout, "payout uses buy price + margin + day * 3");
                    AssertTrue(RunRules.OrderFulfillmentIsProfitable(type, part, d), "fulfilling " + type + " for " + part + " is profitable");
                    AssertTrue(payout > RunRules.PartBuyPrice(part), "payout exceeds replacement buy price");
                }
            }
        }
        AssertEqual(0, RunRules.CustomerPayout(CustomerOrderType.SketchyHelp, "Standard Grip", 3), "sketchy help has no payout");
    }

    private static void TestDeclineAndWagesAndAmmo()
    {
        AssertTrue(RunRules.CanDeclineRegularCustomer(false), "regular customers can be declined");
        AssertTrue(!RunRules.CanDeclineRegularCustomer(true), "sketchy customers use their own refuse path");
        AssertEqual(50, RunRules.ReloadingPackSize, "reloading packs are sustainable at 50");
        AssertEqual(1, RunRules.AffordableEmployees(50, 3, 40), "retain Cash / wage employees");
        AssertEqual(0, RunRules.AffordableEmployees(30, 3, 40), "zero affordable employees when cash is short");
        AssertEqual(2, RunRules.AffordableEmployees(200, 2, 40), "keep everyone when wages are affordable");
        AssertEqual(40, RunRules.WageBill(1, 40), "first hire costs one day's wage");
        AssertEqual(80, RunRules.WageBill(2, 40), "wage bill scales with headcount");
    }

    private static void TestCombatPacingAndLivingChecks()
    {
        AssertTrue(!RunRules.CountsAsLivingEnemy(true, true), "dead corpses are not living");
        AssertTrue(RunRules.CountsAsLivingEnemy(true, false), "living enemies still count");
        AssertTrue(!RunRules.CountsAsLivingEnemy(false, false), "missing enemies do not count");

        AssertTrue(!RunRules.ShouldSpawnTankZombie(7, 8), "no tanks before night 8");
        AssertTrue(RunRules.ShouldSpawnTankZombie(8, 8), "tanks start mid-campaign");
        AssertTrue(RunRules.ShouldSpawnTankZombie(10, 16), "tanks continue after night 10");
        AssertTrue(!RunRules.ShouldSpawnTankZombie(30, 7), "tank cadence skips non-multiples");

        AssertEqual(0.55f, RunRules.NightSpawnInterval(30), 0.001f, "night 30 spawn interval is paced");
        AssertTrue(RunRules.NightSpawnInterval(30) >= 0.5f && RunRules.NightSpawnInterval(30) <= 0.6f, "night 30 interval stays in 0.5-0.6s");
        AssertEqual(0.45f, RunRules.NightSpawnInterval(12), 0.001f, "earlier nights keep the standard interval");

        float night1 = RunRules.ZombieAttackDamage(1);
        float night30 = RunRules.ZombieAttackDamage(30);
        AssertEqual(15f, night1, 0.001f, "night 1 zombie damage starts at 15");
        AssertEqual(25f, night30, 0.001f, "night 30 zombie damage caps at 25");
        AssertTrue(night30 > night1, "zombie damage scales gently by night");

        AssertTrue(RunRules.ZombieMaxHealth(30, false) > RunRules.ZombieMaxHealth(1, false), "regular HP scales mildly");
        AssertTrue(RunRules.ZombieMaxHealth(8, true) > RunRules.ZombieMaxHealth(8, false), "tanks have more HP");
        AssertTrue(RunRules.ZombieMaxHealth(30, false) - RunRules.ZombieMaxHealth(1, false) < 80f, "regular HP scaling stays mild");
        AssertTrue(RunRules.ZombieArmorRating(8, true) > 0f, "tanks are armored");
        AssertEqual(0f, RunRules.ZombieArmorRating(8, false), 0.001f, "regular zombies stay unarmored");
    }

    private static void TestPlaceholderAndBrandingHelpers()
    {
        AssertEqual("Gunsmith/Placeholders/AmmoPress", RunRules.PlaceholderResourcePath("AmmoPress"), "placeholder resources path");
        AssertEqual("Clanker Studios", RunRules.StudioName, "studio branding is Clanker Studios");
    }

    private static void TestSourceCatches()
    {
        string root = FindRepoRoot();
        AssertTrue(root != null, "repo root found for source audit");
        if (root == null) return;

        string campaign = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/CampaignBalance.cs"));
        AssertTrue(campaign.IndexOf("GetHashCode()", StringComparison.Ordinal) < 0, "CampaignBalance no longer uses string.GetHashCode");

        string enemy = File.ReadAllText(Path.Combine(root, "Assets/Scripts/EnemyAI/EnemyHealth.cs"));
        AssertTrue(enemy.IndexOf("public bool IsDead", StringComparison.Ordinal) >= 0, "EnemyHealth exposes IsDead");
        AssertTrue(enemy.IndexOf("IsDead = true", StringComparison.Ordinal) >= 0, "Die sets IsDead immediately");

        string spawner = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/NightWaveSpawner.cs"));
        AssertTrue(spawner.IndexOf("AddComponent<Rigidbody>()", StringComparison.Ordinal) >= 0, "fallback zombies get a Rigidbody");
        AssertTrue(spawner.IndexOf("isKinematic = true", StringComparison.Ordinal) >= 0, "zombie Rigidbody is kinematic");
        AssertTrue(spawner.IndexOf("enemy.IsDead", StringComparison.Ordinal) >= 0, "living count skips dead enemies");

        string breach = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/ShopBreachZone.cs"));
        AssertTrue(breach.IndexOf("!enemy.IsDead", StringComparison.Ordinal) >= 0, "breach ignores corpses");

        string turret = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Defense/AmmoFedTurret.cs"));
        AssertTrue(turret.IndexOf("enemy.IsDead", StringComparison.Ordinal) >= 0, "turrets skip dead targets");

        string zombie = File.ReadAllText(Path.Combine(root, "Assets/Scripts/EnemyAI/ZombieAI.cs"));
        AssertTrue(zombie.IndexOf("attackDamage = 100f", StringComparison.Ordinal) < 0, "zombie attackDamage is no longer 100");
        AssertTrue(zombie.IndexOf("FindBlockingBarricade", StringComparison.Ordinal) >= 0, "zombies attack blocking barricades");
        AssertTrue(zombie.IndexOf("RefreshBlockingBarricade", StringComparison.Ordinal) >= 0, "barricade scans are throttled");

        string orderUi = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/CustomerOrderUI.cs"));
        AssertTrue(orderUi.IndexOf("Decline / Turn Away", StringComparison.Ordinal) >= 0, "regular customers can be turned away");

        string pc = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/ComputerTerminalUI.cs"));
        AssertTrue(pc.IndexOf("RuntimePartLibrary", StringComparison.Ordinal) >= 0, "PC catalog is populated from RuntimePartLibrary");
        AssertTrue(pc.IndexOf("Buy Barricade", StringComparison.Ordinal) >= 0, "defenses can be bought individually");
        AssertTrue(pc.IndexOf("Buy Brass pack", StringComparison.Ordinal) >= 0, "reloading components can be bought individually");

        string bench = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/WeaponsBenchUI.cs"));
        AssertTrue(bench.IndexOf("Stats from CraftedWeapon.CalculateFinalStats()", StringComparison.Ordinal) < 0, "debug stats line removed");
        AssertTrue(bench.IndexOf("AddChoice(string label, bool unlocked, int index", StringComparison.Ordinal) >= 0, "bench buttons use explicit indices");

        string hud = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/ShopHud.cs"));
        AssertTrue(hud.IndexOf("CloseAllStationUis", StringComparison.Ordinal) >= 0, "Escape closes station UIs");
        AssertTrue(hud.IndexOf("Defense G:", StringComparison.Ordinal) >= 0, "HUD shows defense placer mode");
        AssertTrue(hud.IndexOf("Restart", StringComparison.Ordinal) >= 0, "end screen has a Restart button");

        string end = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/EndScreenUI.cs"));
        AssertTrue(end.IndexOf("GamePhase.Defeat", StringComparison.Ordinal) >= 0, "Defeat can restart");

        string rack = File.ReadAllText(Path.Combine(root, "Assets/Scripts/UI/GunRackUI.cs"));
        AssertTrue(rack.IndexOf("Put first gun in slot", StringComparison.Ordinal) < 0, "rack no longer always assigns the first gun");
        AssertTrue(rack.IndexOf("Assign selected gun to slot", StringComparison.Ordinal) >= 0, "rack assigns the selected gun");

        string bootstrap = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/ShopSceneBootstrap.cs"));
        AssertTrue(bootstrap.IndexOf("Resources.Load<GameObject>", StringComparison.Ordinal) >= 0, "placeholder loader reads the imported model");
        AssertTrue(bootstrap.IndexOf("Resources.LoadAll<Mesh>", StringComparison.Ordinal) >= 0, "placeholder loader can fall back to meshes");
        AssertTrue(bootstrap.IndexOf("CustomerCounter", StringComparison.Ordinal) >= 0, "customer counter gets a placeholder mesh");
        AssertTrue(bootstrap.IndexOf("AmmoPress_", StringComparison.Ordinal) >= 0, "extra ammo presses get placeholder meshes");
        AssertTrue(bootstrap.IndexOf("localScale = Vector3.one", StringComparison.Ordinal) >= 0, "placeholder meshes are not double-scaled");

        string gm = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/GunsmithGameManager.cs"));
        AssertTrue(gm.IndexOf("AffordableEmployees", StringComparison.Ordinal) >= 0, "wages retain affordable employees");
        AssertTrue(gm.IndexOf("first day's wage", StringComparison.Ordinal) >= 0, "hiring charges the first day's wage");
        AssertTrue(gm.IndexOf("FirstOccupiedRackSlot", StringComparison.Ordinal) >= 0, "rack slot-1/first occupied fix remains");
        AssertTrue(gm.IndexOf("SyncEquippedAmmoToRack", StringComparison.Ordinal) >= 0, "rack swap ammo writeback remains");
        AssertTrue(gm.IndexOf("PendingRestore = rewind", StringComparison.Ordinal) >= 0, "stone rewind still restores the morning snapshot");
        AssertTrue(gm.IndexOf("RestartFromEndScreen", StringComparison.Ordinal) >= 0, "end screen restart reloads a clean run");
        string failNight = gm.Substring(gm.IndexOf("public void FailNight", StringComparison.Ordinal));
        int snapshotAssign = failNight.IndexOf("PendingRestore = rewind", StringComparison.Ordinal);
        int reload = failNight.IndexOf("ReloadShopScene()", StringComparison.Ordinal);
        AssertTrue(snapshotAssign >= 0 && reload > snapshotAssign, "stone rewind stores the snapshot before reloading the shop");

        string regularPrefab = File.ReadAllText(Path.Combine(root, "Assets/Prefabs/Zombies/Cylinder Zombie.prefab"));
        string tankPrefab = File.ReadAllText(Path.Combine(root, "Assets/Prefabs/Zombies/Cylinder Tank Zombie.prefab"));
        AssertTrue(regularPrefab.IndexOf("Rigidbody:", StringComparison.Ordinal) >= 0, "regular zombie prefab has a Rigidbody");
        AssertTrue(tankPrefab.IndexOf("Rigidbody:", StringComparison.Ordinal) >= 0, "tank zombie prefab has a Rigidbody");
        AssertTrue(regularPrefab.IndexOf("m_IsKinematic: 1", StringComparison.Ordinal) >= 0, "regular zombie Rigidbody is kinematic");

        AssertTrue(!Directory.Exists(Path.Combine(root, "Assets/Art/Placeholders")), "duplicate Art placeholder objs were removed");
        AssertTrue(File.Exists(Path.Combine(root, "Assets/Resources/Gunsmith/Placeholders/AmmoPress.obj")), "Resources placeholder objs remain");
        AssertTrue(File.Exists(Path.Combine(root, "Assets/Resources/Gunsmith/Placeholders/AmmoPress.obj.meta")), "Resources placeholder metas remain");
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
