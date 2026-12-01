using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Random = UnityEngine.Random;

namespace GunArmy
{
    public sealed class GunArmyGame : MonoBehaviour
    {
        public static GunArmyGame Instance { get; private set; }

        public const float ArenaHalfWidth = 4.5f;
        public const float ArenaHalfHeight = 8f;
        public const float WorldHalfWidth = 4.5f;
        public const float WorldHalfHeight = 8f;
        public const float BaseCircleRadius = 5.65f;
        public const float CombatRoadLength = 10.7f;
        public const float EnemySpawnExtraDistance = 0.8f;
        public const float EnemyScreenSpawnMargin = 2f;
        public static Vector2 BasePositionValue => new Vector2(0f, -BaseCircleRadius);
        public static Vector2 PlayerRespawnPosition => BasePositionValue;
        public static Vector2 PlacementCameraPosition => new Vector2(0f, -0.3f);
        public const float PlayerRespawnDelay = 3f;
        public const float PlayerRespawnInvulnerability = 2f;
        public const int TurretSlotCount = 40;
        public const int DefenseSegmentCount = 6;
        public const float BaseRadius = 1.65f;
        // The six lower battlefield cells are measured from their center to their
        // upper edge in the 720x1400 portrait background at the reference camera.
        public const float DefenseSegmentGridTopOffset = 0.74f;
        // Signed offset from the base toward the incoming lane. The battlefield wall starts
        // near Y=-4.19, so enemies stop at its upper edge before entering the weapon slots.
        public const float BaseWarningLineOffset = 1.46f;
        public const float ProjectileSpeedMultiplier = 2f;
        public const float TurretRingRadius = 3f;
        // The delivered battlefield's yellow dashed lines sit about 0.9 world units
        // either side of the road centre at the reference aspect ratio.
        public const float WorldRoadHalfWidth = 0.90f;
        public const float EnemySpawnLateralSpacing = 0.45f;
        public const float BaseThreatWarningDistance = 5.6f;
        private const float BattlefieldReferenceAspect = 720f / 1400f;
        // Slightly oversize the background so camera-edge rounding cannot expose its clear color.
        private const float BattlefieldBackgroundOverscan = 0.16f;
        private static readonly string[] VisitorBaseNames =
        {
            "星火队长", "夜巡者", "机械橙", "北境风", "蓝色彗星", "小熊炮手", "月湾旅人"
        };
        private static readonly int[] TurretColumnCounts = { 10, 10, 10, 10 };
        // Normalized offsets measured from the centers of the four square columns in the
        // delivered 2041x3969 battlefield artwork.
        private static readonly float[] TurretColumnViewportOffsets =
        {
            -0.356198f, -0.207741f, 0.200882f, 0.357668f
        };
        // Bottom-to-top row offsets measured from the centers of all ten square rows.
        private static readonly float[] TurretRowViewportOffsets =
        {
            -0.363820f, -0.285588f, -0.207609f, -0.131015f, -0.052910f,
            0.023936f, 0.101285f, 0.179516f, 0.257370f, 0.336735f
        };
        private static readonly float[] DefenseSegmentViewportOffsets =
        {
            -.401f, -.242f, -.080f, .083f, .242f, .406f
        };
        private const float DefenseSegmentRowViewportOffset = -.245f;
        public bool IsPaused => mainMenu || placingTurret || tutorialActive ||
            manualPause || interfacePause;
        public bool IsBattleInputBlocked => chestOpen || (gameUI != null && gameUI.HasBlockingInterface);
        public bool IsMainMenu => mainMenu;
        public bool IsChestOpen => chestOpen;
        public bool IsTutorialActive => tutorialActive;
        public bool IsManuallyPaused => manualPause;
        public bool IsInterfacePaused => interfacePause;
        public long Coins => SaveData != null ? SaveData.Coins : 0L;
        public int Kills => kills;
        public int RemainingEnemyCount
        {
            get
            {
                var remaining = 0;
                for (var index = 0; index < GunArmyEnemy.Active.Count; index++)
                {
                    var enemy = GunArmyEnemy.Active[index];
                    if (enemy != null && enemy.gameObject.activeInHierarchy)
                    {
                        remaining++;
                    }
                }
                return remaining;
            }
        }
        public int RemainingWaveEnemyCount
        {
            get
            {
                if (currentLevelPlan.Level <= 0)
                {
                    return RemainingEnemyCount;
                }

                return RemainingEnemyCount + pendingEnemySpawns.Count + CountUnreleasedBatchUnits();
            }
        }
        public float ElapsedTime => elapsedTime;
        public float RemainingTime => currentLevelPlan.Level <= 0 ? 0f :
            Mathf.Max(0f, currentLevelPlan.TargetDurationMax - waveTimer);
        public float CurrentWaveElapsedTime => waveTimer;
        public int CurrentBatch => Mathf.Clamp(nextBatchIndex, 0, currentLevelPlan.BatchCount);
        public int TotalBatches => currentLevelPlan.BatchCount;
        public GunArmyLevelPlan CurrentLevelPlan => currentLevelPlan;
        public float RespawnRemaining => Mathf.Max(0f, respawnTimer);
        public bool IsPlayerAlive => player != null && player.IsAlive;
        public Vector2 BasePosition => activeBasePosition;

        internal bool TryGetCoinCollectionTarget(Vector3 coinPosition, out Vector3 target)
        {
            target = coinPosition;
            if (gameCamera == null || gameUI == null || !gameUI.TryGetCoinIconScreenPoint(out var pixel))
                return false;
            var depth = gameCamera.WorldToScreenPoint(coinPosition).z;
            target = gameCamera.ScreenToWorldPoint(new Vector3(pixel.x, pixel.y, depth));
            return true;
        }
        // Upper edge of the delivered wall, above the six weapon cells.
        public const float DefenseWallViewportY = 0.37f;
        public const float DefenseWallHeightPerWidth = DefenseWallViewportY * 1280f / 720f;
        public const float AttackAreaTopViewportY = 0.90f;

        public static bool TryGetVisibleAttackArea(out Rect area)
        {
            return TryGetVisibleAttackArea(Camera.main, Screen.safeArea, out area);
        }

        public static bool TryGetVisibleAttackArea(Camera camera, Rect safeArea, out Rect area)
        {
            area = default;
            if (camera == null || !camera.orthographic) return false;
            var pixels = camera.pixelRect;
            if (safeArea.width <= 0f || safeArea.height <= 0f) safeArea = pixels;
            var left = Mathf.Max(pixels.xMin, safeArea.xMin);
            var right = Mathf.Min(pixels.xMax, safeArea.xMax);
            var bottom = Mathf.Max(pixels.yMin, safeArea.yMin);
            var top = Mathf.Min(pixels.yMax, safeArea.yMax);
            if (right <= left || top <= bottom) return false;
            var height = top - bottom;
            // The extra map above the 720 x 1280 battlefield is an approach lane.
            // A shorter safe viewport can reduce the combat region, never extend it.
            var referenceHeight = (right - left) * (1280f / 720f);
            var attackTop = bottom + Mathf.Min(height, referenceHeight) * AttackAreaTopViewportY;
            var distance = Mathf.Abs(camera.transform.position.z);
            var minimum = camera.ScreenToWorldPoint(new Vector3(left,
                bottom + (right - left) * DefenseWallHeightPerWidth, distance));
            var maximum = camera.ScreenToWorldPoint(new Vector3(right, attackTop, distance));
            area = Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
            return area.width > 0f && area.height > 0f;
        }

        public float DefenseWallY
        {
            get
            {
                var camera = Camera.main;
                if (camera == null) return ArenaHalfHeight * (DefenseWallViewportY * 2f - 1f);
                if (TryGetVisibleAttackArea(camera, Screen.safeArea, out var area)) return area.yMin;
                return ArenaHalfHeight * (DefenseWallViewportY * 2f - 1f);
            }
        }
        public int ActiveBaseIndex => activeBaseIndex;
        public int OccupiedTurretSlots => SaveData?.Turrets?.Count ?? 0;
        public int DeployedTurretCount => turrets.Count;
        public int FreeTurretSlots => Mathf.Max(0, TurretSlotCount - OccupiedTurretSlots);
        public bool HasFreeTurretSlot => OccupiedTurretSlots < TurretSlotCount;
        public bool IsBaseUnderThreat
        {
            get
            {
                var warningDistanceSquared = BaseThreatWarningDistance * BaseThreatWarningDistance;
                for (var index = 0; index < GunArmyEnemy.Active.Count; index++)
                {
                    var enemy = GunArmyEnemy.Active[index];
                    if (enemy != null && enemy.gameObject.activeInHierarchy &&
                        ((Vector2)enemy.transform.position - BasePositionValue).sqrMagnitude <= warningDistanceSquared)
                    {
                        return true;
                    }
                }
                return false;
            }
        }
        public bool IsPlacingTurret => placingTurret;
        public int PlacementPreviewSlot => placementPreviewSlot;
        public bool PlacementPreviewOccupied => placementPreviewSlot >= 0 && IsSlotOccupied(placementPreviewSlot);
        public long PendingTurretPrice => placingTurret
            ? GunArmyProgression.GetOfferPrice(pendingTurretWeapon, pendingTurretQuality)
            : 0L;
        public bool CanConfirmTurretPlacement => placingTurret && placementPreviewSlot >= 0 &&
            !PlacementPreviewOccupied && Coins >= PendingTurretPrice;
        public string PlacementStatusText
        {
            get
            {
                if (placementPreviewSlot < 0)
                {
                    return $"点击选择高亮空槽，再点确认放置\n剩余空槽 {FreeTurretSlots}";
                }

                return PlacementPreviewOccupied
                    ? $"槽位 {placementPreviewSlot + 1:00} 已占用，请重新选择空槽\n剩余空槽 {FreeTurretSlots}"
                    : $"已选槽位 {placementPreviewSlot + 1:00} · {GunArmyProgression.RarityName(pendingTurretWeapon.Rarity)} 稀有度：{GunArmyProgression.QualityName(pendingTurretQuality)} {pendingTurretWeapon.DisplayName}\n点击确认放置 · 剩余空槽 {FreeTurretSlots}";
            }
        }
        public float TotalTurretDps
        {
            get
            {
                var total = 0f;
                for (var index = 0; index < turrets.Count; index++)
                {
                    if (turrets[index] != null) total += turrets[index].Dps;
                }
                return total;
            }
        }
        public GunArmyPlayer Player => player;
        public GunArmySaveData SaveData { get; private set; }
        public GunArmyBalanceConfig Balance { get; private set; }
        public GunArmyFeedback Feedback { get; private set; }
        public GunArmyNetworkClient NetworkClient { get; private set; }
        public int CurrentWave => currentWave;
        public bool CanRebirth => SaveData != null && SaveData.RebirthUnlocked &&
            currentWave >= 21;
        public bool ShouldShowRebirthGuide => CanRebirth && !SaveData.RebirthGuideShown;
        public long RebirthCoinReward => SaveData == null ? 0L :
            GunArmyProgression.RebirthReward(currentWave, SaveData);
        public float RebirthMultiplierAfter => SaveData == null ? 1f :
            SaveData.CoinMultiplier + currentWave * 0.1f;
        public long PendingOfflineReward { get; private set; }
        public int PendingOfflineMinutes { get; private set; }
        public bool OfflineRewardAdPending => offlineRewardAdPending;
        public static Vector2 HomeChestPosition => BasePositionValue -
            GetBaseOutwardDirection(BasePositionValue) * 0.25f;
        public float DistanceToHomeChest => 0f;
        public bool IsNearHomeChest => true;
        public GunArmyVisitorBaseData NearestVisitorBase { get; private set; }
        public IReadOnlyList<GunArmyVisitorBase> VisitorBases => visitorBases;

