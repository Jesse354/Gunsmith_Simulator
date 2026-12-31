using System;

/// <summary>
/// Pure campaign rules with no UnityEngine dependency so they can be unit-tested.
/// </summary>
public static class RunRules
{
    public const int FinalNight = 30;
    public const int DemoNights = 5;
    public const int GunRackSlots = 3;
    public const string PlayerTag = "Player";
    public const string MainCameraTag = "MainCamera";
    public const string AutoSearId = "AutoSear";

    /// <summary>
    /// Demo branch/build default. Set false to restore the full 30-night campaign.
    /// </summary>
    public static bool IsDemoMode = true;

    /// <summary>
    /// When false, demo shops hide AutoSear stock and blueprints. Campaign always offers AutoSear.
    /// </summary>
    public static bool AllowAutoSearInDemo = true;

    public static int TotalNights
    {
        get { return IsDemoMode ? DemoNights : FinalNight; }
    }

    /// <summary>
    /// Demo-only player firearm damage scale. Campaign always returns 1.0.
    /// Jesse can change the 0.4 value after playtesting.
    /// </summary>
    public static float DemoPlayerWeaponDamageMultiplier
    {
        get { return IsDemoMode ? 0.4f : 1.0f; }
    }

    public static float ApplyDemoPlayerWeaponDamage(float firearmDamage)
    {
        return firearmDamage * DemoPlayerWeaponDamageMultiplier;
    }

    public const float StarterShop9mmDamageBeforeArmor = 139.5f;
    public const float AmmoPressBatchSeconds = 10f;
    public const int AmmoPressBatchSize = 10;
    public const int EmployeeWagePerDay = 40;
    public const string StoneTooltip = "If a later night falls, it rewinds you to this morning. One use.";
    public const string StoneItemName = "Smooth Polished Stone";

    public static int CustomersForDay(int day)
    {
        day = ClampDay(day);
        return 3 + (day - 1) / 4;
    }

    public static int ZombiesForNight(int day)
    {
        if (IsDemoMode) return CountWaveZombies(DemoWavesForNight(day));
        return ZombiesForNightCampaign(day);
    }

    public static int ClampDay(int day)
    {
        if (day < 1) return 1;
        int max = TotalNights;
        if (day > max) return max;
        return day;
    }

    public static int ClampCampaignDay(int day)
    {
        if (day < 1) return 1;
        if (day > FinalNight) return FinalNight;
        return day;
    }

    public static bool SketchyCustomerMayAppear(bool alreadyAppearedThisPlaythrough)
    {
        return !alreadyAppearedThisPlaythrough;
    }

    public static bool CanUseStone(bool holdsStone, int stoneReceivedDay, int currentDay)
    {
        if (!holdsStone) return false;
        if (stoneReceivedDay <= 0) return false;
        return stoneReceivedDay != currentDay;
    }

    public static bool EmployeesMayAutomatePresses(GamePhase phase)
    {
        return phase == GamePhase.DayShift;
    }

    public static bool AfterHoursPressIsManualOnly(GamePhase phase)
    {
        return phase == GamePhase.AfterHours || phase == GamePhase.YardPrep || phase == GamePhase.Morning;
    }

    public static bool RackLocksOnBackDoor(GamePhase phase)
    {
        return false;
    }

    public static bool RackLocksOnStartNight(GamePhase phase)
    {
        return phase == GamePhase.YardPrep;
    }

    public static bool BackDoorStartsNight()
    {
        return false;
    }

    public static bool CanTravelThroughBackDoor(GamePhase phase)
    {
        return phase == GamePhase.AfterHours || phase == GamePhase.YardPrep;
    }

    public static GamePhase PhaseAfterBackDoorTravel(GamePhase phase)
    {
        if (phase == GamePhase.AfterHours) return GamePhase.YardPrep;
        return phase;
    }

    public static bool CanPlaceDefenses(GamePhase phase)
    {
        return phase == GamePhase.DayShift || phase == GamePhase.AfterHours || phase == GamePhase.YardPrep;
    }

    public static bool CanStartNight(GamePhase phase, int rackGuns)
    {
        return RackLocksOnStartNight(phase) && rackGuns > 0;
    }

    public static bool PlayerIsInYard(float playerZ, float yardZ, float insideZ)
    {
        float toYard = playerZ > yardZ ? playerZ - yardZ : yardZ - playerZ;
        float toInside = playerZ > insideZ ? playerZ - insideZ : insideZ - playerZ;
        return toYard <= toInside;
    }

    public static bool ShouldMovePlayerToYardOnNightStart(bool playerIsInYard)
    {
        return !playerIsInYard;
    }

    public static bool ShouldClearPlacementMode(GamePhase phase)
    {
        return !CanPlaceDefenses(phase);
    }

    public static bool WeaponFireBlockedByUi(bool isUiOpen)
    {
        return isUiOpen;
    }

    public static bool WeaponFireBlockedByDefensePlacement(bool placing, bool suppressUntilMouseUp)
    {
        return placing || suppressUntilMouseUp;
    }

    public static float PauseTimeScale(bool paused)
    {
        return paused ? 0f : 1f;
    }

    public static string DisplayPhaseName(GamePhase phase)
    {
        if (phase == GamePhase.YardPrep) return "Yard Prep";
        return phase.ToString();
    }

    public const float ShopBackDoorWorldZ = -4f;
    public const float StartNightBellWorldX = 201.6f;
    public const float StartNightBellWorldY = 1.1f;
    public const float StartNightBellWorldZ = -6.4f;

    public static bool IsYardSideOfBackDoor(float worldZ)
    {
        return worldZ < ShopBackDoorWorldZ;
    }

    public static bool CameraHasMainCameraTag(string cameraTag)
    {
        return cameraTag == MainCameraTag;
    }

    public static bool OnlyPlayerRootHasPlayerTag(string rootTag, string cameraTag)
    {
        return rootTag == PlayerTag && cameraTag != PlayerTag;
    }

    public static bool UniquePlayerTagCountIsValid(int playerTaggedCount)
    {
        return playerTaggedCount == 1;
    }

    public static bool CatalogShouldIncludeAutoSear(bool catalogHasAutoSear)
    {
        return CatalogShouldIncludeAutoSear(catalogHasAutoSear, IsDemoMode ? 1 : FinalNight);
    }

    public static bool CatalogShouldIncludeAutoSear(bool catalogHasAutoSear, int day)
    {
        if (!catalogHasAutoSear) return false;
        if (!IsDemoMode) return true;
        if (!AllowAutoSearInDemo) return false;
        return day >= AutoSearDemoUnlockDay;
    }

    public static bool ShouldRefreshBarricadeScan(float now, float lastScanTime, float interval)
    {
        if (interval <= 0f) return true;
        return now - lastScanTime >= interval;
    }

    public static bool IsVictoryNight(int day)
    {
        return day >= TotalNights;
    }

    public static bool SketchyCustomerAppearsOnDay(int day, bool alreadyAppearedThisPlaythrough)
    {
        if (!SketchyCustomerMayAppear(alreadyAppearedThisPlaythrough)) return false;
        if (day < 2) return false;
        return day == 3 || day % 7 == 0;
    }

    public static int ReloadingCost(ReloadingComponent component, EnumsAmmoTypeForCost ammoType)
    {
        if (component == ReloadingComponent.Powder &&
            (ammoType == EnumsAmmoTypeForCost.AP || ammoType == EnumsAmmoTypeForCost.Incendiary))
            return 2;
        return 1;
    }

    public static bool HasDurabilityOrWear()
    {
        return false;
    }

    public static bool LightingIsBluishWhite(float r, float g, float b)
    {
        return b > r && b >= g && g >= r && (b - r) >= 0.08f;
    }

    public static bool ShouldRestoreSceneAfterSnapshot(bool snapshotApplied)
    {
        return snapshotApplied;
    }

    public static int RestoredPressCount(RunSnapshot snapshot)
    {
        if (snapshot == null) return 1;
        return snapshot.ownedAmmoPresses < 1 ? 1 : snapshot.ownedAmmoPresses;
    }

    public static int RestoredDefenseCount(RunSnapshot snapshot)
    {
        if (snapshot == null || snapshot.placedDefenses == null) return 0;
        return snapshot.placedDefenses.Count;
    }

    public static int FirstOccupiedRackSlot(bool slot0, bool slot1, bool slot2)
    {
        if (slot0) return 0;
        if (slot1) return 1;
        if (slot2) return 2;
        return -1;
    }