        private GunArmyPlayer player;
        private readonly List<GunArmyTurret> turrets = new List<GunArmyTurret>();
        private readonly List<GunArmyVisitorBase> visitorBases = new List<GunArmyVisitorBase>();
        private readonly Dictionary<string, GunArmyRemotePlayerAvatar> remotePlayerAvatars =
            new Dictionary<string, GunArmyRemotePlayerAvatar>();
        private readonly GameObject[] worldRegionVisuals = new GameObject[8];
        private readonly GameObject[] worldRoadVisuals = new GameObject[8];
        private readonly GameObject[] enemyGateVisuals = new GameObject[8];
        private readonly GameObject[,] roadArrowVisuals = new GameObject[8, 5];
        private Vector2 activeBasePosition = new Vector2(0f, -BaseCircleRadius);
        private int activeBaseIndex;
        private GameObject defenseRingRoot;
        private GameObject baseWarningLineRoot;
        private GameObject baseCoreObject;
        private GameObject homeChestObject;
        private GameObject arenaFloor;
        private float elapsedTime;
        private float spawnTimer = 0.8f;
        private float batchTimer;
        private float waveTimer;
        private float respawnTimer;
        private int currentWave = 1;
        private int kills;
        private bool chestOpen;
        private bool chestMakeupAdPending;
        private bool offlineRewardAdPending;
        private bool mainMenu = true;
        private bool tutorialActive;
        private bool manualPause;
        private bool interfacePause;
        private bool placingTurret;
        private int placementPreviewSlot = -1;
        private WeaponData pendingTurretWeapon;
        private WeaponQuality pendingTurretQuality;
        private GunArmyLevelPlan currentLevelPlan;
        private readonly Queue<ScheduledEnemy> pendingEnemySpawns = new Queue<ScheduledEnemy>();
        private readonly List<List<ScheduledEnemy>> levelBatches = new List<List<ScheduledEnemy>>();
        private int nextBatchIndex;
        private int nextEnemyArtVariant;
        private int nextNormalSpawnPoint;
        private long levelBaseCoinsEarned;
        private long levelAdjustedCoinsCredited;
        private Camera gameCamera;
        private float battlefieldLayoutAspect = -1f;
        private float shakeTimer;
        private float shakeIntensity;
        private WeaponData chestOffer = WeaponCatalog.Pistol;
        private WeaponQuality chestOfferQuality;
        private bool chestOfferRequiresReveal;
        private GunArmyUI gameUI;

        private readonly struct ScheduledEnemy
        {
            public readonly EnemyType Type;
            public readonly GunArmyEnemyBalanceClass BalanceClass;
            public readonly int SpawnPointIndex;
            public readonly int VariantSeed;
            public readonly GunArmyEnemyTheme Theme;

            public ScheduledEnemy(EnemyType type, GunArmyEnemyBalanceClass balanceClass, int spawnPointIndex,
                int variantSeed, GunArmyEnemyTheme theme)
            {
                Type = type;
                BalanceClass = balanceClass;
                SpawnPointIndex = spawnPointIndex;
                VariantSeed = variantSeed;
                Theme = theme;
            }
        }

        private void Awake()
        {
            Instance = this;
            GunArmyPool.Reset();
            GunArmyEnemy.Active.Clear();
            Time.timeScale = 1f;
            Screen.orientation = ScreenOrientation.Portrait;
            Balance = GunArmyBalanceConfig.LoadOrCreateRuntimeDefault();
            GunArmyPlatformService.Initialize();
            SaveData = GunArmySave.Load();
            currentWave = Mathf.Max(1, SaveData.CurrentWave);
            PendingOfflineReward = SaveData.PendingOfflineReward;
            PendingOfflineMinutes = SaveData.PendingOfflineMinutes;
            SettleOfflineReward(DateTime.UtcNow, false);
            RefreshOnlineRewardDay(DateTime.UtcNow);
            GunArmyPerformance.Apply(SaveData.LowPerformanceMode);
            NetworkClient = gameObject.AddComponent<GunArmyNetworkClient>();
            NetworkClient.Initialize();
            Feedback = gameObject.AddComponent<GunArmyFeedback>();
            Feedback.Initialize(SaveData);
            BuildArena();
            BuildSavedTurrets();
            SyncNetworkProfile();
            gameUI = gameObject.AddComponent<GunArmyUI>();
            gameUI.Initialize(this);
            StartRun();
            StartCoroutine(WarmEnemyArtwork());
        }

#if UNITY_EDITOR
        private void OnEnable()
        {
            // A Play Mode script reload clears statics and calls OnEnable again without rerunning Awake.
            if (SaveData == null) return;
            Instance = this;
            if (GunArmyPlatformService.Current == null)
                GunArmyPlatformService.Initialize();
        }
#endif

        private IEnumerator WarmEnemyArtwork()
        {
            yield return null;
            yield return GunArmyArtifactArt.PreloadEnemiesAsync();
        }

        private void BuildArena()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
            }

            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.rect = new Rect(0f, 0f, 1f, 1f);
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.backgroundColor = new Color(0.035f, 0.055f, 0.08f);
            gameCamera = camera;

            // The delivered battlefield is a full-screen portrait illustration.
            var floorSize = GetBattlefieldFloorSize(camera);
            arenaFloor = GunArmyVisuals.CreateBlock(
                "Arena Floor",
                Vector3.zero,
                floorSize,
                new Color(0.08f, 0.12f, 0.16f),
                -10,
                transform);
            GunArmyVisuals.ApplyArtworkToArea(arenaFloor, GunArmyArt.BattleDesert, floorSize, Color.white);
            battlefieldLayoutAspect = camera.aspect;

            BuildWorldRegionsAndRoads();

            CreateBorder(new Vector2(0f, WorldHalfHeight + 0.2f), new Vector2(WorldHalfWidth * 2f + 0.8f, 0.16f));
            CreateBorder(new Vector2(0f, -WorldHalfHeight - 0.2f), new Vector2(WorldHalfWidth * 2f + 0.8f, 0.16f));
            CreateBorder(new Vector2(WorldHalfWidth + 0.2f, 0f), new Vector2(0.16f, WorldHalfHeight * 2f + 0.6f));
            CreateBorder(new Vector2(-WorldHalfWidth - 0.2f, 0f), new Vector2(0.16f, WorldHalfHeight * 2f + 0.6f));

            defenseRingRoot = new GameObject("Base Defense Ring");
            defenseRingRoot.transform.SetParent(transform);
            defenseRingRoot.transform.position = BasePositionValue;
            for (var index = 0; index < 72; index++)
            {
                var angle = index * Mathf.PI * 2f / 72f;
                var point = BasePositionValue + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * BaseRadius;
                GunArmyVisuals.CreateBlock("Base Ring", point, new Vector2(0.17f, 0.17f),
                    new Color(0.15f, 0.78f, 0.92f, 0.9f), 2, defenseRingRoot.transform);
            }
            defenseRingRoot.AddComponent<GunArmyBaseThreatPulse>().Configure();
            CreateBaseWarningLine();
            baseCoreObject = GunArmyVisuals.CreateBlock(
                "Base Core",
                BasePositionValue,
                new Vector2(1.05f, 1.05f),
                new Color(0.12f, 0.58f, 0.7f),
                3,
                transform);
            homeChestObject = GunArmyVisuals.CreateBlock("Home Base Chest", HomeChestPosition,
                new Vector2(0.86f, 0.68f), new Color(0.95f, 0.42f, 0.9f), 5, transform);
            GunArmyVisuals.ApplyArtwork(homeChestObject, GunArmyArt.Chest, 1.1f, Color.white);
            homeChestObject.AddComponent<GunArmyHomeChestIndicator>().Configure();