    public static int SyncMagazineAmmo(int equippedAmmoInMag)
    {
        return equippedAmmoInMag;
    }

    public static bool IsHardwareAmmoTypeId(string partId)
    {
        if (string.IsNullOrEmpty(partId)) return false;
        return partId == "FMJ" || partId == "Hollow Point" || partId == "AP" || partId == "Incendiary";
    }

    public static System.Collections.Generic.Dictionary<string, int> TallyHardwareParts(string[] installedIds, bool hasAutoSear)
    {
        var needed = new System.Collections.Generic.Dictionary<string, int>();
        if (installedIds != null)
        {
            foreach (var id in installedIds)
            {
                if (string.IsNullOrEmpty(id) || IsHardwareAmmoTypeId(id)) continue;
                int count;
                needed.TryGetValue(id, out count);
                needed[id] = count + 1;
            }
        }
        if (hasAutoSear)
        {
            int count;
            needed.TryGetValue("AutoSear", out count);
            needed["AutoSear"] = count + 1;
        }
        return needed;
    }

    public static bool CanConsumeHardwareParts(System.Collections.Generic.Dictionary<string, int> stock, System.Collections.Generic.Dictionary<string, int> needed)
    {
        if (needed == null) return true;
        foreach (var kv in needed)
        {
            int have = 0;
            if (stock != null) stock.TryGetValue(kv.Key, out have);
            if (have < kv.Value) return false;
        }
        return true;
    }

    public static float TurretDamage(float caliberBaseDamage, float ammoDamageModifier)
    {
        float modifier = ammoDamageModifier <= 0f ? 1f : ammoDamageModifier;
        return caliberBaseDamage * modifier;
    }

    public static float TurretArmorPen(float caliberArmorPen, float ammoArmorPenModifier)
    {
        float modifier = ammoArmorPenModifier <= 0f ? 1f : ammoArmorPenModifier;
        return caliberArmorPen * modifier;
    }

    public static int UniqueEnemyHitCount(int[] colliderEnemyIds)
    {
        if (colliderEnemyIds == null) return 0;
        var seen = new System.Collections.Generic.HashSet<int>();
        foreach (int id in colliderEnemyIds)
        {
            if (id != 0) seen.Add(id);
        }
        return seen.Count;
    }

    public static bool SpikeEnemyCanTick(float now, float nextAllowedTick)
    {
        return now >= nextAllowedTick;
    }

    public const int ReloadingPackSize = 50;
    public const int DefaultPartBuyPrice = 40;
    public const int TankZombieFirstNight = 8;
    public const float Night30SpawnInterval = 0.55f;
    public const float DefaultNightSpawnInterval = 0.45f;
    public const string StudioName = "Clanker Studios";

    public static uint StableHash(string value)
    {
        unchecked
        {
            uint hash = 2166136261;
            if (string.IsNullOrEmpty(value)) return hash;
            for (int i = 0; i < value.Length; i++)
            {
                hash ^= value[i];
                hash *= 16777619;
            }
            return hash;
        }
    }

    public const int AutoSearDemoUnlockDay = 4;
    public const int AutoSearDemoStockPrice = 120;
    public const int AutoSearDemoBlueprintPrice = 360;
    public const int DemoOrderPoolBlueprintCap = 150;
    public const float DemoWaveBreakSeconds = 4.5f;
    public const float CampaignWaveBreakSeconds = 2.5f;
    public const float DemoNight5SpawnInterval = 0.55f;

    public static readonly string[] StarterOrderPartIds =
    {
        "9mm_Receiver",
        "R_Short_OneInNine_Fair",
        "Standard Magazine",
        "Standard Grip",
        "Fixed Stock",
        "Holographic",
        "Thread Protector"
    };

    // One-line change point: Night 4 / Night 5 Bruiser HP and armor.
    public static readonly BruiserNightStats[] DemoBruiserStatsTable =
    {
        new BruiserNightStats { night = 4, maxHealth = 170f, armor = 25f },
        new BruiserNightStats { night = 5, maxHealth = 195f, armor = 30f }
    };

    public static float WaveBreakSeconds()
    {
        return IsDemoMode ? DemoWaveBreakSeconds : CampaignWaveBreakSeconds;
    }