            HideLegacyArenaDecorations();
        }

        private void HideLegacyArenaDecorations()
        {
            // Keep the base and road logic while hiding the old neon decorations.
            worldRegionVisuals[0]?.SetActive(false);
            worldRoadVisuals[0]?.SetActive(false);
            enemyGateVisuals[0]?.SetActive(false);
            for (var index = 0; index < 5; index++)
                roadArrowVisuals[0, index]?.SetActive(false);
            defenseRingRoot?.SetActive(false);
            baseWarningLineRoot?.SetActive(false);
            baseCoreObject?.SetActive(false);
            homeChestObject?.SetActive(false);
        }

        private void CreateBaseWarningLine()
        {
            var outward = GetBaseOutwardDirection(BasePositionValue);
            baseWarningLineRoot = new GameObject("Base Warning Line");
            baseWarningLineRoot.transform.SetParent(transform);
            baseWarningLineRoot.transform.position = BasePositionValue + outward * BaseWarningLineOffset;
            baseWarningLineRoot.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg);

            var normalColor = new Color(1f, 0.74f, 0.12f, 0.9f);
            CreateRoadBar("Warning Line Beam", baseWarningLineRoot.transform,
                new Vector2(0f, -WorldRoadHalfWidth * 0.92f), new Vector2(0f, WorldRoadHalfWidth * 0.92f),
                0.16f, normalColor, 4);
            CreateRoadBar("Warning Line Edge A", baseWarningLineRoot.transform,
                new Vector2(-0.15f, -WorldRoadHalfWidth * 0.96f), new Vector2(0.15f, -WorldRoadHalfWidth * 0.96f),
                0.24f, normalColor, 4);
            CreateRoadBar("Warning Line Edge B", baseWarningLineRoot.transform,
                new Vector2(-0.15f, WorldRoadHalfWidth * 0.96f), new Vector2(0.15f, WorldRoadHalfWidth * 0.96f),
                0.24f, normalColor, 4);
            baseWarningLineRoot.AddComponent<GunArmyWarningLinePulse>().Configure();
        }

        private void BuildWorldRegionsAndRoads()
        {
            worldRegionVisuals[0] = GunArmyVisuals.CreateBlock("Personal Base Region", BasePositionValue,
                new Vector2(WorldHalfWidth * 2f, 4.4f), new Color(0.08f, 0.26f, 0.34f, 0.2f), -9, transform);
            CreateCombatRoad(0, BasePositionValue);
            RefreshRoadOwnershipVisuals();
        }

        private void CreateCombatRoad(int index, Vector2 basePosition)
        {
            var direction = GetBaseOutwardDirection(basePosition);
            var midpoint = basePosition + direction * (CombatRoadLength * 0.5f);
            var road = GunArmyVisuals.CreateBlock($"World Road {index + 1}", midpoint,
                new Vector2(CombatRoadLength, WorldRoadHalfWidth * 2f),
                new Color(0.18f, 0.58f, 0.7f, 0.3f), -8, transform);
            worldRoadVisuals[index] = road;
            road.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            CreateEnemyGate(index, basePosition, direction);
            for (var arrowIndex = 0; arrowIndex < 5; arrowIndex++)
            {
                CreateRoadFlowArrow(index, arrowIndex, basePosition, direction);
            }
        }

        private void CreateEnemyGate(int roadIndex, Vector2 basePosition, Vector2 outward)
        {
            var gateRoot = new GameObject($"Enemy Gate {roadIndex + 1}");
            gateRoot.transform.SetParent(transform);
            gateRoot.transform.position = basePosition + outward * (CombatRoadLength - 0.35f);
            gateRoot.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg);
            enemyGateVisuals[roadIndex] = gateRoot;
            var homeRoad = true;
            var color = new Color(1f, 0.25f, 0.48f, 0.82f);
            CreateRoadBar("Enemy Gate Beam", gateRoot.transform,
                new Vector2(0f, -WorldRoadHalfWidth * 0.82f),
                new Vector2(0f, WorldRoadHalfWidth * 0.82f), 0.16f, color, -6);
            CreateRoadBar("Enemy Gate Pylon Left", gateRoot.transform,
                new Vector2(-0.3f, -WorldRoadHalfWidth * 0.9f),
                new Vector2(0.3f, -WorldRoadHalfWidth * 0.9f), 0.3f, color, -6);
            CreateRoadBar("Enemy Gate Pylon Right", gateRoot.transform,
                new Vector2(-0.3f, WorldRoadHalfWidth * 0.9f),
                new Vector2(0.3f, WorldRoadHalfWidth * 0.9f), 0.3f, color, -6);
            gateRoot.AddComponent<GunArmyVisualPulse>().Configure(homeRoad ? 0.045f : 0.02f, 2.8f);
        }

        private void CreateRoadFlowArrow(int roadIndex, int arrowIndex, Vector2 basePosition, Vector2 outward)
        {
            var arrowRoot = new GameObject($"Road Flow Arrow {roadIndex + 1}-{arrowIndex + 1}");
            arrowRoot.transform.SetParent(transform);
            arrowRoot.transform.position = basePosition + outward * (2.35f + arrowIndex * 1.62f);
            arrowRoot.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg);
            roadArrowVisuals[roadIndex, arrowIndex] = arrowRoot;
            var color = new Color(0.3f, 0.95f, 1f, 0.72f);
            CreateRoadBar("Arrow Shaft", arrowRoot.transform, new Vector2(0.38f, 0f),
                new Vector2(-0.18f, 0f), 0.1f, color, -6);
            CreateRoadBar("Arrow Head A", arrowRoot.transform, new Vector2(0.12f, 0.3f),
                new Vector2(-0.3f, 0f), 0.1f, color, -6);
            CreateRoadBar("Arrow Head B", arrowRoot.transform, new Vector2(0.12f, -0.3f),
                new Vector2(-0.3f, 0f), 0.1f, color, -6);
            arrowRoot.AddComponent<GunArmyRoadFlow>().Configure(color, arrowIndex * 0.18f,
                roadIndex == 0 ? 0.78f : 0.25f);
        }

        private void RefreshRoadOwnershipVisuals()
        {
            for (var baseIndex = 0; baseIndex < 1; baseIndex++)
            {
                var isHome = baseIndex == activeBaseIndex;
                GunArmyVisuals.SetColor(worldRegionVisuals[baseIndex], isHome
                    ? new Color(0.08f, 0.42f, 0.54f, 0.18f)
                    : new Color(0.18f, 0.36f, 0.46f, 0.08f));
                GunArmyVisuals.SetColor(worldRoadVisuals[baseIndex], isHome
                    ? new Color(0.18f, 0.58f, 0.7f, 0.3f)
                    : new Color(0.14f, 0.34f, 0.42f, 0.18f));
                SetVisualTreeColor(enemyGateVisuals[baseIndex], isHome
                    ? new Color(1f, 0.25f, 0.48f, 0.82f)
                    : new Color(0.25f, 0.62f, 0.74f, 0.24f));
                enemyGateVisuals[baseIndex]?.GetComponent<GunArmyVisualPulse>()?.Configure(
                    isHome ? 0.045f : 0.02f, 2.8f);
                for (var arrowIndex = 0; arrowIndex < 5; arrowIndex++)
                {
                    var arrow = roadArrowVisuals[baseIndex, arrowIndex];
                    var arrowColor = isHome
                        ? new Color(0.3f, 0.95f, 1f, 0.72f)
                        : new Color(0.25f, 0.7f, 0.82f, 0.2f);
                    SetVisualTreeColor(arrow, arrowColor);
                    arrow?.GetComponent<GunArmyRoadFlow>()?.SetAppearance(arrowColor,
                        isHome ? 0.78f : 0.25f);
                }
            }
        }

        private static void SetVisualTreeColor(GameObject root, Color color)
        {
            if (root == null) return;
            var renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (var index = 0; index < renderers.Length; index++) renderers[index].color = color;
        }

        private static void CreateRoadBar(string name, Transform parent, Vector2 start, Vector2 end,
            float thickness, Color color, int sortingOrder)
        {
            var delta = end - start;
            var bar = GunArmyVisuals.CreateBlock(name, parent.position, Vector2.one, color, sortingOrder, parent);
            bar.transform.localPosition = (start + end) * 0.5f;
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            bar.transform.localScale = new Vector3(delta.magnitude, thickness, 1f);
        }

        public static Vector2 GetBaseRingPosition(int baseIndex)
        {
            return BasePositionValue;
        }

        public static Vector2 GetBaseOutwardDirection(Vector2 basePosition)
        {
            return Vector2.up;
        }

        public static float GetEnemyActionHalfWidth(float radius = 0f)
        {
            var camera = Camera.main;
            var visibleHalfWidth = camera != null && camera.orthographic
                ? camera.orthographicSize * camera.aspect
                : ArenaHalfWidth;
            return Mathf.Max(0.5f, visibleHalfWidth - Mathf.Max(0f, radius));
        }

        public static Vector2 GetTurretSlotPosition(int slotIndex)
        {
            return GetTurretSlotPosition(slotIndex, BasePositionValue);
        }

        // Retained for legacy saves and visitor-base previews; the local battlefield uses six defense segments.
        public static Vector2 GetTurretSlotPosition(int slotIndex, Vector2 basePosition)
        {
            slotIndex = Mathf.Clamp(slotIndex, 0, TurretSlotCount - 1);
            var column = 0;
            var row = slotIndex;
            while (column < TurretColumnCounts.Length - 1 && row >= TurretColumnCounts[column])
            {
                row -= TurretColumnCounts[column];
                column++;
            }

            var camera = Camera.main;
            var halfHeight = camera != null && camera.orthographic
                ? camera.orthographicSize
                : ArenaHalfHeight;
            var aspect = camera != null && camera.aspect > 0.01f
                ? camera.aspect
                : BattlefieldReferenceAspect;
            var halfWidth = halfHeight * aspect;
            var artworkPosition = new Vector2(
                TurretColumnViewportOffsets[column] * halfWidth * 2f,
                TurretRowViewportOffsets[row] * halfHeight * 2f);
            return artworkPosition + (basePosition - BasePositionValue);
        }

        public static Vector2 GetDefenseSegmentPosition(int segmentIndex)
        {
            return GetDefenseSegmentPosition(segmentIndex, BasePositionValue);
        }

        public static Vector2 GetDefenseSegmentPosition(int segmentIndex, Vector2 basePosition)
        {
            segmentIndex = Mathf.Clamp(segmentIndex, 0, DefenseSegmentCount - 1);
            var camera = Camera.main;
            var halfHeight = camera != null && camera.orthographic
                ? camera.orthographicSize
                : ArenaHalfHeight;
            var aspect = camera != null && camera.aspect > 0.01f
                ? camera.aspect
                : BattlefieldReferenceAspect;
            var halfWidth = halfHeight * aspect;
            var artworkPosition = new Vector2(
                DefenseSegmentViewportOffsets[segmentIndex] * halfWidth * 2f,
                DefenseSegmentRowViewportOffset * halfHeight * 2f);
            return artworkPosition + (basePosition - BasePositionValue);
        }

        private void BuildVisitorBases()
        {
            ClearVisitorBases();
            if (NetworkClient != null && NetworkClient.State == GunArmyNetworkState.Joined)
            {
                for (var index = 0; index < NetworkClient.RoomPlayers.Count; index++)
                {
                    var roomPlayer = NetworkClient.RoomPlayers[index];
                    if (roomPlayer.playerId == NetworkClient.PlayerId || roomPlayer.baseIndex < 0 ||
                        roomPlayer.baseIndex >= 8) continue;
                    var data = new GunArmyVisitorBaseData
                    {
                        PlayerId = roomPlayer.playerId,
                        PlayerName = roomPlayer.displayName,
                        Character = (GunArmyCharacter)Mathf.Clamp(roomPlayer.character, 0, 1),
                        Position = GetBaseRingPosition(roomPlayer.baseIndex),
                        BaseIndex = roomPlayer.baseIndex,
                        Wave = Mathf.Max(1, roomPlayer.wave),
                        TotalDps = Mathf.Max(0f, roomPlayer.totalDps),
                        DisplayTurretCount = Mathf.Clamp(roomPlayer.displayTurretCount, 0, DefenseSegmentCount)
                    };
                    visitorBases.Add(GunArmyVisitorBase.Create(data, transform, roomPlayer.baseIndex));
                }
                return;
            }

            for (var baseIndex = 1; baseIndex < 8; baseIndex++)
            {
                var nameIndex = baseIndex - 1;
                var data = new GunArmyVisitorBaseData
                {
                    PlayerId = $"offline-visitor-{baseIndex:00}",
                    PlayerName = VisitorBaseNames[nameIndex],
                    Character = nameIndex % 2 == 0 ? GunArmyCharacter.Female : GunArmyCharacter.Male,
                    Position = GetBaseRingPosition(baseIndex),
                    BaseIndex = baseIndex,
                    Wave = 4 + nameIndex * 3,
                    TotalDps = 95f + nameIndex * 72.5f,
                    DisplayTurretCount = 3 + nameIndex
                };
                visitorBases.Add(GunArmyVisitorBase.Create(data, transform, baseIndex));
            }
        }

        private void ClearVisitorBases()
        {
            for (var index = 0; index < visitorBases.Count; index++)
            {
                if (visitorBases[index] == null) continue;
                visitorBases[index].gameObject.SetActive(false);
                Destroy(visitorBases[index].gameObject);
            }
            visitorBases.Clear();
            NearestVisitorBase = null;
        }

        private void OnNetworkRoomChanged()
        {
            if (NetworkClient == null || NetworkClient.State != GunArmyNetworkState.Joined ||
                !NetworkClient.HasBaseAssignment)
            {
                ClearRemotePlayerAvatars();
                return;
            }

            ApplyAssignedBase(NetworkClient.AssignedBaseIndex);
            BuildVisitorBases();
            RefreshRemotePlayerAvatars();
            gameUI?.RefreshNetworkWorld();
        }

        private void RefreshRemotePlayerAvatars()
        {
            var activeIds = new HashSet<string>();
            for (var index = 0; index < NetworkClient.RoomPlayers.Count; index++)
            {
                var roomPlayer = NetworkClient.RoomPlayers[index];
                if (roomPlayer.playerId == NetworkClient.PlayerId) continue;
                activeIds.Add(roomPlayer.playerId);
                if (!remotePlayerAvatars.TryGetValue(roomPlayer.playerId, out var avatar) || avatar == null)
                {
                    remotePlayerAvatars[roomPlayer.playerId] =
                        GunArmyRemotePlayerAvatar.Create(roomPlayer, transform);
                }
                else
                {
                    avatar.ApplySnapshot(roomPlayer);
                }
            }

            var removedIds = new List<string>();
            foreach (var pair in remotePlayerAvatars)
            {
                if (!activeIds.Contains(pair.Key)) removedIds.Add(pair.Key);
            }
            for (var index = 0; index < removedIds.Count; index++)
            {
                var playerId = removedIds[index];
                if (remotePlayerAvatars.TryGetValue(playerId, out var avatar) && avatar != null)
                    Destroy(avatar.gameObject);
                remotePlayerAvatars.Remove(playerId);
            }
        }

        private void OnRemotePlayerStateChanged(GunArmyNetworkPlayer state)
        {
            if (state == null || state.playerId == NetworkClient.PlayerId) return;
            if (remotePlayerAvatars.TryGetValue(state.playerId, out var avatar) && avatar != null)
            {
                avatar.ApplySnapshot(state);
            }
        }

        private void ClearRemotePlayerAvatars()
        {
            foreach (var avatar in remotePlayerAvatars.Values)
            {
                if (avatar != null) Destroy(avatar.gameObject);
            }
            remotePlayerAvatars.Clear();
        }

        private void ApplyAssignedBase(int baseIndex)
        {
            baseIndex = Mathf.Clamp(baseIndex, 0, 7);
            if (baseIndex == activeBaseIndex) return;

            activeBaseIndex = baseIndex;
            activeBasePosition = GetBaseRingPosition(baseIndex);
            if (defenseRingRoot != null) defenseRingRoot.transform.position = activeBasePosition;
            if (baseCoreObject != null) baseCoreObject.transform.position = activeBasePosition;
            if (homeChestObject != null) homeChestObject.transform.position = HomeChestPosition;
            if (baseWarningLineRoot != null)
            {
                var outward = GetBaseOutwardDirection(activeBasePosition);
                baseWarningLineRoot.transform.position = activeBasePosition + outward * BaseWarningLineOffset;
                baseWarningLineRoot.transform.rotation = Quaternion.Euler(0f, 0f,
                    Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg);
            }
            for (var index = 0; index < turrets.Count; index++)
            {
                if (turrets[index] != null)
                    turrets[index].SetDefenseSegment(index,
                        GetDefenseSegmentPosition(index, activeBasePosition));
            }

            ClearActiveEnemies();
            BeginCurrentWave();
            if (player != null)
            {
                respawnTimer = 0f;
                player.gameObject.SetActive(true);
                player.Respawn(PlayerRespawnPosition, 0f);
            }
            RefreshRoadOwnershipVisuals();

        }

        private void SyncNetworkProfile()
        {
            NetworkClient?.UpdateLocalProfile(SaveData.Character, CurrentWave, TotalTurretDps,
                DeployedTurretCount);
        }

        public bool IsWeaponEquipped(WeaponType weaponType)
        {
            if (SaveData?.Turrets == null) return false;
            for (var index = 0; index < SaveData.Turrets.Count; index++)
            {
                if (SaveData.Turrets[index] != null && SaveData.Turrets[index].Type == weaponType)
                    return true;
            }

            return false;
        }

        public bool TryEquipWeapon(WeaponType weaponType)
        {
            if (SaveData == null || SaveData.Turrets == null || IsWeaponEquipped(weaponType))
                return false;

            var progress = GunArmyProgression.FindOrCreate(SaveData.WeaponCollection, weaponType);
            if (!progress.Unlocked || SaveData.Turrets.Count >= DefenseSegmentCount)
                return false;

            SaveData.Turrets.Add(new GunArmyTurretPlacementData
            {
                SlotIndex = WeaponCatalog.GetFixedSlotIndex(weaponType),
                Type = weaponType,
                Quality = progress.Quality
            });
            RebuildDeployedTurrets();
            GunArmySave.Save(SaveData);
            SyncNetworkProfile();
            Feedback?.Play(GunArmySound.Click);
            gameUI?.RefreshState();
            return true;
        }

        public bool TryUnequipWeapon(WeaponType weaponType)
        {
            if (SaveData?.Turrets == null) return false;
            for (var index = SaveData.Turrets.Count - 1; index >= 0; index--)
            {
                var turret = SaveData.Turrets[index];
                if (turret == null || turret.Type != weaponType) continue;
                SaveData.Turrets.RemoveAt(index);
                RebuildDeployedTurrets();
                GunArmySave.Save(SaveData);
                SyncNetworkProfile();
                Feedback?.Play(GunArmySound.Click);
                gameUI?.RefreshState();
                return true;
            }

            return false;
        }

        public bool IsOnWorldRoad(Vector2 position)
        {
            var maximumDistance = GetEnemyActionHalfWidth() * GetEnemyActionHalfWidth();
            for (var index = 0; index < 8; index++)
            {
                if (IsOnCombatRoad(position, GetBaseRingPosition(index), maximumDistance)) return true;
            }
            return false;
        }

        public static Vector2 ClampEnemyToRoad(Vector2 position, float radius)
        {
            var outward = GetBaseOutwardDirection(BasePositionValue);
            var lateral = new Vector2(-outward.y, outward.x);
            var offset = position - BasePositionValue;
            var forwardDistance = Vector2.Dot(offset, outward);
            var lateralDistance = Vector2.Dot(offset, lateral);
            var maximumLateralDistance = GetEnemyActionHalfWidth(radius);
            lateralDistance = Mathf.Clamp(lateralDistance, -maximumLateralDistance, maximumLateralDistance);
            return BasePositionValue + outward * forwardDistance + lateral * lateralDistance;
        }

        private static bool IsOnCombatRoad(Vector2 position, Vector2 basePosition, float maximumDistance)
        {
            var end = basePosition + GetBaseOutwardDirection(basePosition) * CombatRoadLength;
            return SqrDistanceToSegment(position, basePosition, end) <= maximumDistance;
        }

        public string GetWorldRegionName(Vector2 position)
        {
            if (position.sqrMagnitude <= 9.5f * 9.5f)
            {
                return "中央公共区域";
            }

            if ((position - BasePositionValue).sqrMagnitude <= 3.4f * 3.4f)
            {
                return "自己的基地";
            }

            for (var index = 0; index < visitorBases.Count; index++)
            {
                var visitor = visitorBases[index].Data;
                if ((position - visitor.Position).sqrMagnitude <= 3.4f * 3.4f)
                {
                    return $"{visitor.PlayerName}领地";
                }
            }

            if (IsOnWorldRoad(position)) return "基地防守道路";
            if (Mathf.Abs(position.x) > Mathf.Abs(position.y)) return position.x >= 0f ? "东部荒原" : "西部荒原";
            return position.y >= 0f ? "北部荒原" : "南部荒原";
        }

        private static float SqrDistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            var segment = end - start;
            var lengthSquared = segment.sqrMagnitude;
            if (lengthSquared <= 0.0001f) return (point - start).sqrMagnitude;
            var amount = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared);
            return (point - (start + segment * amount)).sqrMagnitude;
        }

        private void BuildSavedTurrets()
        {
            RebuildDeployedTurrets();
        }

        private void RebuildDeployedTurrets()
        {
            for (var index = 0; index < turrets.Count; index++)
            {
                if (turrets[index] != null)
                {
                    turrets[index].gameObject.SetActive(false);
                    Destroy(turrets[index].gameObject);
                }
            }
            turrets.Clear();

            if (SaveData == null || SaveData.Turrets == null) return;

            var rankedTurrets = new List<GunArmyTurretPlacementData>(SaveData.Turrets);
            rankedTurrets.Sort((left, right) =>
            {
                var leftDps = GunArmyProgression.GetDps(WeaponCatalog.Get(left.Type),
                    GunArmyProgression.FindOrCreate(SaveData.WeaponCollection, left.Type));
                var rightDps = GunArmyProgression.GetDps(WeaponCatalog.Get(right.Type),
                    GunArmyProgression.FindOrCreate(SaveData.WeaponCollection, right.Type));
                var dpsOrder = rightDps.CompareTo(leftDps);
                return dpsOrder != 0 ? dpsOrder : left.Type.CompareTo(right.Type);
            });

            var count = Mathf.Min(DefenseSegmentCount, rankedTurrets.Count);
            for (var index = 0; index < count; index++)
            {
                var position = GetDefenseSegmentPosition(index, activeBasePosition);
                turrets.Add(GunArmyTurret.Create(rankedTurrets[index], SaveData, transform, index, position));
            }
        }

        public int GetDeployedDefenseSegment(WeaponType weaponType)
        {
            for (var index = 0; index < turrets.Count; index++)
            {
                if (turrets[index] != null && turrets[index].Weapon.Type == weaponType)
                    return turrets[index].DefenseSegmentIndex;
            }
            return -1;
        }

        public bool TryGetDeployedWeapon(int defenseSegmentIndex, out WeaponData weapon)
        {
            for (var index = 0; index < turrets.Count; index++)
            {
                var turret = turrets[index];
                if (turret == null || turret.DefenseSegmentIndex != defenseSegmentIndex) continue;
                weapon = turret.Weapon;
                return true;
            }

            weapon = default(WeaponData);
            return false;
        }

        public void SetLegacyFloorVisible(bool visible)
        {
            if (arenaFloor != null) arenaFloor.SetActive(visible);
        }

        public void AlignDeployedWeapon(int defenseSegmentIndex, Vector2 position)
        {
            foreach (var turret in turrets)
                if (turret != null && turret.DefenseSegmentIndex == defenseSegmentIndex)
                    turret.transform.position = position;
        }

        private void CreateBorder(Vector2 position, Vector2 size)
        {
            GunArmyVisuals.CreateBlock(
                "Arena Border",
                position,
                size,
                new Color(0.15f, 0.48f, 0.6f),
                -5,
                transform);
        }

        private void SpawnPlayer()
        {
            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(transform);
            player = playerObject.AddComponent<GunArmyPlayer>();
            player.Initialize();
        }

        private void Update()
        {
            UpdateOnlineRewards();
            RefreshPauseState();
            if (placingTurret && !IsBattleInputBlocked)
            {
                UpdateTurretPlacement();
            }
            if (IsPaused)
            {
                return;
            }

            // Preloading is optional; a pending warmup must not stop spawning.

            elapsedTime += Time.deltaTime;
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.C) && !IsBattleInputBlocked)
            {
                AddCoins(200);
            }
            if (Input.GetKeyDown(KeyCode.V) && !IsBattleInputBlocked)
            {
                AdvanceWave();
                return;
            }