    public static bool IsStarterOrderPart(string partId)
    {
        if (string.IsNullOrEmpty(partId)) return false;
        for (int i = 0; i < StarterOrderPartIds.Length; i++)
            if (StarterOrderPartIds[i] == partId) return true;
        return false;
    }

    public static bool OrderPoolIncludesPart(int day, string partId)
    {
        if (string.IsNullOrEmpty(partId)) return false;
        if (!IsDemoMode) return true;
        if (day <= 2) return IsStarterOrderPart(partId);
        return IsStarterOrderPart(partId) || BlueprintPrice(partId) <= DemoOrderPoolBlueprintCap;
    }

    public static BruiserNightStats DemoBruiserStatsForNight(int night)
    {
        night = ClampDay(night);
        BruiserNightStats fallback = DemoBruiserStatsTable[0];
        for (int i = 0; i < DemoBruiserStatsTable.Length; i++)
        {
            if (DemoBruiserStatsTable[i].night == night)
                return DemoBruiserStatsTable[i];
            if (DemoBruiserStatsTable[i].night < night)
                fallback = DemoBruiserStatsTable[i];
        }
        return fallback;
    }

    public static int PartBuyPrice(string partId)
    {
        if (string.IsNullOrEmpty(partId)) return DefaultPartBuyPrice;
        if (IsDemoMode && partId == AutoSearId) return AutoSearDemoStockPrice;
        uint hash = StableHash(partId);
        int tier = (int)(hash % 4u);
        int variance = (int)(hash % 15u);
        return 25 + tier * 12 + variance;
    }

    public static int BlueprintPrice(string partId)
    {
        if (IsDemoMode && partId == AutoSearId) return AutoSearDemoBlueprintPrice;
        return PartBuyPrice(partId) * 3;
    }

    public static int CustomerOrderMargin(CustomerOrderType orderType)
    {
        switch (orderType)
        {
            case CustomerOrderType.Repair: return 22;
            case CustomerOrderType.SwapParts: return 16;
            case CustomerOrderType.BuyParts: return 12;
            default: return 0;
        }
    }

    public static int CustomerPayout(CustomerOrderType orderType, string requestedPartId, int day)
    {
        if (orderType == CustomerOrderType.SketchyHelp) return 0;
        day = ClampDay(day);
        return PartBuyPrice(requestedPartId) + CustomerOrderMargin(orderType) + day * 3;
    }

    public static bool OrderFulfillmentIsProfitable(CustomerOrderType orderType, string requestedPartId, int day)
    {
        if (orderType == CustomerOrderType.SketchyHelp) return true;
        return CustomerPayout(orderType, requestedPartId, day) > PartBuyPrice(requestedPartId);
    }

    public static bool CanDeclineRegularCustomer(bool sketchy)
    {
        return !sketchy;
    }

    public static bool CustomerOrderUsesBench(CustomerOrderType orderType)
    {
        return orderType == CustomerOrderType.Repair || orderType == CustomerOrderType.SwapParts;
    }

    public static bool CanAcceptBenchJob(bool benchHasActiveOrder)
    {
        return !benchHasActiveOrder;
    }

    public static bool BenchJobActionsAllowed(bool mainMenuHolding)
    {
        return !mainMenuHolding;
    }

    public static bool DefensePlacementInputAllowed(bool mainMenuHolding)
    {
        return !mainMenuHolding;
    }

    public static bool ShouldAbandonAcceptedJobAtClose(bool hasActiveOrder, bool alreadyAbandoned)
    {
        return hasActiveOrder && !alreadyAbandoned;
    }

    public const string UnfinishedBenchJobCloseToast = "Unfinished bench job turned away at close.";

    public const int DefensePreviewLayer = 0;
    public const int ViewmodelLayer = 8;
    public const float DefensePlaceRange = 12f;
    public const float DefenseKeyRotateDegrees = 15f;
    public const float DefenseScrollRotateDegrees = 90f;

    public static int ReloadingPackPrice(ReloadingComponent component)
    {
        switch (component)
        {
            case ReloadingComponent.Brass: return 12;
            case ReloadingComponent.Powder: return 10;
            case ReloadingComponent.Primers: return 10;
            case ReloadingComponent.Bullets: return 14;
            default: return 12;
        }
    }