#endif

            waveTimer += Time.deltaTime;
            UpdateLevelSpawning();
            TryCompleteCurrentLevel();
        }

        public void StartRun()
        {
            if (!mainMenu)
            {
                return;
            }

            mainMenu = false;
            BeginCurrentWave();
            tutorialActive = !SaveData.TutorialCompleted;
            interfacePause = false;
            RefreshPauseState();
            Feedback.Play(GunArmySound.Click);
            gameUI.RefreshState();
            if (!tutorialActive && PendingOfflineReward <= 0L)
            {
                gameUI.ShowWarningLineIntro();
            }
        }

        private void UpdatePlayerRespawn()
        {
            if (respawnTimer <= 0f)
            {
                return;
            }

            respawnTimer -= Time.deltaTime;
            if (respawnTimer > 0f)
            {
                return;
            }

            player.gameObject.SetActive(true);
            player.Respawn(PlayerRespawnPosition, PlayerRespawnInvulnerability);

        }

        public void OnPlayerDefeated()
        {
            // The personal character was removed; only the defense line can fail.
        }

        public void SelectCharacter(GunArmyCharacter character)
        {
            GunArmySave.SelectCharacter(SaveData, character);
            if (player != null) player.SetCharacter(character);
            SyncNetworkProfile();
            gameUI.RefreshState();
        }

        public void CompleteTutorial()
        {
            tutorialActive = false;
            SaveData.TutorialCompleted = true;
            GunArmySave.Save(SaveData);
            RefreshPauseState();
            Feedback.Play(GunArmySound.Click);
            gameUI.RefreshState();
            gameUI.ShowWarningLineIntro();
        }

        public void MarkRebirthGuideShown()
        {
            if (SaveData == null || SaveData.RebirthGuideShown)
            {
                return;
            }

            SaveData.RebirthGuideShown = true;
            GunArmySave.Save(SaveData);
        }