    public static int AffordableEmployees(int cash, int hiredEmployees, int wagePerDay)
    {
        if (hiredEmployees <= 0) return 0;
        if (wagePerDay <= 0) return hiredEmployees;
        if (cash <= 0) return 0;
        int canPay = cash / wagePerDay;
        return canPay < hiredEmployees ? canPay : hiredEmployees;
    }

    public static int WageBill(int employees, int wagePerDay)
    {
        if (employees <= 0 || wagePerDay <= 0) return 0;
        return employees * wagePerDay;
    }

    public static int EmployeesOwedWages(int hiredEmployees, int hiredToday)
    {
        if (hiredEmployees <= 0) return 0;
        if (hiredToday <= 0) return hiredEmployees;
        int owed = hiredEmployees - hiredToday;
        return owed < 0 ? 0 : owed;
    }

    public static int HireDayCost(int wagePerDay)
    {
        return wagePerDay < 0 ? 0 : wagePerDay;
    }

    public static bool CountsAsLivingEnemy(bool exists, bool isDead)
    {
        return exists && !isDead;
    }

    public static bool ShouldSpawnTankZombie(int night, int remainingToSpawn)
    {
        if (IsDemoMode) return false;
        night = ClampCampaignDay(night);
        if (night < TankZombieFirstNight) return false;
        int interval = night >= 20 ? 5 : 8;
        return remainingToSpawn > 0 && remainingToSpawn % interval == 0;
    }

    public static float NightSpawnInterval(int night)
    {
        if (!IsDemoMode)
        {
            night = ClampCampaignDay(night);
            return night >= FinalNight ? Night30SpawnInterval : DefaultNightSpawnInterval;
        }

        night = ClampDay(night);
        return night >= DemoNights ? DemoNight5SpawnInterval : DefaultNightSpawnInterval;
    }

    public static float ZombieAttackDamage(int night)
    {
        night = IsDemoMode ? ClampDay(night) : ClampCampaignDay(night);
        float span = IsDemoMode ? (DemoNights - 1) : 29f;
        if (span <= 0f) span = 1f;
        float t = (night - 1) / span;
        return 15f + t * 10f;
    }

    public static float ZombieMaxHealth(int night, bool tank)
    {
        return ZombieMaxHealth(night, tank ? ZombieKind.Tank : ZombieKind.Shambler);
    }

    public static float ZombieMaxHealth(int night, ZombieKind kind)
    {
        night = IsDemoMode ? ClampDay(night) : ClampCampaignDay(night);
        float shambler = 50f + (night - 1) * 2.5f;
        if (kind == ZombieKind.Sprinter) return shambler * 0.55f;
        if (kind == ZombieKind.Bruiser)
            return IsDemoMode ? DemoBruiserStatsForNight(night).maxHealth : 140f + (night - 1) * 8f;
        if (kind == ZombieKind.Tank) return 180f + (night - 1) * 8f;
        return shambler;
    }

    public static float ZombieArmorRating(int night, bool tank)
    {
        return ZombieArmorRating(night, tank ? ZombieKind.Tank : ZombieKind.Shambler);
    }

    public static float ZombieArmorRating(int night, ZombieKind kind)
    {
        night = IsDemoMode ? ClampDay(night) : ClampCampaignDay(night);
        if (kind == ZombieKind.Bruiser)
            return IsDemoMode ? DemoBruiserStatsForNight(night).armor : 16f + night * 1.5f;
        if (kind != ZombieKind.Tank) return 0f;
        return 20f + (night - TankZombieFirstNight) * 1.5f;
    }

    public static float ZombieMoveSpeed(ZombieKind kind)
    {
        if (kind == ZombieKind.Sprinter) return 5.4f;
        if (kind == ZombieKind.Bruiser) return 1.35f;
        if (kind == ZombieKind.Tank) return 1.15f;
        return 2.1f;
    }

    public static WaveSpawn[][] WavesForNight(int night)
    {
        if (IsDemoMode) return DemoWavesForNight(night);
        return CampaignWavesForNight(night);
    }

    public static WaveSpawn[][] DemoWavesForNight(int night)
    {
        night = ClampDay(night);
        switch (night)
        {
            case 1:
                return new[]
                {
                    Wave(ZombieKind.Shambler, 5),
                    Wave(ZombieKind.Shambler, 5)
                };
            case 2:
                return new[]
                {
                    Wave(ZombieKind.Shambler, 5, ZombieKind.Sprinter, 2),
                    Wave(ZombieKind.Shambler, 4, ZombieKind.Sprinter, 3)
                };
            case 3:
                return new[]
                {
                    Wave(ZombieKind.Shambler, 6, ZombieKind.Sprinter, 3),
                    Wave(ZombieKind.Shambler, 5, ZombieKind.Sprinter, 4)
                };
            case 4:
                return new[]
                {
                    Wave(ZombieKind.Shambler, 6, ZombieKind.Sprinter, 3),
                    Wave(ZombieKind.Shambler, 5, ZombieKind.Sprinter, 2, ZombieKind.Bruiser, 1),
                    Wave(ZombieKind.Shambler, 3, ZombieKind.Sprinter, 1, ZombieKind.Bruiser, 1)
                };
            default:
                return new[]
                {
                    Wave(ZombieKind.Shambler, 6, ZombieKind.Sprinter, 4),
                    Wave(ZombieKind.Shambler, 6, ZombieKind.Sprinter, 3, ZombieKind.Bruiser, 2),
                    Wave(ZombieKind.Shambler, 4, ZombieKind.Sprinter, 3, ZombieKind.Bruiser, 2)
                };
        }
    }

    public static WaveSpawn[][] CampaignWavesForNight(int night)
    {
        night = ClampCampaignDay(night);
        return new[] { Wave(ZombieKind.Shambler, ZombiesForNightCampaign(night)) };
    }

    public static int CountWaveZombies(WaveSpawn[][] waves)
    {
        if (waves == null) return 0;
        int total = 0;
        for (int w = 0; w < waves.Length; w++)
        {
            if (waves[w] == null) continue;
            for (int i = 0; i < waves[w].Length; i++)
                total += waves[w][i] != null ? waves[w][i].count : 0;
        }
        return total;
    }

    public static bool WaveContainsKind(WaveSpawn[] wave, ZombieKind kind)
    {
        if (wave == null) return false;
        for (int i = 0; i < wave.Length; i++)
            if (wave[i] != null && wave[i].kind == kind && wave[i].count > 0) return true;
        return false;
    }

    private static int ZombiesForNightCampaign(int day)
    {
        day = ClampCampaignDay(day);
        if (day >= FinalNight) return 80;
        return 4 + day * 2;
    }

    private static WaveSpawn[] Wave(ZombieKind kind, int count)
    {
        return new[] { new WaveSpawn { kind = kind, count = count } };
    }

    private static WaveSpawn[] Wave(ZombieKind a, int aCount, ZombieKind b, int bCount)
    {
        return new[]
        {
            new WaveSpawn { kind = a, count = aCount },
            new WaveSpawn { kind = b, count = bCount }
        };
    }

    private static WaveSpawn[] Wave(ZombieKind a, int aCount, ZombieKind b, int bCount, ZombieKind c, int cCount)
    {
        return new[]
        {
            new WaveSpawn { kind = a, count = aCount },
            new WaveSpawn { kind = b, count = bCount },
            new WaveSpawn { kind = c, count = cCount }
        };
    }

    public static string PlaceholderResourcePath(string meshName)
    {
        return "Gunsmith/Placeholders/" + meshName;
    }

    public const float StationLabelHeight = 0.6f;
    public const float StationLabelHideDistance = 10f;
    public const float HitmarkerHitSeconds = 0.12f;
    public const float HitmarkerKillSeconds = 0.18f;
    public const float DamageFlashSeconds = 0.2f;
    public const float ViewmodelRecoilSeconds = 0.12f;
    public const float MuzzleFlashSeconds = 0.05f;
    public const float HitSparkSeconds = 0.15f;
    public const float ZombieHitFlashSeconds = 0.08f;
    public const float PlaceholderSfxVolume = 0.65f;
    public const string StartNightBellLabel = "Start Night Bell";
    public const string YardPrepPhasePill = "YARD PREP — Place defenses [G] · Ring the Start Night Bell";
    public const string ControlsPanelText =
        "WASD — Move\n" +
        "Mouse — Look\n" +
        "LMB — Fire\n" +
        "R — Reload\n" +
        "E — Use or interact\n" +
        "G — Toggle defense placement\n" +
        "Q / Z or Scroll — Rotate defense (Yard Prep)\n" +
        "Esc — Pause\n" +
        "1–3 — Switch rack guns · 5–8 — Pick defense · T — Cycle ammo";