#if UNITY_EDITOR
        public void PauseGame()
        {
            if (mainMenu || chestOpen || placingTurret || tutorialActive)
            {
                return;
            }

            manualPause = true;
            RefreshPauseState();
            Feedback.Play(GunArmySound.Click);
            gameUI.RefreshState();
        }

        public void ResumeGame()
        {
            manualPause = false;
            RefreshPauseState();
            Feedback.Play(GunArmySound.Click);
            gameUI.RefreshState();
        }
#endif

        public void SetInterfacePaused(bool paused)
        {
            interfacePause = paused;
            RefreshPauseState();
        }

        public void RefreshPauseState()
        {
            Time.timeScale = IsPaused ? 0f : 1f;
        }
        private void OnApplicationPause(bool paused)
        {
            onlineRewardBackground = paused;
            lastOnlineRewardUpdate = -1d;
            GunArmyPlatformService.NotifyApplicationPause(paused);
            if (paused)
            {
                PauseForLifecycle();
            }
            else
            {
                SettleOfflineReward(DateTime.UtcNow, true);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            onlineRewardFocused = hasFocus;
            lastOnlineRewardUpdate = -1d;
            if (!hasFocus)
            {
                PauseForLifecycle();
            }
            else
            {
                SettleOfflineReward(DateTime.UtcNow, true);
            }
        }

        private void PauseForLifecycle()
        {
            if (SaveData != null)
            {
                GunArmySave.Save(SaveData);
            }
        }

        private bool onlineRewardBackground;
        private bool onlineRewardFocused = true;
        private double lastOnlineRewardUpdate = -1d;
        private double onlineRewardCheckpoint;

        private void RefreshOnlineRewardDay(DateTime utcNow)
        {
            var day = utcNow.AddHours(8).Date.Ticks;
            if (SaveData.OnlineRewardDay >= day) return;
            SaveData.OnlineRewardDay = day;
            SaveData.OnlineRewardSeconds = 0d;
            SaveData.OnlineRewardClaimedMask = 0;
            SaveData.OnlineRewardBasis = GunArmyProgression.OnlineRewardRebirthBasis(SaveData);
            onlineRewardCheckpoint = 0d;
            GunArmySave.Save(SaveData);
        }

        private void UpdateOnlineRewards()
        {
            if (SaveData == null || onlineRewardBackground || !onlineRewardFocused) return;
            var now = DateTime.UtcNow;
            var localTime = now.AddHours(8);
            RefreshOnlineRewardDay(now);
            var realtime = Time.realtimeSinceStartupAsDouble;
            var elapsed = lastOnlineRewardUpdate < 0d ? 0d : realtime - lastOnlineRewardUpdate;
            lastOnlineRewardUpdate = realtime;
            if (SaveData.OnlineRewardDay != localTime.Date.Ticks) return;
            var limit = GunArmyProgression.OnlineRewardTier(
                GunArmyProgression.OnlineRewardTierCount - 1, SaveData.OnlineRewardBasis).Minutes * 60d;
            var previousSeconds = SaveData.OnlineRewardSeconds;
            SaveData.OnlineRewardSeconds = Math.Min(limit, previousSeconds +
                Math.Min(elapsed, localTime.TimeOfDay.TotalSeconds));
            onlineRewardCheckpoint += SaveData.OnlineRewardSeconds - previousSeconds;
            if (onlineRewardCheckpoint >= 30d ||
                (previousSeconds < limit && SaveData.OnlineRewardSeconds >= limit))
            {
                onlineRewardCheckpoint = 0d;
                GunArmySave.Save(SaveData);
            }
        }

        public bool IsOnlineRewardClaimed(int index)
        {
            return (SaveData.OnlineRewardClaimedMask & (1 << index)) != 0;
        }

        public bool ClaimOnlineReward(int index)
        {
            if (SaveData == null || index < 0 || index >= GunArmyProgression.OnlineRewardTierCount)
                return false;
            var now = DateTime.UtcNow;
            RefreshOnlineRewardDay(now);
            var tier = GunArmyProgression.OnlineRewardTier(index, SaveData.OnlineRewardBasis);
            if (SaveData.OnlineRewardDay != now.AddHours(8).Date.Ticks ||
                IsOnlineRewardClaimed(index) || SaveData.OnlineRewardSeconds < tier.Minutes * 60d)
                return false;
            AddCoins(tier.Coins);
            SaveData.OnlineRewardClaimedMask |= 1 << index;
            GunArmySave.Save(SaveData);
            return true;
        }

        private void RefreshBattlefieldLayoutForAspect()
        {
            if (gameCamera == null || Mathf.Abs(gameCamera.aspect - battlefieldLayoutAspect) < 0.0001f)
            {
                return;
            }

            battlefieldLayoutAspect = gameCamera.aspect;
            var floorSize = GetBattlefieldFloorSize(gameCamera);
            if (arenaFloor != null)
            {
                GunArmyVisuals.ApplyArtworkToArea(arenaFloor, GunArmyArt.BattleDesert, floorSize, Color.white);
            }

            for (var index = 0; index < turrets.Count; index++)
            {
                if (turrets[index] != null)
                {
                    turrets[index].SetDefenseSegment(index,
                        GetDefenseSegmentPosition(index, activeBasePosition));
                }
            }
        }

        private static Vector2 GetBattlefieldFloorSize(Camera camera)
        {
            if (camera == null)
            {
                return Vector2.zero;
            }

            return new Vector2(
                camera.orthographicSize * 2f * camera.aspect + BattlefieldBackgroundOverscan,
                camera.orthographicSize * 2f + BattlefieldBackgroundOverscan);
        }

        private void LateUpdate()
        {
            if (gameCamera == null)
            {
                return;
            }

            RefreshBattlefieldLayoutForAspect();

            var target = PlacementCameraPosition;
            var halfCameraHeight = gameCamera.orthographicSize;
            var halfCameraWidth = halfCameraHeight * gameCamera.aspect;
            target.x = halfCameraWidth >= WorldHalfWidth
                ? 0f
                : Mathf.Clamp(target.x, -WorldHalfWidth + halfCameraWidth, WorldHalfWidth - halfCameraWidth);
            target.y = halfCameraHeight >= WorldHalfHeight
                ? 0f
                : Mathf.Clamp(target.y, -WorldHalfHeight + halfCameraHeight, WorldHalfHeight - halfCameraHeight);
            var offset = Vector2.zero;
            if (shakeTimer > 0f && SaveData != null && SaveData.VibrationEnabled)
            {
                offset = Random.insideUnitCircle * shakeIntensity * Mathf.Clamp01(shakeTimer / 0.06f);
                shakeTimer = Mathf.Max(0f, shakeTimer - Time.unscaledDeltaTime);
                if (shakeTimer == 0f) shakeIntensity = 0f;
            }
            else
            {
                shakeTimer = 0f;
                shakeIntensity = 0f;
            }
            gameCamera.transform.position = new Vector3(target.x + offset.x, target.y + offset.y, -10f);
        }

        private void UpdateNearestVisitorBase()
        {
            NearestVisitorBase = null;
            if (player == null || !player.gameObject.activeSelf)
            {
                return;
            }

            var bestDistance = 2.4f * 2.4f;
            foreach (var pair in remotePlayerAvatars)
            {
                var avatar = pair.Value;
                if (avatar == null) continue;
                var distance = ((Vector2)player.transform.position - (Vector2)avatar.transform.position).sqrMagnitude;
                if (distance > bestDistance) continue;
                for (var visitorIndex = 0; visitorIndex < visitorBases.Count; visitorIndex++)
                {
                    if (visitorBases[visitorIndex] == null ||
                        visitorBases[visitorIndex].Data.PlayerId != pair.Key) continue;
                    bestDistance = distance;
                    NearestVisitorBase = visitorBases[visitorIndex].Data;
                    break;
                }
            }

            if (NearestVisitorBase == null) bestDistance = 3.8f * 3.8f;
            for (var index = 0; index < visitorBases.Count; index++)
            {
                var visitorBase = visitorBases[index];
                if (visitorBase == null) continue;
                var distance = ((Vector2)player.transform.position - visitorBase.Data.Position).sqrMagnitude;
                if (distance > bestDistance) continue;
                bestDistance = distance;
                NearestVisitorBase = visitorBase.Data;
            }
        }

        public bool IsFriend(string playerId)
        {
            if (NetworkClient != null && NetworkClient.State == GunArmyNetworkState.Joined)
            {
                return NetworkClient.IsFriend(playerId);
            }
            return SaveData != null && SaveData.FriendPlayerIds != null &&
                SaveData.FriendPlayerIds.Contains(playerId);
        }

        public bool AddFriend(string playerId)
        {
            if (NetworkClient != null && NetworkClient.State == GunArmyNetworkState.Joined)
            {
                return NetworkClient.SendFriendRequest(playerId);
            }
            if (string.IsNullOrEmpty(playerId) || IsFriend(playerId))
            {
                return false;
            }

            SaveData.FriendPlayerIds.Add(playerId);
            GunArmySave.Save(SaveData);
            Feedback.Play(GunArmySound.Click);
            return true;
        }

        public bool ReturnPlayerToBase()
        {
            return false;
        }

        public void ShakeCamera(float intensity, float duration)
        {
            if (SaveData == null || !SaveData.VibrationEnabled)
            {
                shakeIntensity = 0f;
                shakeTimer = 0f;
                return;
            }
            shakeIntensity = Mathf.Max(shakeIntensity, intensity * 0.30f);
            shakeTimer = Mathf.Max(shakeTimer, duration * 0.5f);
        }

        private void UpdateLevelSpawning()
        {
            batchTimer -= Time.deltaTime;
            while (nextBatchIndex < levelBatches.Count && batchTimer <= 0f)
            {
                var batch = levelBatches[nextBatchIndex];
                for (var index = 0; index < batch.Count; index++)
                {
                    pendingEnemySpawns.Enqueue(batch[index]);
                }
                nextBatchIndex++;
                batchTimer += currentLevelPlan.BatchInterval;
            }

            spawnTimer -= Time.deltaTime;
            if (pendingEnemySpawns.Count <= 0 || spawnTimer > 0f ||
                RemainingEnemyCount >= GunArmyLevelDesign.MaximumActiveEnemies)
            {
                return;
            }

            var camera = Camera.main;
            if (camera == null || !camera.orthographic || camera.pixelHeight <= 0) return;
            var request = pendingEnemySpawns.Dequeue();
            SpawnScheduledEnemy(request, camera);
            spawnTimer = currentLevelPlan.UnitInterval;
        }

        private void SpawnScheduledEnemy(ScheduledEnemy request, Camera camera)
        {
            var health = GunArmyLevelDesign.EnemyHealth(CurrentWave, request.BalanceClass);
            var coins = GunArmyLevelDesign.BaseCoinReward(CurrentWave, request.BalanceClass);
            var halfWidth = GetEnemyActionHalfWidth(1.5f);
            var position = new Vector2(BasePositionValue.x + Random.Range(-halfWidth, halfWidth),
                camera.transform.position.y + camera.orthographicSize);
            var enemy = GunArmyEnemy.Spawn(position, request.Type, 1f,
                health, request.BalanceClass, coins, request.Theme, request.VariantSeed);
            enemy.AlignAboveViewport(camera);
        }

        private void BuildLevelBatches()
        {
            levelBatches.Clear();
            pendingEnemySpawns.Clear();
            nextNormalSpawnPoint = 0;
            for (var batchIndex = 0; batchIndex < currentLevelPlan.BatchCount; batchIndex++)
            {
                levelBatches.Add(new List<ScheduledEnemy>());
            }

            var requests = new List<ScheduledEnemy>(currentLevelPlan.FrontUnitCount);
            var waveTheme = GunArmyArt.GetEnemyTheme(CurrentWave);
            for (var index = 0; index < currentLevelPlan.NormalCount; index++)
            {
                requests.Add(new ScheduledEnemy(ChooseNormalEnemyType(), GunArmyEnemyBalanceClass.Normal, 1,
                    nextEnemyArtVariant++, waveTheme));
            }
            for (var index = 0; index < currentLevelPlan.WeightCount; index++)
            {
                requests.Add(new ScheduledEnemy(EnemyType.Tank, GunArmyEnemyBalanceClass.Weight, 1,
                    nextEnemyArtVariant++, waveTheme));
            }
            for (var index = requests.Count - 1; index > 0; index--)
            {
                var swapIndex = Random.Range(0, index + 1);
                var temporary = requests[index];
                requests[index] = requests[swapIndex];
                requests[swapIndex] = temporary;
            }
            for (var index = 0; index < requests.Count; index++)
            {
                var request = requests[index];
                if (request.BalanceClass == GunArmyEnemyBalanceClass.Normal)
                {
                    request = new ScheduledEnemy(request.Type, request.BalanceClass, nextNormalSpawnPoint,
                        request.VariantSeed, request.Theme);
                    nextNormalSpawnPoint = (nextNormalSpawnPoint + 1) % 3;
                }
                levelBatches[index % levelBatches.Count].Add(request);
            }
            if (currentLevelPlan.IsBossLevel && levelBatches.Count > 0)
            {
                var bossBalanceClass = currentLevelPlan.UsesBoss2Health
                    ? GunArmyEnemyBalanceClass.Boss2
                    : GunArmyEnemyBalanceClass.Boss1;
                levelBatches[levelBatches.Count - 1].Add(new ScheduledEnemy(
                    EnemyType.Boss, bossBalanceClass, 1, nextEnemyArtVariant++, waveTheme));
            }
        }

        private int CountUnreleasedBatchUnits()
        {
            var count = 0;
            for (var batchIndex = nextBatchIndex; batchIndex < levelBatches.Count; batchIndex++)
            {
                count += levelBatches[batchIndex].Count;
            }
            return count;
        }

        public static float GetEnemyMaximumY()
        {
            return Mathf.Max(WorldHalfHeight, GetEnemyScreenTopY() + EnemyScreenSpawnMargin);
        }

        private static float GetEnemyScreenTopY()
        {
            var camera = Camera.main;
            if (camera != null && camera.orthographic)
            {
                return camera.transform.position.y + camera.orthographicSize + EnemyScreenSpawnMargin;
            }

            return WorldHalfHeight + EnemyScreenSpawnMargin;
        }

        private EnemyType ChooseNormalEnemyType()
        {
            // Random species is visual. Normal units retain normal-unit combat stats.
            return EnemyType.Grunt;
        }

        private void BeginCurrentWave()
        {
            currentWave = Mathf.Clamp(currentWave, 1, GunArmyLevelDesign.MaximumLevel);
            currentLevelPlan = GunArmyLevelDesign.GetPlan(currentWave);
            waveTimer = 0f;
            spawnTimer = 0f;
            batchTimer = 0f;
            nextBatchIndex = 0;
            nextEnemyArtVariant = 0;
            levelBaseCoinsEarned = 0L;
            levelAdjustedCoinsCredited = 0L;
            BuildLevelBatches();
            Feedback?.SetBossMusic(currentLevelPlan.IsBossLevel);
            Feedback?.Play(currentLevelPlan.IsBossLevel
                ? GunArmySound.BossIncoming
                : GunArmySound.WaveStart, currentLevelPlan.IsBossLevel ? 0.9f : 0.72f);
        }

        private void TryCompleteCurrentLevel()
        {
            if (currentLevelPlan.Level <= 0 ||
                nextBatchIndex < levelBatches.Count || pendingEnemySpawns.Count > 0 || RemainingEnemyCount > 0)
            {
                return;
            }
            AdvanceWave();
        }

        private void AdvanceWave()
        {
            if (currentWave == GunArmyLevelDesign.MaximumLevel)
            {
                SaveData.CampaignCompleted = true;
                Feedback?.Play(GunArmySound.Win, 1f);
            }
            else
            {
                currentWave++;
            }
            if (currentWave > 20)
            {
                SaveData.RebirthUnlocked = true;
            }
            var reachedNewHighest = currentWave > SaveData.HighestWave;
            SaveData.CurrentWave = currentWave;
            if (reachedNewHighest)
            {
                SaveData.HighestWave = currentWave;
                if (currentWave % 5 == 0)
                {
                    SaveData.Luck++;
                }
            }
            GunArmySave.Save(SaveData);
            BeginCurrentWave();
            SyncNetworkProfile();
            gameUI.RefreshState();
        }

        public void OnEnemyReachedBase(GunArmyEnemy enemy)
        {
            if (enemy == null)
            {
                return;
            }

            Feedback.Play(GunArmySound.Hit, 0.85f);

            ShakeCamera(0.16f, 0.14f);
            GunArmyPool.Despawn(enemy.gameObject);
            EndGame();
        }

        public bool HasEnemyCrossedWarningLine(GunArmyEnemy enemy)
        {
            if (enemy == null)
            {
                return false;
            }

            return enemy.transform.position.y - enemy.HitRadius <= DefenseWallY;
        }

        public void OnEnemyDefeated(GunArmyEnemy enemy)
        {
            kills++;
            var position = (Vector2)enemy.transform.position;
            if (enemy.CoinReward > 0)
            {
                levelBaseCoinsEarned = levelBaseCoinsEarned > long.MaxValue - enemy.CoinReward
                    ? long.MaxValue
                    : levelBaseCoinsEarned + enemy.CoinReward;
                var adjustedTotal = GunArmyProgression.ApplyCoinMultipliers(levelBaseCoinsEarned, SaveData);
                var adjustedDrop = adjustedTotal >= levelAdjustedCoinsCredited
                    ? adjustedTotal - levelAdjustedCoinsCredited
                    : 0L;
                levelAdjustedCoinsCredited = adjustedTotal;
                if (adjustedDrop > 0L)
                {
                    AddCoins(adjustedDrop);
                    GunArmyCoin.Spawn(position, 0L);
                }
            }
            TryCompleteCurrentLevel();
        }

        public void AddCoins(long value)
        {
            GunArmySave.AddCoins(SaveData, value);
        }

        public bool PerformRebirth()
        {
            if (!CanRebirth)
            {
                return false;
            }

            var reward = RebirthCoinReward;
            GunArmySave.AddCoins(SaveData, reward);
            SaveData.CoinMultiplier = RebirthMultiplierAfter;
            SaveData.RebirthCount++;
            SaveData.CurrentWave = 1;
            currentWave = 1;
            GunArmySave.Save(SaveData);
            SyncNetworkProfile();
            Feedback.Play(GunArmySound.Rebirth, 1f);

            RestartCurrentWave();
            return true;
        }

        public void ClaimOfflineReward()
        {
            if (PendingOfflineReward <= 0L) return;
            CompleteOfflineRewardClaim(PendingOfflineReward);
        }

        public void WatchAdForDoubleOfflineReward()
        {
            if (offlineRewardAdPending || PendingOfflineReward <= 0L)
            {
                return;
            }

            var platform = GunArmyPlatformService.Current;
            if (platform == null || !platform.SupportsRewardedVideo)
            {
                return;
            }

            var pendingReward = PendingOfflineReward;
            offlineRewardAdPending = true;
            gameUI?.RefreshState();
            platform.ShowRewardedVideo(success =>
            {
                if (!offlineRewardAdPending) return;
                offlineRewardAdPending = false;
                if (!success || PendingOfflineReward != pendingReward || pendingReward <= 0L)
                {
                    gameUI?.RefreshState();
                    return;
                }

                var doubledReward = pendingReward > long.MaxValue / 2L
                    ? long.MaxValue
                    : pendingReward * 2L;
                CompleteOfflineRewardClaim(doubledReward);
            });
        }

        private void CompleteOfflineRewardClaim(long reward)
        {
            GunArmySave.AddCoins(SaveData, reward);
            PendingOfflineReward = 0L;
            PendingOfflineMinutes = 0;
            SaveData.PendingOfflineReward = 0L;
            SaveData.PendingOfflineMinutes = 0;
            GunArmySave.Save(SaveData);
            SetInterfacePaused(false);
            Feedback.Play(GunArmySound.Coin);
            gameUI?.RefreshState();
        }

        public void ShareForOfflineReward(Action<string> completed)
        {
            var platform = GunArmyPlatformService.Current;
            if (platform == null || !platform.SupportsShare)
            {
                completed?.Invoke("当前平台尚未接入分享功能");
                return;
            }

            var utcDay = DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay;
            if (SaveData.LastShareRewardUtcDay == utcDay)
            {
                completed?.Invoke("今天已经分享过了");
                return;
            }

            platform.Share(success =>
            {
                if (!success)
                {
                    return;
                }
                var reward = GunArmyProgression.ShareReward(SaveData.HighestWave, SaveData);
                GunArmySave.AddCoins(SaveData, reward);
                SaveData.LastShareRewardUtcDay = utcDay;
                GunArmySave.Save(SaveData);
                Feedback.Play(GunArmySound.Coin);
                gameUI?.RefreshState();
                completed?.Invoke($"分享成功，获得分享奖励：{GunArmyProgression.FormatCoins(reward)}金币");
            });
        }

        public void PurchasePlaceholder(Action<string> completed)
        {
            var platform = GunArmyPlatformService.Current;
            if (platform == null || !platform.SupportsPurchase)
            {
                completed?.Invoke("当前平台尚未接入支付能力");
                return;
            }
            platform.Purchase("gunarmy.coin_pack.small", success =>
                completed?.Invoke(success
                    ? "订单入口调用成功；正式商品需服务端验单后发放"
                    : "订单未完成"));
        }

        private void SettleOfflineReward(DateTime utcNow, bool refreshUi)
        {
            if (SaveData == null || Balance == null)
            {
                return;
            }

            var nowTicks = utcNow.Ticks;
            var previousTicks = SaveData.LastActiveUtcTicks;
            SaveData.LastActiveUtcTicks = nowTicks;
            if (previousTicks <= 0L || previousTicks >= nowTicks)
            {
                GunArmySave.Save(SaveData);
                return;
            }

            var maximumTicks = TimeSpan.FromHours(GunArmyProgression.MaximumOfflineHours).Ticks;
            var elapsedTicks = Math.Min(nowTicks - previousTicks, maximumTicks);
            var intervalTicks = TimeSpan.FromMinutes(GunArmyProgression.OfflineIntervalMinutes).Ticks;
            var completeIntervals = (int)(elapsedTicks / intervalTicks);
            if (completeIntervals > 0)
            {
                var reward = GunArmyProgression.OfflineReward(SaveData.HighestWave, completeIntervals, SaveData);
                PendingOfflineReward = PendingOfflineReward > long.MaxValue - reward
                    ? long.MaxValue
                    : PendingOfflineReward + reward;
                PendingOfflineMinutes = Mathf.Min(
                    GunArmyProgression.MaximumOfflineHours * 60,
                    PendingOfflineMinutes + completeIntervals * GunArmyProgression.OfflineIntervalMinutes);
                SaveData.PendingOfflineReward = PendingOfflineReward;
                SaveData.PendingOfflineMinutes = PendingOfflineMinutes;
            }
            GunArmySave.Save(SaveData);
            if (refreshUi && PendingOfflineReward > 0L)
            {
                gameUI?.RefreshState();
            }
        }

        public void OpenChest()
        {
            // 差价广告只在当前开箱交易期间锁定，不能沿用到下一次开箱。
            chestMakeupAdPending = false;
            chestOpen = true;
            chestOfferRequiresReveal = !SaveData.HasPendingChestOffer;
            if (SaveData.HasPendingChestOffer)
            {
                chestOffer = WeaponCatalog.Get(SaveData.PendingChestOfferType);
                chestOfferQuality = SaveData.PendingChestOfferQuality;
            }
            else
            {
                RollChestOffer();
                SaveData.HasPendingChestOffer = true;
                SaveData.PendingChestOfferType = chestOffer.Type;
                SaveData.PendingChestOfferQuality = chestOfferQuality;
                GunArmySave.Save(SaveData);
            }
            Feedback.Play(GunArmySound.Chest);
            gameUI.RefreshState();
        }

        public bool TryOpenBaseChest()
        {
            if (chestOpen || placingTurret || SaveData == null)
            {
                return false;
            }

            OpenChest();
            return true;
        }

        public WeaponData ChestOffer => chestOffer;
        public WeaponQuality ChestOfferQuality => chestOfferQuality;
        public long ChestOfferPrice => GunArmyProgression.GetOfferPrice(chestOffer, chestOfferQuality);
        public bool ChestOfferRequiresReveal => chestOfferRequiresReveal;
        public bool IsChestMakeupAdPending => chestMakeupAdPending;
        public bool SupportsChestMakeupAd => GunArmyPlatformService.Current != null &&
            GunArmyPlatformService.Current.SupportsRewardedVideo;
        public long ChestMakeupDifferenceLimit => SaveData == null ? 0L :
            GunArmyProgression.ChestMakeupDifferenceLimit(Mathf.Max(1, SaveData.HighestWave), SaveData);
        public long ChestOfferShortfall => Math.Max(0L, ChestOfferPrice - Coins);
        public long ChestMakeupAmount => GunArmyProgression.ChestMakeupAmount(
            Coins, ChestOfferPrice, ChestMakeupDifferenceLimit);
        public bool CanMakeUpChestDifference => SaveData != null && chestOpen &&
            !chestOfferRequiresReveal &&
            GunArmyProgression.CanMakeUpChestDifference(Coins, ChestOfferPrice, ChestMakeupDifferenceLimit);

        public void CompleteChestOfferReveal()
        {
            if (!chestOpen)
            {
                return;
            }

            chestOfferRequiresReveal = false;
        }

        private void RollChestOffer()
        {
            var forceFirstOffer = !SaveData.FirstChestOfferGenerated;
            if (forceFirstOffer)
            {
                chestOffer = WeaponCatalog.Get(WeaponType.MachinePistol);
            }
            else
            {
                var totalRarityWeight = 0f;
                for (var index = 0; index <= (int)WeaponRarity.Ultimate; index++)
                {
                    var rarity = (WeaponRarity)index;
                    if (GunArmyProgression.CountWeaponsOfRarity(rarity) > 0)
                        totalRarityWeight += GunArmyProgression.GetRarityOfferWeight(rarity, SaveData.Luck);
                }
                var rarityRoll = Random.value * totalRarityWeight;
                var selectedRarity = WeaponRarity.Common;
                for (var index = 0; index <= (int)WeaponRarity.Ultimate; index++)
                {
                    var rarity = (WeaponRarity)index;
                    if (GunArmyProgression.CountWeaponsOfRarity(rarity) == 0) continue;
                    selectedRarity = rarity;
                    rarityRoll -= GunArmyProgression.GetRarityOfferWeight(rarity, SaveData.Luck);
                    if (rarityRoll <= 0f)
                    {
                        break;
                    }
                }
                var weaponRoll = Random.Range(0, GunArmyProgression.CountWeaponsOfRarity(selectedRarity));
                chestOffer = WeaponCatalog.Pistol;
                foreach (var weapon in WeaponCatalog.All)
                {
                    if (weapon.Rarity != selectedRarity) continue;
                    if (weaponRoll-- != 0) continue;
                    chestOffer = weapon;
                    break;
                }
            }
            SaveData.FirstChestOfferGenerated = true;

            var qualityWeights = new float[(int)WeaponQuality.Ultimate + 1];
            var qualityTotal = 0f;
            for (var index = 0; index < qualityWeights.Length; index++)
            {
                qualityWeights[index] = GunArmyProgression.GetQualityOfferWeight(
                    (WeaponQuality)index, CurrentWave);
                qualityTotal += qualityWeights[index];
            }
            var qualityRoll = Random.value * qualityTotal;
            var qualityIndex = 0;
            for (var index = 0; index < qualityWeights.Length; index++)
            {
                qualityRoll -= qualityWeights[index];
                if (qualityRoll <= 0f)
                {
                    qualityIndex = index;
                    break;
                }
            }
            chestOfferQuality = (WeaponQuality)qualityIndex;
        }

        public void EndGame()
        {
            currentWave = Mathf.Max(1, currentWave - 1);
            SaveData.CurrentWave = currentWave;
            ClearActiveEnemies();
            respawnTimer = 0f;
            BeginCurrentWave();
            GunArmySave.Save(SaveData);
            SyncNetworkProfile();
            gameUI.RefreshState();
        }

        private static void ClearActiveEnemies()
        {
            for (var index = GunArmyEnemy.Active.Count - 1; index >= 0; index--)
            {
                var enemy = GunArmyEnemy.Active[index];
                if (enemy != null)
                {
                    GunArmyPool.Despawn(enemy.gameObject);
                }
            }
        }

        public void BuyChestOffer()
        {
            var price = ChestOfferPrice;
            if (Coins < price)
            {
                return;
            }

            if (!GunArmySave.TrySpendCoins(SaveData, price)) return;

            // 成功购买后结束本次广告交易；下一次开箱可以再次使用差价广告。
            chestMakeupAdPending = false;

            var progress = GunArmyProgression.FindOrCreate(SaveData.WeaponCollection, chestOffer.Type);
            var previousLevel = Mathf.Max(1, progress.Level);
            GunArmyProgression.ApplyDuplicate(progress, chestOfferQuality);

            GunArmyTurretPlacementData placement = null;
            for (var index = 0; index < SaveData.Turrets.Count; index++)
            {
                if (SaveData.Turrets[index] != null && SaveData.Turrets[index].Type == chestOffer.Type)
                {
                    placement = SaveData.Turrets[index];
                    break;
                }
            }

            if (placement == null)
            {
                placement = new GunArmyTurretPlacementData { Type = chestOffer.Type };
                SaveData.Turrets.Add(placement);
            }
            placement.SlotIndex = WeaponCatalog.GetFixedSlotIndex(chestOffer.Type);
            placement.Quality = progress.Quality;

            chestOpen = false;
            chestOfferRequiresReveal = false;
            SaveData.HasPendingChestOffer = false;
            SaveData.PendingChestOfferType = WeaponType.Pistol;
            SaveData.PendingChestOfferQuality = WeaponQuality.Normal;
            placingTurret = false;
            ClearPlacementPreview();
            RebuildDeployedTurrets();
            GunArmySave.Save(SaveData);
            SyncNetworkProfile();
            Feedback.PlayArtifactObtained(progress.Level > previousLevel);

            RefreshPauseState();
            gameUI.RefreshState();
        }

        public void WatchAdToMakeUpChestDifference()
        {
            if (chestMakeupAdPending || !CanMakeUpChestDifference)
            {
                return;
            }

            var platform = GunArmyPlatformService.Current;
            var price = ChestOfferPrice;
            if (platform == null || !platform.SupportsRewardedVideo)
            {
                return;
            }

            var offerType = chestOffer.Type;
            var offerQuality = chestOfferQuality;
            chestMakeupAdPending = true;
            gameUI?.RefreshState();
            platform.ShowRewardedVideo(success =>
            {
                if (!chestMakeupAdPending) return;
                chestMakeupAdPending = false;
                if (!success || !chestOpen || SaveData == null || chestOffer.Type != offerType ||
                    chestOfferQuality != offerQuality || ChestOfferPrice != price)
                {
                    gameUI?.RefreshState();
                    return;
                }

                var differenceLimit = GunArmyProgression.ChestMakeupDifferenceLimit(
                    Mathf.Max(1, SaveData.HighestWave), SaveData);
                if (!GunArmyProgression.CanMakeUpChestDifference(Coins, price, differenceLimit))
                {
                    gameUI?.RefreshState();
                    return;
                }

                var shortfall = price - Coins;
                if (shortfall <= 0L)
                {
                    gameUI?.RefreshState();
                    return;
                }

                // The rewarded ad authorizes this purchase. Top up only the exact
                // shortfall, then BuyChestOffer spends the full price and leaves
                // the player's coin balance at zero.
                GunArmySave.AddCoins(SaveData, shortfall);
                BuyChestOffer();
            });
        }

        public void SkipChestOffer()
        {
            if (!chestOpen || SaveData == null) return;

            chestMakeupAdPending = false;
            RollChestOffer();
            chestOfferRequiresReveal = true;
            SaveData.HasPendingChestOffer = true;
            SaveData.PendingChestOfferType = chestOffer.Type;
            SaveData.PendingChestOfferQuality = chestOfferQuality;
            GunArmySave.Save(SaveData);
            Feedback.Play(GunArmySound.Chest);
            gameUI.PlayNextChestRoll();
        }

        private void UpdateTurretPlacement()
        {
            if (!TryGetPointerDown(out var screenPosition, out var pointerId) ||
                IsPointerBlocked(screenPosition, pointerId) ||
                !TryGetTurretSlot(screenPosition, out var slot)) return;

            if (IsSlotOccupied(slot))
            {
                Feedback.Play(GunArmySound.Click);
                return;
            }

            SetPlacementPreview(slot);
            Feedback.Play(GunArmySound.Click);
        }

        public void ConfirmTurretPlacement()
        {
            if (!placingTurret || placementPreviewSlot < 0 || IsSlotOccupied(placementPreviewSlot))
            {
                Feedback.Play(GunArmySound.Click);
                gameUI?.RefreshState();
                return;
            }

            var slot = placementPreviewSlot;
            if (!GunArmySave.TrySpendCoins(SaveData, PendingTurretPrice))
            {
                Feedback.Play(GunArmySound.Click);
                gameUI?.RefreshState();
                return;
            }

            var placement = new GunArmyTurretPlacementData
            {
                SlotIndex = slot,
                Type = pendingTurretWeapon.Type,
                Quality = pendingTurretQuality
            };
            var progress = GunArmyProgression.FindOrCreate(SaveData.WeaponCollection, pendingTurretWeapon.Type);
            var previousLevel = Mathf.Max(1, progress.Level);
            GunArmyProgression.ApplyDuplicate(progress, pendingTurretQuality);
            SaveData.Turrets.Add(placement);
            ClearPlacementPreview();
            RebuildDeployedTurrets();
            placingTurret = false;
            GunArmySave.Save(SaveData);
            SyncNetworkProfile();
            Feedback.PlayArtifactObtained(progress.Level > previousLevel);

            RefreshPauseState();
            gameUI.RefreshState();
        }

        public void CancelTurretPlacement()
        {
            if (!placingTurret)
            {
                return;
            }

            ClearPlacementPreview();
            placingTurret = false;
            pendingTurretWeapon = WeaponCatalog.Pistol;
            pendingTurretQuality = WeaponQuality.Normal;
            RefreshPauseState();
            Feedback.Play(GunArmySound.Click);
            gameUI.RefreshState();
        }

#if UNITY_EDITOR
        public bool BeginPlacementPreviewForAudit()
        {
            return false;
        }
#endif

        private void SetPlacementPreview(int slot)
        {
            if (placementPreviewSlot == slot)
            {
                return;
            }

            ClearPlacementPreview();
            placementPreviewSlot = slot;
        }

        private void ClearPlacementPreview()
        {
            if (placementPreviewSlot < 0)
            {
                return;
            }

            placementPreviewSlot = -1;
        }

        private bool TryGetTurretSlot(Vector2 screenPosition, out int slot)
        {
            slot = -1;
            if (gameCamera == null)
            {
                return false;
            }

            var world = (Vector2)gameCamera.ScreenToWorldPoint(screenPosition);
            var nearestDistance = 0.82f * 0.82f;
            for (var index = 0; index < TurretSlotCount; index++)
            {
                var distance = (GetTurretSlotPosition(index) - world).sqrMagnitude;
                if (distance > nearestDistance) continue;
                nearestDistance = distance;
                slot = index;
            }
            return slot >= 0;
        }

        private bool IsSlotOccupied(int slot)
        {
            for (var index = 0; index < SaveData.Turrets.Count; index++)
            {
                if (SaveData.Turrets[index].SlotIndex == slot)
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsTurretSlotOccupied(int slot)
        {
            return slot >= 0 && slot < TurretSlotCount && SaveData != null && IsSlotOccupied(slot);
        }

        private static bool TryGetPointerDown(out Vector2 screenPosition, out int pointerId)
        {
            for (var index = 0; index < Input.touchCount; index++)
            {
                var touch = Input.GetTouch(index);
                if (touch.phase != TouchPhase.Began) continue;
                screenPosition = touch.position;
                pointerId = touch.fingerId;
                return true;
            }

            if (Input.GetMouseButtonDown(0))
            {
                screenPosition = Input.mousePosition;
                pointerId = -1;
                return true;
            }

            screenPosition = Vector2.zero;
            pointerId = -1;
            return false;
        }

        private static bool IsPointerBlocked(Vector2 screenPosition, int pointerId)
        {
            var joystickRadius = GunArmyPlayer.GetJoystickRadius() * 1.15f;
            if ((screenPosition - GunArmyPlayer.GetJoystickCenter()).sqrMagnitude <= joystickRadius * joystickRadius)
            {
                return true;
            }

            var eventSystem = EventSystem.current;
            return eventSystem != null && (pointerId >= 0
                ? eventSystem.IsPointerOverGameObject(pointerId)
                : eventSystem.IsPointerOverGameObject());
        }

        public void CloseChest()
        {
            chestOpen = false;
            chestMakeupAdPending = false;
            chestOfferRequiresReveal = false;
            if (SaveData != null && SaveData.HasPendingChestOffer)
            {
                SaveData.PendingChestOfferType = chestOffer.Type;
                SaveData.PendingChestOfferQuality = chestOfferQuality;
                GunArmySave.Save(SaveData);
            }
            RefreshPauseState();
            gameUI.RefreshState();
        }

        public void ToggleSound()
        {
            SaveData.SoundEnabled = !SaveData.SoundEnabled;
            GunArmySave.Save(SaveData);
            Feedback.ApplySettings();
            if (SaveData.SoundEnabled)
            {
                Feedback.Play(GunArmySound.Click);
            }
            gameUI.RefreshState();
        }

        public void ToggleMusic()
        {
            SaveData.MusicEnabled = !SaveData.MusicEnabled;
            GunArmySave.Save(SaveData);
            Feedback.ApplySettings();
            Feedback.Play(GunArmySound.Click);
            gameUI.RefreshState();
        }

        public void SetMusicVolume(float volume)
        {
            SaveData.MusicVolume = Mathf.Clamp01(volume);
            Feedback.ApplySettings();
        }

        public void SetSoundVolume(float volume)
        {
            SaveData.SoundVolume = Mathf.Clamp01(volume);
            Feedback.ApplySettings();
        }

        public void SaveAudioVolumes()
        {
            GunArmySave.Save(SaveData);
        }

        public void ToggleVibration()
        {
            SaveData.VibrationEnabled = !SaveData.VibrationEnabled;
            if (!SaveData.VibrationEnabled)
            {
                shakeIntensity = 0f;
                shakeTimer = 0f;
                if (gameCamera != null) LateUpdate();
            }
            GunArmySave.Save(SaveData);
            if (SaveData.VibrationEnabled)
            {
                Feedback.Vibrate();
            }
            gameUI.RefreshSettingsLabels();
        }

        public void ToggleDamageNumbers()
        {
            SaveData.DamageNumbersEnabled = !SaveData.DamageNumbersEnabled;
            if (!SaveData.DamageNumbersEnabled)
            {
                GunArmyDamageText.HideAllActive();
            }
            GunArmySave.Save(SaveData);
            Feedback.Play(GunArmySound.Click);
            gameUI.RefreshState();
        }

        public void TogglePerformanceMode()
        {
            SaveData.LowPerformanceMode = !SaveData.LowPerformanceMode;
            GunArmyPerformance.Apply(SaveData.LowPerformanceMode);
            GunArmySave.Save(SaveData);
            Feedback.Play(GunArmySound.Click);
            gameUI.RefreshState();
        }

        public void RestartCurrentWave()
        {
            Time.timeScale = 1f;
            gameObject.SetActive(false);
            Instance = null;
            Destroy(gameObject);

            var root = new GameObject("GunArmy Prototype");
            root.AddComponent<GunArmyGame>();
        }

        public void ReturnToMenu()
        {
            RestartCurrentWave();
        }

        private void OnDestroy()
        {
            if (NetworkClient != null)
            {
                NetworkClient.RoomChanged -= OnNetworkRoomChanged;
                NetworkClient.PlayerStateChanged -= OnRemotePlayerStateChanged;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}