    public static bool SessionHasStartedPlay;
    public static bool PendingShowMainMenu;

    public static bool ShouldShowMainMenuOnLaunch()
    {
        return !SessionHasStartedPlay || PendingShowMainMenu;
    }

    public static bool MainMenuHoldsGameplay()
    {
        return ShouldShowMainMenuOnLaunch();
    }

    public static bool CustomerDirectorMayProgress(bool mainMenuHolding)
    {
        return !mainMenuHolding;
    }

    public static bool DayNightProgressionAllowed(bool mainMenuHolding)
    {
        return !mainMenuHolding;
    }

    public static void MarkPlaySessionStarted()
    {
        SessionHasStartedPlay = true;
        PendingShowMainMenu = false;
    }

    public static void MarkReturnToMainMenu()
    {
        SessionHasStartedPlay = false;
        PendingShowMainMenu = true;
    }

    public static EscapeMenuAction ResolveEscape(bool pauseVisible, bool stationUiOpen, bool victoryOrDefeat, bool mainMenuVisible)
    {
        if (mainMenuVisible) return EscapeMenuAction.None;
        if (pauseVisible) return EscapeMenuAction.ClosePause;
        if (stationUiOpen) return EscapeMenuAction.CloseStationUi;
        if (!victoryOrDefeat) return EscapeMenuAction.OpenPause;
        return EscapeMenuAction.None;
    }

    public static float TimeScaleAfterRestartOrMainMenu()
    {
        return PauseTimeScale(false);
    }

    public static bool CrosshairVisible(bool uiOpen, bool combatCapable)
    {
        return !uiOpen && combatCapable;
    }

    public static bool CombatHudCapable(bool gunEquipped, bool playerDead, bool menuOrEndOpen)
    {
        return gunEquipped && !playerDead && !menuOrEndOpen;
    }

    public static bool StationLabelVisible(float distanceMeters)
    {
        return distanceMeters <= StationLabelHideDistance;
    }

    public static float StationLabelAlpha(float distanceMeters)
    {
        if (distanceMeters >= StationLabelHideDistance) return 0f;
        if (distanceMeters <= StationLabelHideDistance * 0.7f) return 1f;
        float t = (StationLabelHideDistance - distanceMeters) / (StationLabelHideDistance * 0.3f);
        if (t < 0f) return 0f;
        if (t > 1f) return 1f;
        return t;
    }

    public static string PhasePillText(GamePhase phase, int night, int totalNights, int waveNumber, int waveCount, int zombiesLeft)
    {
        if (phase == GamePhase.YardPrep) return YardPrepPhasePill;
        if (phase != GamePhase.NightDefense) return "";
        if (waveNumber <= 0) return "";
        if (waveCount < 1) waveCount = 1;
        if (zombiesLeft < 0) zombiesLeft = 0;
        return "Night " + night + "/" + totalNights + " · Wave " + waveNumber + "/" + waveCount + " · Zombies Left: " + zombiesLeft;
    }

    public static string AmmoBadgeLabel(EnumsAmmoTypeForCost ammoType)
    {
        switch (ammoType)
        {
            case EnumsAmmoTypeForCost.HollowPoint: return "HP";
            case EnumsAmmoTypeForCost.AP: return "AP";
            case EnumsAmmoTypeForCost.Incendiary: return "INC";
            default: return "FMJ";
        }
    }

    public static string WeaponCardSlotLine(int slotNumber, string weaponName)
    {
        if (slotNumber < 1) slotNumber = 1;
        if (string.IsNullOrEmpty(weaponName)) weaponName = "Weapon";
        return "Slot " + slotNumber + " · " + weaponName;
    }

    public static string HpLabel(int current, int max)
    {
        if (max < 1) max = 1;
        if (current < 0) current = 0;
        return "HP " + current + " / " + max;
    }
}

public enum EscapeMenuAction
{
    None,
    ClosePause,
    CloseStationUi,
    OpenPause
}

public class WaveSpawn
{
    public ZombieKind kind;
    public int count;
}

public struct BruiserNightStats
{
    public int night;
    public float maxHealth;
    public float armor;
}

public enum EnumsAmmoTypeForCost
{
    FMJ,
    HollowPoint,
    AP,
    Incendiary
}
