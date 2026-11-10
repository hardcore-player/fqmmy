using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GunArmy;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GunArmy.Editor
{
    [InitializeOnLoad]
    internal static class GunArmyPlayModeAudit
    {
        private const string RequestRelativePath = "Library/GunArmyPlayModeAudit.request";
        private const string ReportRelativePath = "Library/GunArmyPlayModeAuditReport.txt";
        private const string ScreenshotRelativePath = "Library/GunArmyPlayModeAudit.png";
        private static readonly List<string> RuntimeErrors = new List<string>();
        private static double waitStartedAt;
        private static bool auditRunning;

        static GunArmyPlayModeAudit()
        {
            EditorApplication.update -= Update;
            EditorApplication.update += Update;
        }

        [MenuItem("GunArmy/Run Play Mode Audit")]
        private static void RequestFromMenu()
        {
            File.WriteAllText(GetProjectPath(RequestRelativePath), DateTime.UtcNow.ToString("O"));
            waitStartedAt = EditorApplication.timeSinceStartup;
            Debug.Log("GunArmy audit requested. Waiting for Play Mode.");
        }

        private static void Update()
        {
            var requestPath = GetProjectPath(RequestRelativePath);
            if (!File.Exists(requestPath) || auditRunning || EditorApplication.isCompiling ||
                EditorApplication.isUpdating)
            {
                return;
            }

            if (waitStartedAt <= 0d)
            {
                waitStartedAt = EditorApplication.timeSinceStartup;
            }

            if (!EditorApplication.isPlaying)
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    EditorApplication.isPlaying = true;
                }
                return;
            }

            if (GunArmyGame.Instance == null)
            {
                if (EditorApplication.timeSinceStartup - waitStartedAt > 20d)
                {
                    Finish(new List<AuditResult>
                    {
                        new AuditResult("运行时启动", false, "20秒内未创建 GunArmyGame.Instance")
                    });
                }
                return;
            }

            auditRunning = true;
            Application.logMessageReceived += CaptureRuntimeError;
            EditorApplication.delayCall += RunAudit;
        }

        private static void RunAudit()
        {
            var results = new List<AuditResult>();
            try
            {
                var game = GunArmyGame.Instance;
                Add(results, "运行时启动", game != null, "GunArmyGame.Instance 已创建");
                if (game == null)
                {
                    Finish(results);
                    return;
                }

                var sceneObjects = Resources.FindObjectsOfTypeAll<GameObject>()
                    .Where(item => item != null && item.scene.IsValid())
                    .ToArray();
                var markerCount = sceneObjects.Count(item => item.name.StartsWith("Turret Slot ", StringComparison.Ordinal) &&
                    item.GetComponent<SpriteRenderer>() != null && item.GetComponent<GunArmyTurret>() == null);
                var turretCount = Resources.FindObjectsOfTypeAll<GunArmyTurret>()
                    .Count(item => item != null && item.gameObject.scene.IsValid());

                Add(results, "六段防线自动部署", GunArmyGame.TurretSlotCount == 40 &&
                    GunArmyGame.DefenseSegmentCount == 6 && markerCount == 0 &&
                    turretCount == Mathf.Min(game.SaveData.Turrets.Count, GunArmyGame.DefenseSegmentCount),
                    $"收藏容量={GunArmyGame.TurretSlotCount}，防线段数={GunArmyGame.DefenseSegmentCount}，枪位标记={markerCount}，运行时枪械={turretCount}");
                var catalogTypes = WeaponCatalog.All.Select(item => item.Type).ToArray();
                var fixedSlots = WeaponCatalog.All.Select(item => WeaponCatalog.GetFixedSlotIndex(item.Type)).ToArray();
                var catalogValid = WeaponCatalog.All.Length == 40 && catalogTypes.Distinct().Count() == 40 &&
                    fixedSlots.Distinct().Count() == 40 && fixedSlots.All(slot => slot >= 0 && slot < 40) &&
                    WeaponCatalog.Pistol.BasePrice == 20L && Mathf.Approximately(WeaponCatalog.Pistol.BaseDps, 15f) &&
                    WeaponCatalog.Get(WeaponType.Pdw).Rarity == WeaponRarity.Epic &&
                    WeaponCatalog.Get(WeaponType.PlasmaRifle).BasePrice == 224000000000L;
                var referenceCount = WeaponCatalog.All.Count(item =>
                    GunArmyArt.GetWeaponReference(item.Type) != null);
                Add(results, "40种枪械与参考图片", catalogValid && referenceCount == 40,
                    $"目录={WeaponCatalog.All.Length}，唯一类型={catalogTypes.Distinct().Count()}，唯一槽位={fixedSlots.Distinct().Count()}，参考图={referenceCount}");
                var importedAnimationFrames = 0;
                var animationImportSettingsValid = true;
                var idleFramesMapped = 0;
                var frameNames = new[] { "帧01待机", "帧02开火后坐", "帧03回弹恢复" };
                for (var weaponIndex = 0; weaponIndex < WeaponCatalog.All.Length; weaponIndex++)
                {
                    var item = WeaponCatalog.All[weaponIndex];
                    var folder = $"{weaponIndex + 1:00}{item.DisplayName}";
                    for (var frameIndex = 0; frameIndex < frameNames.Length; frameIndex++)
                    {
                        var path = $"Assets/GunArmy/Resources/GunArmyArt/Weapons/Animations/{folder}/{frameNames[frameIndex]}.png";
                        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                        if (importer == null)
                        {
                            animationImportSettingsValid = false;
                            continue;
                        }
                        importedAnimationFrames++;
                        var textureSettings = new TextureImporterSettings();
                        importer.ReadTextureSettings(textureSettings);
                        animationImportSettingsValid &= importer.textureType == TextureImporterType.Sprite &&
                            importer.spriteImportMode == SpriteImportMode.Single &&
                            textureSettings.spriteMeshType == SpriteMeshType.Tight &&
                            Mathf.Approximately(importer.spritePixelsPerUnit, 32f) &&
                            importer.filterMode == FilterMode.Point &&
                            importer.textureCompression == TextureImporterCompression.CompressedHQ &&
                            importer.alphaIsTransparency && !importer.mipmapEnabled;
                        if (frameIndex == 0 && AssetDatabase.GetAssetPath(GunArmyArt.GetWeaponReference(item.Type)) == path)
                            idleFramesMapped++;
                    }
                }
                Add(results, "40枪三帧动画资源", importedAnimationFrames == 120 &&
                    animationImportSettingsValid && idleFramesMapped == 40 &&
                    GunArmyArt.GetWeaponFrame(WeaponType.Pistol, 1) != null &&
                    GunArmyArt.GetWeaponFrame(WeaponType.Pistol, 2) != null,
                    $"已导入={importedAnimationFrames}/120，待机映射={idleFramesMapped}/40，导入设置={animationImportSettingsValid}");
                var deliveryRoot = "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260918";
                var deliveredTextureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { deliveryRoot });
                var deliveryImportValid = deliveredTextureGuids.Length == 40;
                foreach (var guid in deliveredTextureGuids)
                {
                    var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                    deliveryImportValid &= importer != null && importer.textureType == TextureImporterType.Sprite &&
                        importer.spriteImportMode == SpriteImportMode.Single &&
                        Mathf.Approximately(importer.spritePixelsPerUnit, 32f) &&
                        importer.filterMode == FilterMode.Point &&
                        importer.textureCompression == TextureImporterCompression.CompressedHQ &&
                        !importer.mipmapEnabled;
                }
                Add(results, "9.18界面切件导入", deliveryImportValid &&
                    Resources.Load<Sprite>("GunArmyArt/UI/Delivery20260918/UI/card_frame") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/Delivery20260918/Silhouettes/gun_40_silhouette") != null &&
                    Resources.Load<Shader>("GunArmyArt/UI/Delivery20260918/UI_OuterGlow") != null,
                    $"PNG={deliveredTextureGuids.Length}/40，导入设置={deliveryImportValid}");
                var updatedDeliveryRoot = "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260921";
                var updatedTextureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { updatedDeliveryRoot });
                var updatedDeliveryImportValid = updatedTextureGuids.Length == 49;
                foreach (var guid in updatedTextureGuids)
                {
                    var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                    updatedDeliveryImportValid &= importer != null && importer.textureType == TextureImporterType.Sprite &&
                        importer.spriteImportMode == SpriteImportMode.Single &&
                        Mathf.Approximately(importer.spritePixelsPerUnit, 32f) &&
                        importer.filterMode == FilterMode.Point &&
                        importer.textureCompression == TextureImporterCompression.CompressedHQ &&
                        !importer.mipmapEnabled;
                }
                Add(results, "9.21手机界面更新包导入", updatedDeliveryImportValid &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/battle_background") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/battle_background_cool_no_side_light") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/info_bar_background") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/icon_stage_flag") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/icon_coins") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/icon_coin_multiplier") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/icon_damage_per_second") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/button_catalog") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/button_open_box") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/button_rebirth") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/FinalAdjustments20260927/WaveBanner/frame_direct") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/Delivery20260921/UI_Profile/bg_page") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/Delivery20260921/UI_Leaderboard/bg_page") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/FinalAdjustments20260927/Settings/panel") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/FinalAdjustments20260927/Rebirth/panel") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/Delivery20260921/UI_OpenChest/card_gold") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/HUD/btn_chest") != null,
                    $"PNG={updatedTextureGuids.Length}/49，导入设置={updatedDeliveryImportValid}");
                var rebirthBackground = FindSceneObject(sceneObjects, "Rebirth Background")?.GetComponent<Image>();
                var rebirthClose = FindSceneObject(sceneObjects, "Close Rebirth")?.GetComponent<Button>();
                var rebirthConfirm = FindSceneObject(sceneObjects, "Confirm Rebirth")?.GetComponent<Button>();
                var rebirthCancel = FindSceneObject(sceneObjects, "Cancel Rebirth")?.GetComponent<Button>();
                Add(results, "重生弹窗美术接入", rebirthBackground != null &&
                    rebirthBackground.sprite != null && rebirthBackground.sprite.name == "panel" &&
                    rebirthClose != null && rebirthConfirm != null && rebirthCancel != null &&
                    FindSceneObject(sceneObjects, "Rebirth Current Wave")?.GetComponent<Text>() != null &&
                    FindSceneObject(sceneObjects, "Rebirth Reward")?.GetComponent<Text>() != null &&
                    FindSceneObject(sceneObjects, "Rebirth Multiplier Before")?.GetComponent<Text>() != null &&
                    FindSceneObject(sceneObjects, "Rebirth Multiplier")?.GetComponent<Text>() != null,
                    "重生弹窗使用美术修改底图，动态数值、重生前后倍率与关闭/确认/取消热区已接入");
                Add(results, "自动部署数量", turretCount == Mathf.Min(game.SaveData.Turrets.Count,
                    GunArmyGame.DefenseSegmentCount),
                    $"运行时={turretCount}，已解锁={game.SaveData.Turrets.Count}，部署上限={GunArmyGame.DefenseSegmentCount}");
                var mountedTurrets = Resources.FindObjectsOfTypeAll<GunArmyTurret>()
                    .Where(item => item != null && item.gameObject.scene.IsValid())
                    .ToArray();
                var highestDpsTurrets = game.SaveData.Turrets
                    .OrderByDescending(item => GunArmyProgression.GetDps(WeaponCatalog.Get(item.Type),
                        GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, item.Type)))
                    .ThenBy(item => (int)item.Type)
                    .Take(GunArmyGame.DefenseSegmentCount)
                    .ToArray();
                var mountedByType = mountedTurrets.GroupBy(item => item.Weapon.Type)
                    .ToDictionary(group => group.Key, group => group.First());
                var automaticRankingValid = highestDpsTurrets.Length == mountedTurrets.Length &&
                    highestDpsTurrets.Select((item, index) =>
                        mountedByType.ContainsKey(item.Type) && game.GetDeployedDefenseSegment(item.Type) == index &&
                        Vector2.Distance(mountedByType[item.Type].transform.position,
                            GunArmyGame.GetDefenseSegmentPosition(index, game.BasePosition)) < 0.05f)
                    .All(item => item);
                Add(results, "最高秒伤枪械排序", automaticRankingValid,
                    automaticRankingValid ? "六个防线段按已解锁枪械秒伤从高到低部署" : "部署顺序或防线段坐标不符合秒伤排序");
                var calibratedWeaponCount = WeaponCatalog.All.Count(item =>
                    GunArmyArt.TryGetWeaponVisibleBounds(item.Type, GunArmyArt.GetWeapon(item.Type),
                        out _, out _));
                var mountedWeaponSizeValid = mountedTurrets.Length > 0 && mountedTurrets.All(turret =>
                {
                    var renderer = turret.GetComponentsInChildren<SpriteRenderer>(true)
                        .FirstOrDefault(item => item != null && item.gameObject.name == "Mounted Weapon");
                    if (renderer == null || renderer.sprite == null) return false;
                    if (!GunArmyArt.TryGetWeaponVisibleBounds(turret.Weapon.Type,
                            GunArmyArt.GetWeapon(turret.Weapon.Type),
                            out var minimum, out var maximum)) return false;
                    var spriteSize = maximum - minimum;
                    var scale = renderer.transform.localScale;
                    var largestSide = Mathf.Max(Mathf.Abs(spriteSize.x * scale.x),
                        Mathf.Abs(spriteSize.y * scale.y));
                    return Mathf.Abs(largestSide - GunArmyTurret.MountedWeaponWorldSize) < 0.01f;
                });
                Add(results, "已放置枪械显示尺寸", mountedWeaponSizeValid && calibratedWeaponCount == 40,
                    $"已放置={mountedTurrets.Length}，透明边界校准={calibratedWeaponCount}/40，统一尺寸={GunArmyTurret.MountedWeaponWorldSize:0.00}");
                var leftFacingWeaponArtwork = new HashSet<WeaponType>
                {
                    WeaponType.RpdRifle,
                    WeaponType.CombatShotgun,
                    WeaponType.Minigun,
                    WeaponType.AtomicBlaster,
                    WeaponType.M2Browning
                };
                var weaponDirectionMapValid = WeaponCatalog.All.Length == 40 &&
                    WeaponCatalog.All.All(item => GunArmyArt.WeaponArtworkFacesLeft(item.Type) ==
                        leftFacingWeaponArtwork.Contains(item.Type));
                Add(results, "Weapon artwork direction normalization", weaponDirectionMapValid,
                    weaponDirectionMapValid
                        ? "All 40 weapons checked; left-facing weapons 17/22/33/37/38 are normalized"
                        : "Weapon artwork direction map is incomplete");
                var correctedWeaponAngles = new Dictionary<WeaponType, float>
                {
                    { WeaponType.Pistol, 95f },
                    { WeaponType.MachinePistol, 150f },
                    { WeaponType.SubmachineGun, 160f },
                    { WeaponType.Rifle, 144f },
                    { WeaponType.Shotgun, 144f }
                };
                var weaponAimCorrectionsValid = WeaponCatalog.All.All(item =>
                {
                    var expectedBarrelAngle = correctedWeaponAngles.TryGetValue(item.Type,
                        out var angle) ? angle : 0f;
                    return Mathf.Approximately(GunArmyArt.WeaponArtworkBarrelAngle(item.Type),
                            expectedBarrelAngle) &&
                        Mathf.Approximately(GunArmyArt.WeaponArtworkAimCorrection(item.Type, false),
                            -expectedBarrelAngle) &&
                        Mathf.Approximately(GunArmyArt.WeaponArtworkAimCorrection(item.Type, true),
                            expectedBarrelAngle);
                });
                Add(results, "新枪械瞄准角校正", weaponAimCorrectionsValid,
                    weaponAimCorrectionsValid
                        ? "前五把更新枪械按枪管轴线校正；其余枪械偏移为0，左右瞄准补偿一致"
                        : "枪械贴图偏移配置与瞄准方向补偿不一致");
                var mountedWeaponsHaveNoPedestal = Resources.FindObjectsOfTypeAll<GunArmyTurret>()
                    .Where(item => item != null && item.gameObject.scene.IsValid())
                    .All(item => item.transform.Find("Turret Pedestal") == null);
                Add(results, "已放置枪械无蓝色底座", mountedWeaponsHaveNoPedestal,
                    mountedWeaponsHaveNoPedestal ? "枪械仅显示透明精灵" : "仍存在 Turret Pedestal 蓝色底座");
                Add(results, "个人固定基地", FindSceneObject(sceneObjects, "Base Core") != null &&
                    Mathf.Abs(game.BasePosition.x) < 0.01f && game.BasePosition.y < 0f,
                    $"基地坐标={game.BasePosition}");
                var visitorBaseCount = Resources.FindObjectsOfTypeAll<GunArmyVisitorBase>()
                    .Count(item => item != null && item.gameObject.scene.IsValid());
                Add(results, "单人固定战场", visitorBaseCount == 0 &&
                    Mathf.Approximately(GunArmyGame.WorldHalfWidth, GunArmyGame.ArenaHalfWidth) &&
                    Mathf.Approximately(GunArmyGame.WorldHalfHeight, GunArmyGame.ArenaHalfHeight),
                    $"访客基地={visitorBaseCount}，世界={GunArmyGame.WorldHalfWidth * 2f:0}x{GunArmyGame.WorldHalfHeight * 2f:0}");
                Add(results, "个人角色已移除", game.Player == null && FindSceneObject(sceneObjects, "Player") == null,
                    game.Player == null ? "运行时未创建个人角色" : "仍存在个人角色");
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Skeleton, false, false, 0,
                    out var skeletonVariant1Spine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Skeleton, false, false, 6,
                    out var skeletonVariant7Spine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Skeleton, true, false, 0,
                    out var skeletonBoss1Spine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Skeleton, true, true, 0,
                    out var skeletonBoss2Spine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Zombie, false, false, 1,
                    out var zombieVariant2Spine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Zombie, false, false, 2,
                    out var zombieVariant3Spine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Zombie, false, false, 3,
                    out var zombieVariant4Spine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Element, false, false, 0,
                    out var elementFallbackSpine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Wolf, false, false, 0,
                    out var wolfVariant1Spine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Wolf, true, true, 0,
                    out var wolfBoss2Spine);
                GunArmyArt.GetThemedEnemy(GunArmyEnemyTheme.Element, true, true, 0,
                    out var elementBoss2Spine);
                var deliveredOnlyEnemyArt = skeletonVariant1Spine == "Skeletons/skeleton_1" &&
                    skeletonVariant7Spine == "Skeletons/skeleton_7" &&
                    skeletonBoss1Spine == "Skeletons/skeleton_boss_1" &&
                    skeletonBoss2Spine == "Skeletons/skeleton_boss_2" &&
                    zombieVariant2Spine == "g1_bc_3" &&
                    zombieVariant3Spine == "g1_bc_4" &&
                    zombieVariant4Spine == "g1_bc_5" &&
                    elementFallbackSpine == "Element/element_1" &&
                    wolfVariant1Spine == "Wolf/wolf_1" &&
                    wolfBoss2Spine == "Wolf/wolf_boss_2" &&
                    elementBoss2Spine == "Element/element_boss_2" &&
                    AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
                        "Assets/GunArmy/Resources/GunArmyArt/Enemies/grunt.png") == null &&
                    AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
                        "Assets/GunArmy/Resources/GunArmyArt/Enemies/Spine/G1/g1_bc_1.json") == null;
                Add(results, "怪物仅使用用户交付素材", deliveredOnlyEnemyArt,
                    $"骷髅={skeletonVariant1Spine}..{skeletonVariant7Spine}/{skeletonBoss1Spine}/{skeletonBoss2Spine}，僵尸={zombieVariant2Spine}/{zombieVariant3Spine}/{zombieVariant4Spine}，元素={elementFallbackSpine}");

                var platformSaveFound = GunArmyPlatformService.TryGetLocalString("GunArmy.Save.v14", out var platformSaveJson);
                Add(results, "v14存档与首次开箱迁移", game.SaveData.SaveVersion == 14 &&
                    platformSaveFound && !string.IsNullOrEmpty(platformSaveJson) && game.SaveData.FriendPlayerIds != null &&
                    game.SaveData.ChestOpenChances >= 0,
                    $"版本={game.SaveData.SaveVersion}，平台存储={platformSaveFound}，首次报价已生成={game.SaveData.FirstChestOfferGenerated}");
                var platformPersistenceApi = typeof(IGunArmyPlatform).GetMethod("TryGetLocalString") != null &&
                    typeof(IGunArmyPlatform).GetMethod("SetLocalString") != null &&
                    typeof(IGunArmySdkBridge).GetMethod("TryGetLocalString") != null &&
                    typeof(IGunArmySdkBridge).GetMethod("SetLocalString") != null;
                Add(results, "平台本地进度持久化", platformPersistenceApi,
                    platformPersistenceApi ? "存档与游客身份通过平台本地存储读写" : "平台本地存储接口不完整");
                Add(results, "幸运值规则", game.SaveData.Luck >= 1, $"当前幸运={game.SaveData.Luck}");
                var weaponChanceTotal = WeaponCatalog.All.Sum(item =>
                    GunArmyProgression.GetWeaponOfferChance(item, game.SaveData.Luck));
                var qualityChanceTotal = Enumerable.Range(0, (int)WeaponQuality.Ultimate + 1).Sum(index =>
                    GunArmyProgression.GetQualityOfferChance((WeaponQuality)index, game.CurrentWave));
                var luckRaisesRareOffers =
                    GunArmyProgression.GetWeaponOfferChance(WeaponCatalog.Get(WeaponType.PlasmaRifle), 10) >
                    GunArmyProgression.GetWeaponOfferChance(WeaponCatalog.Get(WeaponType.PlasmaRifle), 1) &&
                    GunArmyProgression.GetWeaponOfferChance(WeaponCatalog.Pistol, 10) <
                    GunArmyProgression.GetWeaponOfferChance(WeaponCatalog.Pistol, 1);
                var laterWavesRaiseTopQuality =
                    GunArmyProgression.GetQualityOfferChance(WeaponQuality.Ultimate, 30) >
                    GunArmyProgression.GetQualityOfferChance(WeaponQuality.Ultimate, 1);
                var rarityTableMatchesDesign =
                    Mathf.Approximately(GunArmyProgression.GetRarityOfferChance(WeaponRarity.Common, 1), 0.58f) &&
                    Mathf.Approximately(GunArmyProgression.GetRarityOfferChance(WeaponRarity.Ultimate, 1), 0.002f) &&
                    Mathf.Approximately(GunArmyProgression.GetRarityOfferChance(WeaponRarity.Ultimate, 40), 0.05f);
                Add(results, "宝箱概率规则", Mathf.Abs(weaponChanceTotal - 1f) < 0.001f &&
                    Mathf.Abs(qualityChanceTotal - 1f) < 0.001f && luckRaisesRareOffers &&
                    laterWavesRaiseTopQuality && rarityTableMatchesDesign,
                    $"枪械总和={weaponChanceTotal:P1}，稀有度总和={qualityChanceTotal:P1}，星级表={rarityTableMatchesDesign}，波次影响稀有度={laterWavesRaiseTopQuality}");
                Add(results, "七档稀有度售价与经验", GunArmyProgression.QualityPriceMultiplier(WeaponQuality.Ultimate) == 5000000L &&
                    GunArmyProgression.QualityMultiplier(WeaponQuality.Ultimate) == 1000f &&
                    GunArmyProgression.QualityExperience(WeaponQuality.Ultimate) == 1000,
                    "终级稀有度售价x5000000、伤害x1000、重复经验+1000");
                Add(results, "离线规则", GunArmyProgression.OfflineIntervalMinutes == 10 &&
                    game.SaveData.PendingOfflineReward == game.PendingOfflineReward,
                    $"间隔={GunArmyProgression.OfflineIntervalMinutes}分钟，待领取={game.PendingOfflineReward}");
                var offlineDurationValue = FindSceneObject(sceneObjects, "Offline Duration Value")?.GetComponent<Text>();
                var offlineCoinsValue = FindSceneObject(sceneObjects, "Offline Coins Value")?.GetComponent<Text>();
                Add(results, "离线收益动态文字分行对齐", offlineDurationValue != null && offlineCoinsValue != null &&
                    offlineDurationValue.rectTransform.anchorMin.x >= 0.4f &&
                    offlineCoinsValue.rectTransform.anchorMin.x >= 0.55f &&
                    offlineDurationValue.horizontalOverflow == HorizontalWrapMode.Overflow &&
                    offlineCoinsValue.horizontalOverflow == HorizontalWrapMode.Overflow,
                    "时长与金币分别放在美术固定标签右侧，并保持单行显示");
                var offlineClaimButton = FindSceneObject(sceneObjects, "Claim Offline Reward")?.GetComponent<Button>();
                var offlineDoubleClaimButton = FindSceneObject(sceneObjects, "Claim Double Offline Reward")?.GetComponent<Button>();
                var offlineDoubleClaimImage = offlineDoubleClaimButton?.GetComponent<Image>();
                var offlineClaimLayout = offlineClaimButton?.GetComponent<RectTransform>();
                var offlineDoubleClaimLayout = offlineDoubleClaimButton?.GetComponent<RectTransform>();
                var offlineCloseButton = FindSceneObject(sceneObjects, "Close Offline Reward")?.GetComponent<Button>();
                var offlineButtonsAtBottom = offlineClaimLayout != null && offlineDoubleClaimLayout != null &&
                    Mathf.Abs(offlineClaimLayout.anchorMin.y - offlineDoubleClaimLayout.anchorMin.y) < 0.001f &&
                    Mathf.Abs(offlineClaimLayout.anchorMax.y - offlineDoubleClaimLayout.anchorMax.y) < 0.001f &&
                    Mathf.Abs(offlineClaimLayout.anchorMax.y - offlineClaimLayout.anchorMin.y -
                        (offlineDoubleClaimLayout.anchorMax.y - offlineDoubleClaimLayout.anchorMin.y)) < 0.001f &&
                    offlineClaimLayout.anchorMin.x < offlineDoubleClaimLayout.anchorMin.x &&
                    offlineClaimLayout.anchorMax.y <= 1f - 760f / 1400f + 0.001f &&
                    offlineDoubleClaimLayout.anchorMax.y <= 1f - 760f / 1400f + 0.001f &&
                    offlineClaimLayout.anchorMin.y >= 1f - (248f + 768f) / 1400f - 0.001f &&
                    offlineDoubleClaimLayout.anchorMin.y >= 1f - (248f + 768f) / 1400f - 0.001f;
                var offlineButtonImagesPreserveAspect = offlineClaimButton?.GetComponent<Image>()?.preserveAspect == true &&
                    offlineDoubleClaimImage?.preserveAspect == true;
                Add(results, "离线收益双倍广告入口", typeof(GunArmyGame).GetMethod("WatchAdForDoubleOfflineReward") != null &&
                    offlineClaimButton != null && offlineDoubleClaimButton != null && offlineDoubleClaimImage?.sprite != null &&
                    offlineDoubleClaimImage.sprite.name.StartsWith("btn_double_claim") &&
                    typeof(IGunArmyPlatform).GetMethod("ShowRewardedVideo") != null && offlineButtonsAtBottom &&
                    offlineButtonImagesPreserveAspect &&
                    offlineCloseButton == null,
                    "离线收益必须选择底部左侧普通领取或右侧双倍领取广告");

                Add(results, "宝箱单次机会", typeof(GunArmyGame).GetMethod("RerollChestOffer") == null,
                    "运行时不存在免费重抽方法");
                Add(results, "枪械特性", WeaponCatalog.Shotgun.Trait == WeaponTrait.Cone &&
                    WeaponCatalog.SniperRifle.Trait == WeaponTrait.Piercing,
                    $"霰弹={WeaponCatalog.Shotgun.Trait}，狙击={WeaponCatalog.SniperRifle.Trait}");
                Add(results, "基地优先索敌", typeof(GunArmyEnemy).GetMethod("FindClosestToBase") != null,
                    "已找到无射程限制的基地距离优先索敌方法");

                var mainMenu = FindSceneObject(sceneObjects, "Main Menu");
                var hud = FindSceneObject(sceneObjects, "HUD");
                var collection = FindSceneObject(sceneObjects, "Weapon Collection");
                var hero = FindSceneObject(sceneObjects, "HUD Profile");
                var firstCard = FindSceneObject(sceneObjects, "Collection Weapon 0");
                var placementConfirm = FindSceneObject(sceneObjects, "Confirm Placement");
                var placementCancel = FindSceneObject(sceneObjects, "Cancel Placement");
                Add(results, "启动直接入局", !game.IsMainMenu && hud != null && hud.activeInHierarchy &&
                    mainMenu != null && !mainMenu.activeInHierarchy && game.Player == null,
                    "主页隐藏，HUD与无角色的个人战场已直接进入运行状态");
                Add(results, "失败自动回退", FindSceneObject(sceneObjects, "Result Panel") == null &&
                    typeof(GunArmyGame).GetProperty("IsReturningToPreviousWave") != null &&
                    typeof(GunArmyUI).GetMethod("ShowWaveFallback") != null &&
                    Mathf.Approximately(GunArmyGame.WaveFallbackDelay, 1f),
                    "失败结算页未构建，警戒线失守后将短暂提示并自动回退上一波");
                Add(results, "波次剩余怪物", typeof(GunArmyGame).GetProperty("RemainingWaveEnemyCount") != null &&
                    FindSceneObject(sceneObjects, "Wave Text")?.GetComponent<Text>() != null,
                    $"本波剩余={game.RemainingWaveEnemyCount}，当前场上={game.RemainingEnemyCount}");
                Add(results, "异步联网客户端", game.NetworkClient != null &&
                    typeof(IGunArmyClientTransport).IsInterface &&
                    typeof(GunArmyTcpClientTransport).GetProperty("Completion") != null &&
                    typeof(GunArmyNetworkClient).GetProperty("ServerHost") != null &&
                    typeof(GunArmyNetworkClient).GetProperty("ServerPort") != null &&
                    typeof(GunArmyNetworkClient).GetProperty("DisplayName") != null,
                     game.NetworkClient == null ? "客户端未创建" : $"状态={game.NetworkClient.State}，不请求排行榜");
                Add(results, "好友与聊天", game.NetworkClient != null &&
                    typeof(GunArmyNetworkClient).GetMethod("SendFriendRequest") != null &&
                    typeof(GunArmyNetworkClient).GetMethod("RespondToFriendRequest") != null &&
                    typeof(GunArmyNetworkClient).GetMethod("RemoveFriend") != null &&
                    typeof(GunArmyNetworkClient).GetMethod("SendPrivateChat") != null &&
                    FindSceneObject(sceneObjects, "Social Panel") != null &&
                    FindSceneObject(sceneObjects, "Social Chat Input")?.GetComponent<InputField>() != null &&
                    FindSceneObject(sceneObjects, "Social Send Chat")?.GetComponent<Button>() != null &&
                    FindSceneObject(sceneObjects, "Social Chat Mode") == null,
                    "选择好友后可直接编辑并发送私信，不再显示聊天模式切换按钮");
                Add(results, "游戏内已删除排行榜", FindSceneObject(sceneObjects, "Leaderboard Panel") == null &&
                    FindSceneObject(sceneObjects, "Open Leaderboard") == null &&
                    FindSceneObject(sceneObjects, "Ranking 秒伤 Tab") == null &&
                    FindSceneObject(sceneObjects, "Ranking Wave Tab") == null,
                     "不创建排行榜按钮、面板和波次/秒伤页签");
                Add(results, "好友申请与删除",
                    FindSceneObject(sceneObjects, "Friend Request Panel") != null &&
                    FindSceneObject(sceneObjects, "Accept Friend Request")?.GetComponent<Button>() != null &&
                    FindSceneObject(sceneObjects, "Reject Friend Request")?.GetComponent<Button>() != null &&
                    FindSceneObject(sceneObjects, "Social Remove Friend")?.GetComponent<Button>() != null &&
                    FindSceneObject(sceneObjects, "Friend Removal Panel") != null &&
                    FindSceneObject(sceneObjects, "Confirm Friend Removal")?.GetComponent<Button>() != null &&
                    FindSceneObject(sceneObjects, "Cancel Friend Removal")?.GetComponent<Button>() != null,
                    "好友申请使用同意/拒绝弹窗，好友支持二次确认删除");
                Add(results, "子弹飞行速度", Mathf.Approximately(GunArmyGame.ProjectileSpeedMultiplier, 2f),
                    $"角色与炮塔子弹速度倍率={GunArmyGame.ProjectileSpeedMultiplier:0.0}");
                Add(results, "安全区", FindSceneObject(sceneObjects, "Safe Area") != null,
                    "安全区对象已构建");
                Add(results, "头像资料入口", hero != null && hero.GetComponent<Button>() != null && collection != null,
                    "局内头像带按钮，资料面板已构建");
                Add(results, "单枪秒伤入口", firstCard != null && firstCard.GetComponent<Button>() != null &&
                    FindSceneObject(sceneObjects, "Weapon Detail Panel") != null,
                    "枪械卡片和逐炮塔秒伤面板已构建");
                Add(results, "游戏内无排行入口", FindSceneObject(sceneObjects, "Open Leaderboard") == null &&
                    FindSceneObject(sceneObjects, "Leaderboard Panel") == null,
                     "游戏界面不显示或打开排行榜");
                Add(results, "9.18界面接线", FindSceneObject(sceneObjects, "Chest Card Frame")?.GetComponent<Image>() != null &&
                    FindSceneObject(sceneObjects, "Chest Weapon Silhouette")?.GetComponent<Image>() != null &&
                    FindSceneObject(sceneObjects, "Chest Odds Toggle") == null &&
                    FindSceneObject(sceneObjects, "Open Weapon Catalog")?.GetComponent<Button>() != null &&
                    FindSceneObject(sceneObjects, "Profile Gun Slot 5") != null &&
                    FindSceneObject(sceneObjects, "Upgrade Row 2") != null &&
                    FindSceneObject(sceneObjects, "Ranking 秒伤 Tab") == null &&
                    FindSceneObject(sceneObjects, "Ranking Wave Tab") == null &&
                    FindSceneObject(sceneObjects, "Damage Numbers Toggle")?.GetComponent<Button>() != null,
                    "开箱、资料、强化、设置入口已构建，游戏内不创建排行页签");
                var tutorialArtwork = FindSceneObject(sceneObjects, "Tutorial Page Artwork")?.GetComponent<RectTransform>();
                var tutorialClose = FindSceneObject(sceneObjects, "Close Tutorial")?.GetComponent<RectTransform>();
                var tutorialNext = FindSceneObject(sceneObjects, "Tutorial Next")?.GetComponent<RectTransform>();
                var tutorialCloseButton = FindSceneObject(sceneObjects, "Close Tutorial")?.GetComponent<Button>();
                var tutorialNextButton = FindSceneObject(sceneObjects, "Tutorial Next")?.GetComponent<Button>();
                var tutorialAssetsComplete = Resources.Load<Sprite>("GunArmyArt/UI/Tutorial20260923/tutorial_page_1") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/Tutorial20260923/tutorial_page_2") != null &&
                    Resources.Load<Sprite>("GunArmyArt/UI/Tutorial20260923/tutorial_page_3") != null;
                Add(results, "新手引导美术界面", tutorialAssetsComplete && tutorialArtwork != null &&
                    FindSceneObject(sceneObjects, "Tutorial Title") == null &&
                    FindSceneObject(sceneObjects, "Tutorial Text") == null &&
                    tutorialCloseButton != null && tutorialCloseButton.image != null &&
                    tutorialCloseButton.image.color.a <= 0.01f &&
                    tutorialNextButton != null && tutorialNextButton.image != null &&
                    tutorialNextButton.image.color.a <= 0.01f &&
                    ContainsAnchors(tutorialArtwork, tutorialClose) && ContainsAnchors(tutorialArtwork, tutorialNext),
                    "三张完整参考图作为最终画面，关闭与翻页使用透明热区且无重复动态文字");
                Add(results, "平台分享直达", FindSceneObject(sceneObjects, "Platform Benefits") == null &&
                    FindSceneObject(sceneObjects, "Share Reward") == null,
                    "分享入口不再创建中间弹窗");
                var catalogPanel = FindSceneObject(sceneObjects, "Weapon Catalog Panel");
                var catalogBackground = FindSceneObject(sceneObjects, "Catalog Background");
                var catalogTitle = FindSceneObject(sceneObjects, "Weapon Catalog Title")?.GetComponent<Text>();
                Add(results, "Weapon catalog header cleanup", catalogPanel != null &&
                    catalogBackground?.GetComponent<RawImage>() != null &&
                    catalogTitle != null && catalogTitle.text == "枪械图鉴",
                    "Catalog uses a cropped neutral background without baked ranking tabs");
                var catalogWeaponIcons = sceneObjects
                    .Where(item => item.name == "Weapon Icon")
                    .Select(item => item.GetComponent<RectTransform>())
                    .Where(item => item != null)
                    .ToArray();
                var catalogWeaponTexts = sceneObjects
                    .Where(item => item.name == "Weapon Detail")
                    .Select(item => item.GetComponent<RectTransform>())
                    .Where(item => item != null)
                    .ToArray();
                var catalogRowsAligned = catalogWeaponIcons.Length == WeaponCatalog.All.Length &&
                    catalogWeaponTexts.Length == WeaponCatalog.All.Length &&
                    catalogWeaponIcons.All(item =>
                        Mathf.Abs(item.anchorMin.x - 0.165f) < 0.001f &&
                        Mathf.Abs(item.anchorMax.x - 0.295f) < 0.001f &&
                        Mathf.Abs(item.anchorMin.y - 0.1f) < 0.001f &&
                        Mathf.Abs(item.anchorMax.y - 0.9f) < 0.001f) &&
                    catalogWeaponTexts.All(item => item.anchorMin.x >= 0.315f);
                Add(results, "图鉴枪械与边框对齐", catalogRowsAligned,
                    $"枪械图标={catalogWeaponIcons.Length}/40，说明文字={catalogWeaponTexts.Length}/40");
                var settingsBackground = FindSceneObject(sceneObjects, "Settings Background")?.GetComponent<RectTransform>();
                var settingsClose = FindSceneObject(sceneObjects, "Close Settings")?.GetComponent<RectTransform>();
                var settingsMusicToggle = FindSceneObject(sceneObjects, "Music Toggle")?.GetComponent<RectTransform>();
                var settingsSoundToggle = FindSceneObject(sceneObjects, "Settings Sound Toggle")?.GetComponent<RectTransform>();
                var settingsVibrationToggle = FindSceneObject(sceneObjects, "Settings Vibration Toggle")?.GetComponent<RectTransform>();
                var settingsDamageToggle = FindSceneObject(sceneObjects, "Damage Numbers Toggle")?.GetComponent<RectTransform>();
                var settingsMusicVolumeSlider = FindSceneObject(sceneObjects, "Music Volume Slider")?.GetComponent<RectTransform>();
                var settingsSoundVolumeSlider = FindSceneObject(sceneObjects, "Sound Volume Slider")?.GetComponent<RectTransform>();
                var settingsControls = new[]
                {
                    settingsClose, settingsMusicToggle, settingsSoundToggle, settingsVibrationToggle,
                    settingsDamageToggle, settingsMusicVolumeSlider, settingsSoundVolumeSlider
                };
                var settingsLayoutContained = settingsBackground != null &&
                    settingsControls.All(item => ContainsAnchors(settingsBackground, item)) &&
                    settingsMusicVolumeSlider.anchorMin.y > settingsSoundToggle.anchorMax.y &&
                    settingsSoundVolumeSlider.anchorMin.y > settingsVibrationToggle.anchorMax.y &&
                    settingsMusicToggle.anchorMin.y > settingsSoundToggle.anchorMax.y &&
                    settingsSoundToggle.anchorMin.y > settingsVibrationToggle.anchorMax.y &&
                    settingsVibrationToggle.anchorMin.y > settingsDamageToggle.anchorMax.y;
                Add(results, "Settings panel contained layout", settingsLayoutContained,
                    settingsLayoutContained
                        ? "四个开关及两组音量控件均位于对应行内且互不重叠"
                        : "设置控件超出面板或侵入相邻设置行");
                var chestBackdropClose = FindSceneObject(sceneObjects, "Chest Backdrop Close")?.GetComponent<Button>();
                var chestClosedGraphic = FindSceneObject(sceneObjects, "Chest Closed")?.GetComponent<Image>();
                var chestOpenGraphic = FindSceneObject(sceneObjects, "Chest Open")?.GetComponent<Image>();
                var chestMakeupButton = FindSceneObject(sceneObjects, "Chest Makeup Difference")?.GetComponent<Button>();
                var chestBuyLayout = FindSceneObject(sceneObjects, "Chest Offer")?.GetComponent<RectTransform>();
                var chestSkipLayout = FindSceneObject(sceneObjects, "Skip Chest")?.GetComponent<RectTransform>();
                var chestMakeupLayout = chestMakeupButton?.GetComponent<RectTransform>();
                var chestMakeupLimitWave1 = GunArmyProgression.ChestMakeupDifferenceLimit(
                    1, new GunArmySaveData { CoinMultiplier = 1f });
                var chestMakeupLimitWave200 = GunArmyProgression.ChestMakeupDifferenceLimit(
                    GunArmyLevelDesign.MaximumLevel, new GunArmySaveData { CoinMultiplier = 1f });
                var chestMakeupEligibility =
                    GunArmyProgression.ChestMakeupDifferenceMinimum == 50000L &&
                    chestMakeupLimitWave1 == 50000L &&
                    chestMakeupLimitWave200 > chestMakeupLimitWave1 &&
                    GunArmyProgression.CanMakeUpChestDifference(0L, 49999L, 100000L) &&
                    GunArmyProgression.CanMakeUpChestDifference(0L, 50000L, 100000L) &&
                    GunArmyProgression.CanMakeUpChestDifference(120L, 50000L, 100000L) &&
                    GunArmyProgression.CanMakeUpChestDifference(100000L, 200000L, 100000L) &&
                    !GunArmyProgression.CanMakeUpChestDifference(99999L, 200000L, 100000L) &&
                    !GunArmyProgression.CanMakeUpChestDifference(200L, 200L, 100L) &&
                    GunArmyProgression.ChestMakeupAmount(0L, 49999L, 100000L) == 50000L &&
                    GunArmyProgression.ChestMakeupAmount(0L, 60000L, 100000L) == 60000L &&
                    GunArmyProgression.ChestMakeupAmount(0L, 100001L, 100000L) == 0L;
                var chestMakeupPurchaseSample = new GunArmySaveData { Coins = 100L };
                GunArmySave.AddCoins(chestMakeupPurchaseSample, 100L);
                var chestMakeupClearsCoins = GunArmySave.TrySpendCoins(chestMakeupPurchaseSample, 200L) &&
                    chestMakeupPurchaseSample.Coins == 0L;
                var chestMakeupLayoutValid = chestBuyLayout != null && chestSkipLayout != null &&
                    chestMakeupLayout != null &&
                    chestMakeupLayout.anchorMax.y <= Mathf.Min(chestBuyLayout.anchorMin.y, chestSkipLayout.anchorMin.y) &&
                    Mathf.Abs((chestMakeupLayout.anchorMin.x + chestMakeupLayout.anchorMax.x) * 0.5f - 0.5f) < 0.001f &&
                    chestBuyLayout.anchorMin.y >= 0.18f && chestSkipLayout.anchorMin.y >= 0.18f &&
                    chestMakeupLayout.anchorMax.x - chestMakeupLayout.anchorMin.x >= 0.44f &&
                    chestMakeupLayout.anchorMax.y - chestMakeupLayout.anchorMin.y >= 0.19f;
                var chestArtworkScaledDown = chestClosedGraphic != null && chestOpenGraphic != null &&
                    chestClosedGraphic.rectTransform.anchorMax.x - chestClosedGraphic.rectTransform.anchorMin.x <= 0.30f &&
                    chestOpenGraphic.rectTransform.anchorMax.x - chestOpenGraphic.rectTransform.anchorMin.x <= 0.33f;
                Add(results, "Chest blank-area close", chestBackdropClose != null &&
                    chestClosedGraphic != null && chestClosedGraphic.raycastTarget &&
                    chestOpenGraphic != null && chestOpenGraphic.raycastTarget,
                    "Blank backdrop closes the chest while chest artwork blocks accidental dismissal");
                Add(results, "Chest makeup-difference rewarded ad", chestMakeupButton != null &&
                    chestMakeupButton.GetComponent<Image>()?.sprite != null &&
                    typeof(GunArmyGame).GetMethod("WatchAdToMakeUpChestDifference") != null &&
                    typeof(GunArmyGame).GetMethod("CompleteChestOfferReveal") != null &&
                    chestMakeupEligibility && chestMakeupClearsCoins && chestMakeupLayoutValid &&
                    chestArtworkScaledDown,
                    $"补差价上限=最高波次重生收益×2，最低50000；第1波={chestMakeupLimitWave1}，第200波={chestMakeupLimitWave200}");
                var uniqueFixedWeapons = game.SaveData.Turrets.All(item => item != null &&
                    item.SlotIndex == WeaponCatalog.GetFixedSlotIndex(item.Type)) &&
                    game.SaveData.Turrets.Select(item => item.Type).Distinct().Count() == game.SaveData.Turrets.Count;
                Add(results, "自动部署保留枪械存档", placementConfirm == null && placementCancel == null &&
                    FindSceneObject(sceneObjects, "Placement Prompt") == null && uniqueFixedWeapons,
                    $"存档枪械={game.SaveData.Turrets.Count}，各类型索引唯一且保留成长数据={uniqueFixedWeapons}");
                var waveBannerImage = FindSceneObject(sceneObjects, "Wave Banner")?.GetComponent<Image>();
                var waveBannerLabel = FindSceneObject(sceneObjects, "Wave Banner Text")?.GetComponent<Text>();
                Add(results, "波次提示不阻挡操作", waveBannerImage != null && !waveBannerImage.raycastTarget &&
                    waveBannerLabel != null && !waveBannerLabel.raycastTarget,
                    "波次提示为纯视觉层，不拦截宝箱与其他游戏操作");
                Add(results, "波次提示美术框", waveBannerImage != null &&
                    waveBannerImage.sprite != null && waveBannerImage.type == Image.Type.Simple &&
                    waveBannerLabel != null && waveBannerLabel.alignment == TextAnchor.MiddleCenter &&
                    waveBannerLabel.color == Color.white,
                    "关卡提示使用美术修改文件夹的黑底边框，白字横纵居中");
                var rebirthGuideBackdrop = FindSceneObject(sceneObjects, "Rebirth Guide Panel")?.GetComponent<Image>();
                var rebirthGuideCard = FindSceneObject(sceneObjects, "Rebirth Guide Card")?.GetComponent<Image>();
                var rebirthGuideText = FindSceneObject(sceneObjects, "Rebirth Guide Detail")?.GetComponent<Text>();
                Add(results, "首次21关重生引导", rebirthGuideBackdrop != null &&
                    rebirthGuideBackdrop.color.a <= 0.01f && rebirthGuideCard != null &&
                    rebirthGuideCard.sprite != null && rebirthGuideText != null &&
                    rebirthGuideText.text == "解锁重生功能\n重生可以提供金币倍率和大量金币\n点击其他处关闭" &&
                    rebirthGuideText.alignment == TextAnchor.MiddleCenter &&
                    rebirthGuideText.color == Color.white &&
                    FindSceneObject(sceneObjects, "Open Rebirth From Guide") == null &&
                    FindSceneObject(sceneObjects, "Dismiss Rebirth Guide")?.GetComponent<Button>() != null,
                    "首次到达第21关时显示5秒黑底白字提示，不暂停游戏、不遮暗其他画面");
                Add(results, "放置操作栏已移除", FindSceneObject(sceneObjects, "Placement Action Bar") == null &&
                    FindSceneObject(sceneObjects, "Pause Button") == null && FindSceneObject(sceneObjects, "Pause Panel") == null,
                    "正式玩法不再显示放置确认、取消或暂停控件");
                var homeChestHotspot = FindSceneObject(sceneObjects, "Open Home Chest")?.GetComponent<Button>();
                var homeChestImage = homeChestHotspot?.targetGraphic as Image;
                Add(results, "基地宝箱交互", FindSceneObject(sceneObjects, "Home Base Chest") != null &&
                    FindSceneObject(sceneObjects, "Home Base Chest")?.GetComponent<GunArmyHomeChestIndicator>() != null &&
                    homeChestHotspot != null && homeChestHotspot.targetGraphic != null &&
                    homeChestHotspot.targetGraphic.raycastTarget &&
                    homeChestImage != null && homeChestImage.sprite != null && homeChestImage.sprite.name == "btn_chest" &&
                    homeChestImage.color.a > 0.99f &&
                    homeChestHotspot.GetComponent<GunArmyUIReveal>() == null &&
                    game.IsNearHomeChest,
                    "底图开箱按钮使用9.29图片并保留原宝箱点击回调");
                Add(results, "局内枪械详情已移除",
                    FindSceneObject(sceneObjects, "Turret Detail") == null &&
                    FindSceneObject(sceneObjects, "Close Turret Detail") == null &&
                    typeof(GunArmyUI).GetMethod("ShowTurretDetails") == null &&
                    typeof(GunArmyUI).GetMethod("HideTurretDetails") == null,
                    "局内不再创建枪械详情面板、关闭按钮或对应入口");
                var compactStatPanel = FindSceneObject(sceneObjects, "HUD Stat Panel")?.transform as RectTransform;
                var compactHudTexts = new[] { "Wave", "Coins", "Multiplier", "Total 秒伤" }
                    .Select(name => FindSceneObject(sceneObjects, name)?.GetComponent<Text>()).ToArray();
                Add(results, "抖音安全区顶部状态栏", FindSceneObject(sceneObjects, "Top Status Bar") == null &&
                    hero != null && compactStatPanel != null && compactStatPanel.anchorMax.x <= 0.73f &&
                    compactHudTexts.All(text => text != null && text.fontSize <= 18) &&
                    FindSceneObject(sceneObjects, "HUD Rebirth")?.GetComponent<Button>() != null &&
                    FindSceneObject(sceneObjects, "Health Bar") == null,
                    "顶部四项信息栏按交付原图比例显示，右侧为抖音平台按钮预留空白");
                var desertFloor = FindSceneObject(sceneObjects, "Arena Floor")?.GetComponent<SpriteRenderer>();
                Add(results, "9.29战斗底图", GunArmyArt.BattleDesert != null && desertFloor != null &&
                    desertFloor.sprite == GunArmyArt.BattleDesert &&
                    FindSceneObject(sceneObjects, "HUD Info Strip") == null &&
                    FindSceneObject(sceneObjects, "World Road 1")?.activeSelf == false &&
                    FindSceneObject(sceneObjects, "Base Defense Ring")?.activeSelf == false,
                    "已使用9.29更新底图，旧道路、圆环与 HUD 信息条不再遮挡画面");
                Add(results, "角色与摇杆已移除", FindSceneObject(sceneObjects, "Joystick Base") == null &&
                    FindSceneObject(sceneObjects, "Joystick Knob") == null && game.Player == null,
                    "个人战场不再创建可移动角色与摇杆");
                Add(results, "好友观战入口已删除", FindSceneObject(sceneObjects, "Open Friend Watch") == null &&
                    FindSceneObject(sceneObjects, "Spectator Panel") == null,
                    "好友列表不再提供观战入口");
                var miniMapBaseCount = sceneObjects.Count(item =>
                    item.name == "Mini Map Home Base" || item.name.StartsWith("Mini Map Visitor ", StringComparison.Ordinal));
                Add(results, "大地图控件已移除", FindSceneObject(sceneObjects, "Mini Map") == null &&
                    FindSceneObject(sceneObjects, "Mini Map Player") == null && miniMapBaseCount == 0 &&
                    FindSceneObject(sceneObjects, "Open Visitor Directory") == null &&
                    FindSceneObject(sceneObjects, "Navigation Direction") == null,
                    "八基地小地图、串门和导航入口均未创建");
                var roadCount = sceneObjects.Count(item => item.name.StartsWith("World Road ", StringComparison.Ordinal));
                var regionCount = sceneObjects.Count(item => item.name.StartsWith("World Region ", StringComparison.Ordinal));
                var enemyGateCount = sceneObjects.Count(item => item.name.StartsWith("Enemy Gate ", StringComparison.Ordinal) &&
                    item.transform.parent == game.transform);
                var flowArrowCount = sceneObjects.Count(item => item.name.StartsWith("Road Flow Arrow ", StringComparison.Ordinal));
                var baseChestCount = sceneObjects.Count(item => item.name == "Home Base Chest" ||
                    item.name == "Visitor Base Chest");
                Add(results, "单条纵向战斗道路", roadCount == 1 && regionCount == 1 &&
                    baseChestCount == 1 && FindSceneObject(sceneObjects, "Personal Base Region") != null &&
                    FindSceneObject(sceneObjects, "Central Empty Plaza") == null,
                    $"战斗道路={roadCount}，个人基地区域={regionCount}，基地宝箱={baseChestCount}");
                Add(results, "单路进攻视觉引导", enemyGateCount == 1 && flowArrowCount == 5 &&
                    FindSceneObject(sceneObjects, "Base Defense Ring")?.GetComponent<GunArmyBaseThreatPulse>() != null &&
                    FindSceneObject(sceneObjects, "Base Warning Line")?.GetComponent<GunArmyWarningLinePulse>() != null,
                    $"出生门={enemyGateCount}，流向箭头={flowArrowCount}，基地预警环与警戒线已构建");
                Add(results, "Region HUD without acceleration",
                    FindSceneObject(sceneObjects, "Current World Region")?.GetComponent<Text>() != null &&
                    FindSceneObject(sceneObjects, "Acceleration Button") == null &&
                    FindSceneObject(sceneObjects, "Sprint Button") == null,
                    "Region text remains while acceleration controls are absent");

                RunLaneGeometryFunctionalCheck(results, game);
                RunLevelDesignFunctionalCheck(results, sceneObjects);
                RunLegacyTurretSlotMigrationCheck(results);
                RunCombatReadabilityFunctionalCheck(results, game, sceneObjects);
                RunTargetingFunctionalCheck(results, game);
                RunSimpleEnemyStatsFunctionalCheck(results, game);
                RunWeaponVisualFunctionalCheck(results, sceneObjects);
                RunPiercingFunctionalCheck(results, game);
                RunUiFunctionalChecks(results, sceneObjects);
                RunSettingsFunctionalCheck(results, game, sceneObjects);

                var platform = GunArmyPlatformService.Current;
                Add(results, "编辑器平台模拟", platform != null && platform.PlatformName == "Editor Mock" &&
                    platform.SupportsShare && platform.SupportsRewardedVideo && platform.SupportsPurchase &&
                    !platform.SupportsFriendLeaderboard,
                    platform == null ? "平台服务为空" : $"平台={platform.PlatformName}");

                GunArmyDamageText.Spawn(game.BasePosition, 2600000f, false);
                var damageText = Resources.FindObjectsOfTypeAll<GunArmyDamageText>()
                    .FirstOrDefault(item => item != null && item.gameObject.activeInHierarchy);
                var compactText = damageText?.GetComponent<TextMesh>()?.text;
                var damageOutline = damageText?.transform.Find("Damage Number Outline")?.GetComponent<TextMesh>();
                var outlineRenderer = damageOutline?.GetComponent<MeshRenderer>();
                Add(results, "伤害数字简写与描边", damageText != null && compactText == "2.6M" &&
                    damageText.GetComponent<MeshRenderer>() != null && damageText.GetComponent<SpriteRenderer>() == null &&
                    damageOutline != null && damageOutline.text == compactText && damageOutline.color == Color.black &&
                    outlineRenderer != null && outlineRenderer.sortingOrder < damageText.GetComponent<MeshRenderer>().sortingOrder,
                    damageText == null
                        ? "未生成伤害数字"
                        : $"简写={compactText}，黑色描边={damageOutline != null}");
                if (damageText != null) GunArmyPool.Despawn(damageText.gameObject);

                var relevantErrors = RuntimeErrors.Where(item => item.IndexOf("GunArmy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    item.IndexOf("NullReference", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                Add(results, "运行时异常", relevantErrors.Length == 0,
                    relevantErrors.Length == 0 ? "审计期间未捕获 GunArmy/NullReference 异常" : string.Join(" | ", relevantErrors));
            }
            catch (Exception exception)
            {
                results.Add(new AuditResult("审计执行", false, exception.ToString()));
            }
            CaptureScreenshotAndFinish(results);
        }

        private static void RunLegacyTurretSlotMigrationCheck(List<AuditResult> results)
        {
            var sample = new GunArmySaveData
            {
                WeaponCollection = new List<WeaponProgressData>
                {
                    new WeaponProgressData { Type = WeaponType.Pistol, Unlocked = true, Quality = WeaponQuality.Normal },
                    new WeaponProgressData { Type = WeaponType.Shotgun, Unlocked = true, Quality = WeaponQuality.Shiny },
                    new WeaponProgressData { Type = WeaponType.Rifle, Unlocked = true, Quality = WeaponQuality.Electric }
                },
                Turrets = new List<GunArmyTurretPlacementData>
                {
                    new GunArmyTurretPlacementData { SlotIndex = 0, Type = WeaponType.Pistol },
                    new GunArmyTurretPlacementData { SlotIndex = 7, Type = WeaponType.Pistol },
                    new GunArmyTurretPlacementData { SlotIndex = 40, Type = WeaponType.Shotgun },
                    new GunArmyTurretPlacementData { SlotIndex = 41, Type = WeaponType.Rifle }
                }
            };
            var normalize = typeof(GunArmySave).GetMethod("Normalize",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            normalize?.Invoke(null, new object[] { sample });
            var slots = sample.Turrets.Select(item => item.SlotIndex).ToArray();
            var migrated = normalize != null && sample.SaveVersion == 14 && sample.Turrets.Count == 3 &&
                sample.Turrets.Select(item => item.Type).Distinct().Count() == 3 &&
                sample.Turrets.All(item => item.SlotIndex == WeaponCatalog.GetFixedSlotIndex(item.Type));
            Add(results, "旧自由放置存档迁移", migrated,
                $"同名已合并，固定槽位=[{string.Join(",", slots)}]，版本={sample.SaveVersion}");
        }

        private static void RunLaneGeometryFunctionalCheck(List<AuditResult> results, GunArmyGame game)
        {
            var outward = GunArmyGame.GetBaseOutwardDirection(game.BasePosition);
            var lateral = new Vector2(-outward.y, outward.x);
            var expectedColumnViewportOffsets = new[]
            {
                -0.356198f, -0.207741f, 0.200882f, 0.357668f
            };
            var expectedRowViewportOffsets = new[]
            {
                -0.363820f, -0.285588f, -0.207609f, -0.131015f, -0.052910f,
                0.023936f, 0.101285f, 0.179516f, 0.257370f, 0.336735f
            };
            var lateralColumns = new HashSet<int>();
            var longitudinalRows = new HashSet<int>();
            var slotsValid = true;
            var slotsMatchArtwork = true;
            var camera = Camera.main;
            var halfHeight = camera != null && camera.orthographic ? camera.orthographicSize : GunArmyGame.ArenaHalfHeight;
            var aspect = camera != null && camera.aspect > 0.01f ? camera.aspect : 2041f / 3969f;
            var halfWidth = halfHeight * aspect;
            for (var index = 0; index < GunArmyGame.TurretSlotCount; index++)
            {
                var slotPosition = GunArmyGame.GetTurretSlotPosition(index);
                var offset = slotPosition - game.BasePosition;
                var forward = Vector2.Dot(offset, outward);
                var side = Vector2.Dot(offset, lateral);
                lateralColumns.Add(Mathf.RoundToInt(side * 100f));
                longitudinalRows.Add(Mathf.RoundToInt(forward * 100f));
                slotsValid &= forward >= -0.25f && forward <= 11.1f && Mathf.Abs(side) > 1.6f;
                var column = index / 10;
                var row = index % 10;
                var viewportOffset = new Vector2(slotPosition.x / (halfWidth * 2f),
                    slotPosition.y / (halfHeight * 2f));
                slotsMatchArtwork &= Vector2.Distance(viewportOffset,
                    new Vector2(expectedColumnViewportOffsets[column], expectedRowViewportOffsets[row])) < 0.001f;
            }

            var baseValid = Mathf.Abs(game.BasePosition.x) < 0.01f && game.BasePosition.y < 0f &&
                game.VisitorBases.Count == 0;
            var placementFramingValid = true;
            for (var index = 0; index < GunArmyGame.TurretSlotCount; index++)
            {
                var offset = GunArmyGame.GetTurretSlotPosition(index) - GunArmyGame.PlacementCameraPosition;
                placementFramingValid &= Mathf.Abs(Vector2.Dot(offset, outward)) <= 6.25f &&
                    Mathf.Abs(Vector2.Dot(offset, lateral)) <= 4.1f;
            }
            var spawnMethod = typeof(GunArmyGame).GetMethod("RandomEdgePosition",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var spawnsValid = spawnMethod != null;
            for (var index = 0; index < 24 && spawnsValid; index++)
            {
                var spawn = (Vector2)spawnMethod.Invoke(null, null);
                var offset = spawn - game.BasePosition;
                spawnsValid &= Mathf.Abs(Vector2.Dot(offset, outward) -
                    (GunArmyGame.CombatRoadLength + GunArmyGame.EnemySpawnExtraDistance)) < 0.05f &&
                    Mathf.Abs(Vector2.Dot(offset, lateral)) <= GunArmyGame.EnemySpawnLateralSpacing + 0.001f;
            }

            const float regularEnemyRadius = 0.82f * 0.52f;
            const float bossRadius = 1.8f * 0.52f;
            var outsideRoad = game.BasePosition + outward * 5f + lateral * 4f;
            var clampedRegular = GunArmyGame.ClampEnemyToRoad(outsideRoad, regularEnemyRadius);
            var clampedBoss = GunArmyGame.ClampEnemyToRoad(outsideRoad, bossRadius);
            var regularSide = Mathf.Abs(Vector2.Dot(clampedRegular - game.BasePosition, lateral));
            var bossSide = Mathf.Abs(Vector2.Dot(clampedBoss - game.BasePosition, lateral));
            var enemyBoundsStayInsideRoad =
                regularSide + regularEnemyRadius <= GunArmyGame.WorldRoadHalfWidth + 0.001f &&
                bossSide + Mathf.Min(bossRadius, GunArmyGame.WorldRoadHalfWidth) <=
                GunArmyGame.WorldRoadHalfWidth + 0.001f;

            Add(results, "实际个人基地与纵向兵路", baseValid && slotsValid && lateralColumns.Count == 4 &&
                longitudinalRows.Count == 10 && slotsMatchArtwork && spawnsValid && placementFramingValid &&
                enemyBoundsStayInsideRoad,
                $"个人基地={baseValid}，孔位={lateralColumns.Count}列×{longitudinalRows.Count}排，对齐底图={slotsMatchArtwork}，" +
                $"槽位边界={slotsValid}，顶部刷怪={spawnsValid}，怪物不越黄线={enemyBoundsStayInsideRoad}，放置取景={placementFramingValid}");
        }

        private static void RunLevelDesignFunctionalCheck(List<AuditResult> results, GameObject[] sceneObjects)
        {
            var levelOne = GunArmyLevelDesign.GetPlan(1);
            var levelTwo = GunArmyLevelDesign.GetPlan(2);
            var level199 = GunArmyLevelDesign.GetPlan(199);
            var level20 = GunArmyLevelDesign.GetPlan(20);
            var level40 = GunArmyLevelDesign.GetPlan(40);
            var level60 = GunArmyLevelDesign.GetPlan(60);
            var level80 = GunArmyLevelDesign.GetPlan(80);
            var level100 = GunArmyLevelDesign.GetPlan(100);
            var level120 = GunArmyLevelDesign.GetPlan(120);
            var level140 = GunArmyLevelDesign.GetPlan(140);
            var level160 = GunArmyLevelDesign.GetPlan(160);
            var level180 = GunArmyLevelDesign.GetPlan(180);
            var level200 = GunArmyLevelDesign.GetPlan(200);
            var dpsOne = GunArmyLevelDesign.StandardDps(1);
            var dps120 = GunArmyLevelDesign.StandardDps(120);
            var dps200 = GunArmyLevelDesign.StandardDps(200);
            var priceOne = GunArmyLevelDesign.StandardWeaponPrice(1);
            var price120 = GunArmyLevelDesign.StandardWeaponPrice(120);
            var price200 = GunArmyLevelDesign.StandardWeaponPrice(200);
            var curveValid = Math.Abs(dpsOne - 15d) < 0.01d &&
                Math.Abs(dps120 - 10000000d) / 10000000d < 0.000001d &&
                Math.Abs(dps200 - 1000000000000d) / 1000000000000d < 0.000001d &&
                Math.Abs(priceOne - 20d) < 0.01d &&
                Math.Abs(price120 - 200000000d) / 200000000d < 0.000001d &&
                Math.Abs(price200 - 224000000000d) / 224000000000d < 0.000001d;
            var healthValid = Mathf.Approximately(
                    GunArmyLevelDesign.EnemyHealth(1, GunArmyEnemyBalanceClass.Normal), 8.4f) &&
                Mathf.Approximately(
                    GunArmyLevelDesign.EnemyHealth(1, GunArmyEnemyBalanceClass.Weight), 26.6f) &&
                Mathf.Approximately(
                    GunArmyLevelDesign.EnemyHealth(120, GunArmyEnemyBalanceClass.Normal), 8000000f) &&
                Mathf.Approximately(
                    GunArmyLevelDesign.EnemyHealth(120, GunArmyEnemyBalanceClass.Weight), 25000000f) &&
                GunArmyLevelDesign.EnemyHealth(20, GunArmyEnemyBalanceClass.Boss1) >
                    GunArmyLevelDesign.EnemyHealth(20, GunArmyEnemyBalanceClass.Weight) &&
                GunArmyLevelDesign.EnemyHealth(40, GunArmyEnemyBalanceClass.Boss2) >
                    GunArmyLevelDesign.EnemyHealth(40, GunArmyEnemyBalanceClass.Boss1);
            var plansValid = levelOne.BatchCount == 4 && levelOne.NormalCount == 8 &&
                levelOne.WeightCount == 0 && Mathf.Approximately(levelOne.UnitInterval, 1.2f) &&
                levelTwo.NormalCount == 20 && levelTwo.WeightCount == 1 &&
                Mathf.Approximately(levelTwo.UnitInterval, 0.35f) &&
                level199.BatchCount == 8 && level199.NormalCount == 83 &&
                level199.WeightCount == 20 && !level199.IsBossLevel &&
                level20.IsBossLevel && !level20.UsesBoss2Health && level20.TotalPlannedCount == 30 &&
                level40.IsBossLevel && level40.UsesBoss2Health &&
                level60.IsBossLevel && !level60.UsesBoss2Health &&
                level80.IsBossLevel && level80.UsesBoss2Health &&
                level100.IsBossLevel && !level100.UsesBoss2Health &&
                level120.IsBossLevel && level120.UsesBoss2Health &&
                level140.IsBossLevel && !level140.UsesBoss2Health &&
                level160.IsBossLevel && level160.UsesBoss2Health &&
                level180.IsBossLevel && !level180.UsesBoss2Health &&
                level200.IsBossLevel && level200.UsesBoss2Health &&
                level200.BatchCount == 8 && level200.NormalCount == 84 &&
                level200.WeightCount == 20 && level200.TotalPlannedCount == 105;
            var themesValid = GunArmyArt.GetEnemyTheme(1) == GunArmyEnemyTheme.Skeleton &&
                GunArmyArt.GetEnemyTheme(40) == GunArmyEnemyTheme.Skeleton &&
                GunArmyArt.GetEnemyTheme(41) == GunArmyEnemyTheme.Zombie &&
                GunArmyArt.GetEnemyTheme(81) == GunArmyEnemyTheme.Wolf &&
                GunArmyArt.GetEnemyTheme(121) == GunArmyEnemyTheme.Slime &&
                GunArmyArt.GetEnemyTheme(161) == GunArmyEnemyTheme.Element &&
                GunArmyArt.GetEnemyVariantCount(GunArmyEnemyTheme.Skeleton) == 7 &&
                GunArmyArt.GetEnemyVariantCount(GunArmyEnemyTheme.Zombie) == 4 &&
                GunArmyArt.GetEnemyVariantCount(GunArmyEnemyTheme.Wolf) == 8 &&
                GunArmyArt.GetEnemyVariantCount(GunArmyEnemyTheme.Slime) == 7 &&
                GunArmyArt.GetEnemyVariantCount(GunArmyEnemyTheme.Element) == 5 &&
                GunArmyArt.GetFallbackEnemySpine(GunArmyEnemyTheme.Skeleton, false) ==
                    "Skeletons/skeleton_1" &&
                GunArmyArt.GetFallbackEnemySpine(GunArmyEnemyTheme.Skeleton, true) ==
                    "Skeletons/skeleton_boss_1";
            var themeArtValid =
                Resources.Load<Material>("GunArmyArt/Enemies/Spine/SpineRuntimeBase")?.shader?.name ==
                    "Spine/Skeleton" &&
                GunArmySpineEnemyView.IsAvailableFor("Skeletons/skeleton_1") &&
                GunArmySpineEnemyView.IsAvailableFor("Skeletons/skeleton_2") &&
                GunArmySpineEnemyView.IsAvailableFor("Skeletons/skeleton_3") &&
                GunArmySpineEnemyView.IsAvailableFor("Skeletons/skeleton_4") &&
                GunArmySpineEnemyView.IsAvailableFor("Skeletons/skeleton_5") &&
                GunArmySpineEnemyView.IsAvailableFor("Skeletons/skeleton_6") &&
                GunArmySpineEnemyView.IsAvailableFor("Skeletons/skeleton_7") &&
                GunArmySpineEnemyView.IsAvailableFor("Skeletons/skeleton_boss_1") &&
                GunArmySpineEnemyView.IsAvailableFor("Skeletons/skeleton_boss_2") &&
                GunArmySpineEnemyView.IsAvailableFor("g1_bc_2") &&
                GunArmySpineEnemyView.IsAvailableFor("g1_bc_3") &&
                GunArmySpineEnemyView.IsAvailableFor("g1_bc_4") &&
                GunArmySpineEnemyView.IsAvailableFor("g1_bc_5") &&
                GunArmySpineEnemyView.IsAvailableFor("g1_boss_2_V2") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_1") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_2") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_3") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_4") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_5") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_6") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_7") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_8") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_boss_1") &&
                GunArmySpineEnemyView.IsAvailableFor("Wolf/wolf_boss_2") &&
                GunArmySpineEnemyView.IsAvailableFor("Element/element_1") &&
                GunArmySpineEnemyView.IsAvailableFor("Element/element_2") &&
                GunArmySpineEnemyView.IsAvailableFor("Element/element_3") &&
                GunArmySpineEnemyView.IsAvailableFor("Element/element_4") &&
                GunArmySpineEnemyView.IsAvailableFor("Element/element_5") &&
                GunArmySpineEnemyView.IsAvailableFor("Element/element_boss_1") &&
                GunArmySpineEnemyView.IsAvailableFor("Element/element_boss_2") &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/wolf_fire") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/wolf_shadow") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/wolf_ice") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/spike_wolf") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/armor_wolf") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/eye_wolf") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/bone_wolf") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/mineral_wolf") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/boss_flame") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Wolf/boss_dark") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Slime/slime_pumpkin") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Slime/slime_vampire") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Slime/slime_ghost") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Slime/slime_cat") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Slime/slime_witch") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Slime/slime_mummy") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Slime/slime_spider") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Slime/boss_tree_elder") != null &&
                Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/Slime/boss_zombie_king") != null;
            var activeSpineViews = Resources.FindObjectsOfTypeAll<GunArmySpineEnemyView>()
                .Where(item => item != null && item.gameObject.scene.IsValid() && item.gameObject.activeInHierarchy)
                .ToArray();
            var activeSpineModelsVisible = activeSpineViews.Length == 0 ||
                activeSpineViews.All(item => item.HasVisibleMesh);
            Add(results, "运行中怪物模型可见", activeSpineModelsVisible,
                $"活动Spine模型={activeSpineViews.Length}，具有可见网格={activeSpineViews.Count(item => item.HasVisibleMesh)}");
            var rewardsValid = GunArmyLevelDesign.BaseCoinReward(1, GunArmyEnemyBalanceClass.Normal) == 1 &&
                GunArmyLevelDesign.BaseCoinReward(1, GunArmyEnemyBalanceClass.Weight) == 2 &&
                GunArmyLevelDesign.BaseCoinReward(120, GunArmyEnemyBalanceClass.Normal) == 57 &&
                GunArmyLevelDesign.BaseCoinReward(200, GunArmyEnemyBalanceClass.Normal) == 326 &&
                GunArmyLevelDesign.BaseCoinReward(1, GunArmyEnemyBalanceClass.Mechanism) == 0;
            var economySample = new GunArmySaveData { CoinMultiplier = 1.5f };
            var fullRebirthReward = GunArmyProgression.ApplyCoinMultipliers(
                GunArmyProgression.RebirthBaseCoins(21), economySample);
            var halvedRebirthReward = GunArmyProgression.RebirthReward(21, economySample);
            var creditedBeforeTopUp = GunArmyProgression.ApplyCoinMultipliers(1L, economySample);
            var creditedAfterTopUp = GunArmyProgression.ApplyCoinMultipliers(3L, economySample);
            var fullCoinTopUp = creditedAfterTopUp - creditedBeforeTopUp;
            var rebirthAndTopUpValid = halvedRebirthReward == fullRebirthReward / 2L &&
                creditedBeforeTopUp == 1L && creditedAfterTopUp == 4L && fullCoinTopUp == 3L;
            Add(results, "Rebirth reward and coin top-up", rebirthAndTopUpValid,
                $"rebirth={halvedRebirthReward}/{fullRebirthReward}, full top-up={fullCoinTopUp}");
            var completionUiValid = FindSceneObject(sceneObjects, "Campaign Complete") != null &&
                FindSceneObject(sceneObjects, "Replay Final Level")?.GetComponent<Button>() != null;

            Add(results, "200关标准秒伤与血量曲线", curveValid && healthValid,
                $"D1={dpsOne:0}，D120={dps120:0}，D200={dps200:0}，120关普通血量={GunArmyLevelDesign.EnemyHealth(120, GunArmyEnemyBalanceClass.Normal):0}");
            Add(results, "关卡批次与每20关Boss", plansValid,
                $"20关={level20.TotalPlannedCount}只/Boss1，40关={level40.TotalPlannedCount}只/Boss2，" +
                $"199关={level199.TotalPlannedCount}只/无Boss，200关={level200.TotalPlannedCount}只/Boss2");
            Add(results, "五组40关主题与完整普通怪物", themesValid && themeArtValid,
                $"1/41/81/121/161关={GunArmyArt.GetEnemyThemeName(1)}/{GunArmyArt.GetEnemyThemeName(41)}/{GunArmyArt.GetEnemyThemeName(81)}/{GunArmyArt.GetEnemyThemeName(121)}/{GunArmyArt.GetEnemyThemeName(161)}，狼群与史莱姆素材={themeArtValid}");
            Add(results, "怪物金币与活动上限", rewardsValid &&
                GunArmyLevelDesign.MaximumActiveEnemies == 40,
                $"1/120/200关普通金币={GunArmyLevelDesign.BaseCoinReward(1, GunArmyEnemyBalanceClass.Normal)}/{GunArmyLevelDesign.BaseCoinReward(120, GunArmyEnemyBalanceClass.Normal)}/{GunArmyLevelDesign.BaseCoinReward(200, GunArmyEnemyBalanceClass.Normal)}，重装/机制={GunArmyLevelDesign.BaseCoinReward(1, GunArmyEnemyBalanceClass.Weight)}/{GunArmyLevelDesign.BaseCoinReward(1, GunArmyEnemyBalanceClass.Mechanism)}，上限={GunArmyLevelDesign.MaximumActiveEnemies}");
            Add(results, "200关通关界面", completionUiValid,
                completionUiValid ? "通关面板与重玩第200关按钮已创建" : "缺少通关面板或重玩按钮");
        }

        private static void RunSimpleEnemyStatsFunctionalCheck(List<AuditResult> results, GunArmyGame game)
        {
            var spawned = new List<GunArmyEnemy>();
            var pauseSnapshot = BeginUnpausedAuditCheck(game);
            try
            {
                var origin = game.BasePosition + GunArmyGame.GetBaseOutwardDirection(game.BasePosition) * 7f;
                var wolf = GunArmyEnemy.Spawn(origin, EnemyType.Runner, 1f, 100f,
                    GunArmyEnemyBalanceClass.Normal, 0, GunArmyEnemyTheme.Wolf, 0);
                var slime = GunArmyEnemy.Spawn(origin + Vector2.up * 2f, EnemyType.Grunt, 1f, 120f,
                    GunArmyEnemyBalanceClass.Mechanism, 0, GunArmyEnemyTheme.Slime, 1);
                var boss = GunArmyEnemy.Spawn(origin + Vector2.down * 2f, EnemyType.Boss, 1f, 500f,
                    GunArmyEnemyBalanceClass.Boss1, 0, GunArmyEnemyTheme.Wolf, 2);
                spawned.Add(wolf);
                spawned.Add(slime);
                spawned.Add(boss);
                var wolfHealthBefore = wolf.Health;
                var slimeHealthBefore = slime.Health;
                var bossHealthBefore = boss.Health;
                wolf.TakeDamage(10f, Vector2.zero);
                slime.TakeDamage(10f, Vector2.zero);
                boss.TakeDamage(10f, Vector2.zero);
                var statsOnly = Mathf.Approximately(wolf.MoveSpeed, GunArmyEnemy.GlobalMoveSpeedMultiplier) &&
                    Mathf.Approximately(slime.MoveSpeed, GunArmyEnemy.GlobalMoveSpeedMultiplier) &&
                    Mathf.Approximately(boss.MoveSpeed, GunArmyEnemy.GlobalMoveSpeedMultiplier) &&
                    Mathf.Approximately(wolf.Health, wolfHealthBefore - 10f) &&
                    Mathf.Approximately(slime.Health, slimeHealthBefore - 10f) &&
                    boss.IsBoss && boss.BalanceClass == GunArmyEnemyBalanceClass.Boss1 &&
                    Mathf.Approximately(boss.Health, bossHealthBefore - 10f);
                Add(results, "怪物仅保留血量与移速", statsOnly,
                    $"狼血量={wolf.Health:0}/{wolf.MaxHealth:0}、移速={wolf.MoveSpeed:0.00}；" +
                    $"史莱姆血量={slime.Health:0}/{slime.MaxHealth:0}、移速={slime.MoveSpeed:0.00}；" +
                    $"Boss血量={boss.Health:0}/{boss.MaxHealth:0}、移速={boss.MoveSpeed:0.00}");

                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic;
                var legacyMechanicsRemoved = typeof(GunArmyEnemy).GetMethod("RefreshWolfPackState", flags) == null &&
                    typeof(GunArmyEnemy).GetMethod("TriggerWolfRevengeRush", flags) == null &&
                    typeof(GunArmyEnemy).GetProperty("IsWolfHunting", flags) == null &&
                    typeof(GunArmyEnemy).GetProperty("IsSlimeLiquefying", flags) == null &&
                    typeof(GunArmyEnemy).Assembly.GetType("GunArmy.GunArmyEnemyProjectile") == null;
                Add(results, "怪物特殊机制代码已移除", legacyMechanicsRemoved,
                    legacyMechanicsRemoved ? "射击、分裂、狼群和史莱姆特殊机制均不存在" : "仍检测到旧怪物机制成员");
            }
            finally
            {
                for (var index = spawned.Count - 1; index >= 0; index--)
                    DespawnEnemy(spawned[index]);
                RestoreAuditPauseState(game, pauseSnapshot);
            }
        }

        private static void RunTargetingFunctionalCheck(List<AuditResult> results, GunArmyGame game)
        {
            GunArmyEnemy nearEnemy = null;
            GunArmyEnemy farEnemy = null;
            try
            {
                var outward = GunArmyGame.GetBaseOutwardDirection(game.BasePosition);
                nearEnemy = GunArmyEnemy.Spawn(game.BasePosition +
                    outward * (GunArmyGame.BaseWarningLineOffset + 0.1f), EnemyType.Tank);
                farEnemy = GunArmyEnemy.Spawn(game.BasePosition + outward * 10.8f, EnemyType.Tank);
                var selected = GunArmyEnemy.FindClosestToBase(game.BasePosition);
                Add(results, "实际基地优先索敌", ReferenceEquals(selected, nearEnemy),
                    ReferenceEquals(selected, nearEnemy) ? "受控近敌被正确选中" : "未选中距离基地更近的敌人");
                var warningLineRule = game.HasEnemyCrossedWarningLine(nearEnemy) &&
                    !game.HasEnemyCrossedWarningLine(farEnemy);
                Add(results, "实际警戒线越线判定", warningLineRule,
                    $"近敌越线={game.HasEnemyCrossedWarningLine(nearEnemy)}，远敌越线={game.HasEnemyCrossedWarningLine(farEnemy)}");
                DespawnEnemy(nearEnemy);
                nearEnemy = null;
                selected = GunArmyEnemy.FindClosestToBase(game.BasePosition);
                Add(results, "远端怪物无射程索敌", ReferenceEquals(selected, farEnemy),
                    ReferenceEquals(selected, farEnemy) ? "出生端怪物可被选中" : "出生端怪物未被选中");
            }
            finally
            {
                DespawnEnemy(nearEnemy);
                DespawnEnemy(farEnemy);
            }
        }

        private static void RunCombatReadabilityFunctionalCheck(List<AuditResult> results, GunArmyGame game,
            GameObject[] sceneObjects)
        {
            GunArmyEnemy firstEnemy = null;
            GunArmyEnemy normalEnemy = null;
            var pauseSnapshot = BeginUnpausedAuditCheck(game);
            try
            {
                var outward = GunArmyGame.GetBaseOutwardDirection(game.BasePosition);
                firstEnemy = GunArmyEnemy.Spawn(game.BasePosition + outward * 4f, EnemyType.Runner);
                normalEnemy = GunArmyEnemy.Spawn(game.BasePosition + outward * 7f, EnemyType.Tank);
                var ui = Resources.FindObjectsOfTypeAll<GunArmyUI>()
                    .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid());
                var update = typeof(GunArmyUI).GetMethod("Update",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                update?.Invoke(ui, null);
                var warningLine = FindSceneObject(sceneObjects, "Base Warning Line");
                var firstHealthBar = firstEnemy.transform.Find("Enemy Health Bar");
                var normalHealthBar = normalEnemy.transform.Find("Enemy Health Bar");
                var firstBarInitiallyHidden = firstHealthBar != null && !firstHealthBar.gameObject.activeSelf;
                var normalBarInitiallyHidden = normalHealthBar != null && !normalHealthBar.gameObject.activeSelf;
                normalEnemy.TakeDamage(1f, Vector2.zero);
                var normalFill = normalHealthBar?.Find("Enemy Health Fill");
                var normalBarShownAfterHit = normalHealthBar != null && normalHealthBar.gameObject.activeSelf &&
                    normalFill != null && normalFill.localScale.x > 0f;
                var warningRenderer = warningLine?.GetComponentInChildren<SpriteRenderer>();
                var warningVisible = warningRenderer != null && warningRenderer.color.r > warningRenderer.color.g;
                var warningLineActive = warningLine != null && warningLine.GetComponent<GunArmyWarningLinePulse>() != null;
                Add(results, "实际警戒线预警", game.IsBaseUnderThreat && warningVisible && warningLineActive,
                    $"接敌={game.IsBaseUnderThreat}，警戒线预警={warningVisible && warningLineActive}");
                Add(results, "统一敌人血条显示规则", firstBarInitiallyHidden && normalBarInitiallyHidden &&
                    normalBarShownAfterHit,
                    $"初始隐藏={firstBarInitiallyHidden && normalBarInitiallyHidden}，受伤后显示={normalBarShownAfterHit}");
            }
            finally
            {
                DespawnEnemy(firstEnemy);
                DespawnEnemy(normalEnemy);
                RestoreAuditPauseState(game, pauseSnapshot);
            }
        }

        private static Dictionary<System.Reflection.FieldInfo, bool> BeginUnpausedAuditCheck(GunArmyGame game)
        {
            var snapshot = new Dictionary<System.Reflection.FieldInfo, bool>();
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            foreach (var fieldName in new[]
                     {
                         "tutorialActive", "manualPause", "interfacePause", "chestOpen", "placingTurret"
                     })
            {
                var field = typeof(GunArmyGame).GetField(fieldName, flags);
                if (field == null || field.FieldType != typeof(bool))
                {
                    continue;
                }

                snapshot[field] = (bool)field.GetValue(game);
                field.SetValue(game, false);
            }
            return snapshot;
        }

        private static void RestoreAuditPauseState(GunArmyGame game,
            Dictionary<System.Reflection.FieldInfo, bool> snapshot)
        {
            foreach (var entry in snapshot)
            {
                entry.Key.SetValue(game, entry.Value);
            }
        }

        private static void RunPiercingFunctionalCheck(List<AuditResult> results, GunArmyGame game)
        {
            GunArmyEnemy firstEnemy = null;
            GunArmyEnemy secondEnemy = null;
            GunArmyBullet bullet = null;
            try
            {
                var hitPoint = game.BasePosition + new Vector2(4f, 3f);
                firstEnemy = GunArmyEnemy.Spawn(hitPoint, EnemyType.Tank);
                secondEnemy = GunArmyEnemy.Spawn(hitPoint, EnemyType.Tank);
                var firstHealth = firstEnemy.Health;
                var secondHealth = secondEnemy.Health;
                GunArmyBullet.Spawn(hitPoint, Vector2.right, WeaponCatalog.SniperRifle, 1f,
                    WeaponQuality.Normal);
                bullet = Resources.FindObjectsOfTypeAll<GunArmyBullet>()
                    .FirstOrDefault(item => item != null && item.gameObject.activeInHierarchy);
                var update = typeof(GunArmyBullet).GetMethod("Update",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                update?.Invoke(bullet, null);
                var passed = bullet != null && firstEnemy.Health < firstHealth && secondEnemy.Health < secondHealth;
                Add(results, "实际狙击贯穿", passed,
                    $"目标1 {firstHealth:0.#}->{firstEnemy.Health:0.#}，目标2 {secondHealth:0.#}->{secondEnemy.Health:0.#}");
            }
            finally
            {
                if (bullet != null && bullet.gameObject.activeSelf) GunArmyPool.Despawn(bullet.gameObject);
                DespawnEnemy(firstEnemy);
                DespawnEnemy(secondEnemy);
            }
        }

        private static void RunSocialWorldFunctionalCheck(List<AuditResult> results, GunArmyGame game,
            GameObject[] sceneObjects)
        {
            var visitorBase = Resources.FindObjectsOfTypeAll<GunArmyVisitorBase>()
                .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid());
            if (visitorBase == null || game.Player == null)
            {
                Add(results, "实际串门资料", false, "未找到访客基地或玩家");
                return;
            }

            var originalPosition = game.Player.transform.position;
            try
            {
                game.Player.transform.position = visitorBase.Data.Position;
                var updateVisitor = typeof(GunArmyGame).GetMethod("UpdateNearestVisitorBase",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var lateUpdate = typeof(GunArmyGame).GetMethod("LateUpdate",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                updateVisitor?.Invoke(game, null);
                lateUpdate?.Invoke(game, null);

                var prompt = FindSceneObject(sceneObjects, "Visit Nearby Base")?.GetComponent<Button>();
                prompt?.onClick.Invoke();
                var profilePanel = FindSceneObject(sceneObjects, "Visitor Profile Panel");
                var profileText = FindSceneObject(sceneObjects, "Visitor Profile Detail")?.GetComponent<Text>();
                var camera = Camera.main;
                var expectedCameraPosition = visitorBase.Data.Position;
                if (camera != null)
                {
                    var halfCameraHeight = camera.orthographicSize;
                    var halfCameraWidth = halfCameraHeight * camera.aspect;
                    expectedCameraPosition.x = halfCameraWidth >= GunArmyGame.WorldHalfWidth
                        ? 0f
                        : Mathf.Clamp(expectedCameraPosition.x,
                            -GunArmyGame.WorldHalfWidth + halfCameraWidth,
                            GunArmyGame.WorldHalfWidth - halfCameraWidth);
                    expectedCameraPosition.y = halfCameraHeight >= GunArmyGame.WorldHalfHeight
                        ? 0f
                        : Mathf.Clamp(expectedCameraPosition.y,
                            -GunArmyGame.WorldHalfHeight + halfCameraHeight,
                            GunArmyGame.WorldHalfHeight - halfCameraHeight);
                }
                var cameraDistance = camera == null
                    ? float.PositiveInfinity
                    : Vector2.Distance(camera.transform.position, expectedCameraPosition);
                var cameraFollowed = cameraDistance < 0.8f;
                Add(results, "实际串门资料", ReferenceEquals(game.NearestVisitorBase, visitorBase.Data) &&
                    prompt != null && profilePanel != null && profilePanel.activeSelf && profileText != null &&
                    profileText.text.Contains(visitorBase.Data.PlayerName) && game.IsInterfacePaused && cameraFollowed,
                    profileText == null ? "访客资料文本不存在" :
                    $"已到达{visitorBase.Data.PlayerName}基地，资料打开并暂停，" +
                    $"镜头={camera?.transform.position}，边界目标={expectedCameraPosition}，距离={cameraDistance:0.00}");

                var close = FindSceneObject(sceneObjects, "Close Visitor Profile")?.GetComponent<Button>();
                close?.onClick.Invoke();
            }
            finally
            {
                game.Player.transform.position = originalPosition;
                game.SetInterfacePaused(false);
                var updateVisitor = typeof(GunArmyGame).GetMethod("UpdateNearestVisitorBase",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                updateVisitor?.Invoke(game, null);
            }
        }

        private static void RunNavigationFunctionalCheck(List<AuditResult> results, GunArmyGame game,
            GameObject[] sceneObjects)
        {
            if (game.Player == null || game.VisitorBases.Count == 0)
            {
                Add(results, "实际导航与回城", false, "未找到角色或访客基地");
                return;
            }

            var originalPosition = game.Player.transform.position;
            var homeButton = FindSceneObject(sceneObjects, "Return Home Base")?.GetComponent<Button>();
            var directoryButton = FindSceneObject(sceneObjects, "Open Visitor Directory")?.GetComponent<Button>();
            var directoryPanel = FindSceneObject(sceneObjects, "Visitor Directory Panel");
            var navigateButton = FindSceneObject(sceneObjects, "Navigate Visitor 1")?.GetComponent<Button>();
            var navigation = FindSceneObject(sceneObjects, "Navigation Direction")?.GetComponent<Text>();
            try
            {
                game.Player.transform.position = new Vector2(6f, 8f);
                homeButton?.onClick.Invoke();
                var returnedHome = Vector2.Distance(game.Player.transform.position,
                    GunArmyGame.PlayerRespawnPosition) < 0.05f;

                directoryButton?.onClick.Invoke();
                var directoryOpened = directoryPanel != null && directoryPanel.activeSelf && game.IsInterfacePaused;
                navigateButton?.onClick.Invoke();
                var updateNavigation = typeof(GunArmyUI).GetMethod("UpdateNavigationHud",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var ui = FindSceneObject(sceneObjects, "GunArmy UI")?.GetComponent<GunArmyUI>();
                if (ui == null) ui = Resources.FindObjectsOfTypeAll<GunArmyUI>()
                    .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid());
                if (ui != null) updateNavigation?.Invoke(ui, null);
                var targetName = game.VisitorBases[0].Data.PlayerName;
                var navigationActive = navigation != null && navigation.gameObject.activeSelf &&
                    navigation.text.Contains(targetName) && directoryPanel != null && !directoryPanel.activeSelf &&
                    !game.IsInterfacePaused;

                Add(results, "实际导航与回城", homeButton != null && returnedHome && directoryButton != null &&
                    directoryOpened && navigateButton != null && navigationActive,
                    $"回城={returnedHome}，列表打开={directoryOpened}，导航目标={targetName}，方向提示={navigationActive}");
            }
            finally
            {
                homeButton?.onClick.Invoke();
                game.Player.transform.position = originalPosition;
                game.SetInterfacePaused(false);
            }
        }

        private static void RunUiFunctionalChecks(List<AuditResult> results, GameObject[] sceneObjects)
        {
            var game = GunArmyGame.Instance;
            var heroButton = FindSceneObject(sceneObjects, "HUD Profile")?.GetComponent<Button>();
            var collectionPanel = FindSceneObject(sceneObjects, "Weapon Collection");
            heroButton?.onClick.Invoke();
            var hudInputGroup = FindSceneObject(sceneObjects, "HUD")?.GetComponent<CanvasGroup>();
            Add(results, "实际头像资料入口", heroButton != null && collectionPanel != null && collectionPanel.activeSelf &&
                game != null && game.IsInterfacePaused && collectionPanel.transform.GetSiblingIndex() ==
                collectionPanel.transform.parent.childCount - 1 && hudInputGroup != null &&
                !hudInputGroup.interactable && !hudInputGroup.blocksRaycasts,
                collectionPanel != null && collectionPanel.activeSelf
                    ? "点击局内头像后资料页已置顶并暂停，局内HUD输入已禁用"
                    : "资料页未打开");

            var collectionProgressFill = FindSceneObject(sceneObjects, "Collection Progress Fill")?.GetComponent<Image>();
            var waveProgressFill = FindSceneObject(sceneObjects, "Wave Progress Fill")?.GetComponent<Image>();
            var unlockedCount = game == null ? 0 : game.SaveData.WeaponCollection.Count(item => item.Unlocked);
            var expectedCollectionProgress = unlockedCount / (float)WeaponCatalog.All.Length;
            var expectedWaveProgress = game == null ? 0f : Mathf.Clamp01(game.SaveData.HighestWave /
                (float)GunArmyLevelDesign.MaximumLevel);
            var profileProgressBarsValid = collectionProgressFill != null && waveProgressFill != null &&
                collectionProgressFill.type == Image.Type.Simple && waveProgressFill.type == Image.Type.Simple &&
                Mathf.Approximately(collectionProgressFill.rectTransform.pivot.x, 0f) &&
                Mathf.Approximately(waveProgressFill.rectTransform.pivot.x, 0f) &&
                Mathf.Abs(collectionProgressFill.rectTransform.localScale.x - expectedCollectionProgress) < 0.001f &&
                Mathf.Abs(waveProgressFill.rectTransform.localScale.x - expectedWaveProgress) < 0.001f;
            Add(results, "个人资料进度条比例", profileProgressBarsValid,
                $"收藏={collectionProgressFill?.rectTransform.localScale.x * 100f:0}%/{expectedCollectionProgress * 100f:0}% ，" +
                $"波次={waveProgressFill?.rectTransform.localScale.x * 100f:0}%/{expectedWaveProgress * 100f:0}%");

            var catalogButton = FindSceneObject(sceneObjects, "Open Weapon Catalog")?.GetComponent<Button>();
            var catalogPanel = FindSceneObject(sceneObjects, "Weapon Catalog Panel");
            catalogButton?.onClick.Invoke();
            var firstCardButton = FindSceneObject(sceneObjects, "Collection Weapon 0")?.GetComponent<Button>();
            var detailPanel = FindSceneObject(sceneObjects, "Weapon Detail Panel");
            firstCardButton?.onClick.Invoke();
            Add(results, "实际单枪秒伤入口", catalogButton != null && catalogPanel != null &&
                catalogPanel.activeSelf && firstCardButton != null && detailPanel != null && detailPanel.activeSelf,
                detailPanel != null && detailPanel.activeSelf ? "点击枪械卡后秒伤详情已打开" : "秒伤详情未打开");
            FindSceneObject(sceneObjects, "Close Weapon Detail")?.GetComponent<Button>()?.onClick.Invoke();
            FindSceneObject(sceneObjects, "Close Weapon Catalog")?.GetComponent<Button>()?.onClick.Invoke();

            var closeCollection = FindSceneObject(sceneObjects, "Close Collection")?.GetComponent<Button>();
            var closeRect = closeCollection?.transform as RectTransform;
            closeCollection?.onClick.Invoke();
            Add(results, "个人资料返回", closeCollection != null && collectionPanel != null &&
                !collectionPanel.activeSelf && game != null && !game.IsInterfacePaused &&
                hudInputGroup != null && hudInputGroup.interactable && hudInputGroup.blocksRaycasts,
                "资料面板可返回战场");

            var hudAdButton = FindSceneObject(sceneObjects, "HUD Ad Benefits")?.GetComponent<Button>();
            var hudShareButton = FindSceneObject(sceneObjects, "HUD Share Benefits")?.GetComponent<Button>();
            var hudUpgradeButton = FindSceneObject(sceneObjects, "HUD Permanent Upgrades")?.GetComponent<Button>();
            var profileSettingsButton = FindSceneObject(sceneObjects, "Profile Settings Button")?.GetComponent<Button>();
            var hudAccelerationButton = FindSceneObject(sceneObjects, "Acceleration Button")?.GetComponent<Button>();
            var hudChestButton = FindSceneObject(sceneObjects, "Open Home Chest")?.GetComponent<Button>();
            var hudRebirthButton = FindSceneObject(sceneObjects, "HUD Rebirth")?.GetComponent<Button>();
            var slotClearButtonLayout = profileSettingsButton != null &&
                closeRect != null && hudShareButton != null &&
                hudAccelerationButton == null && hudUpgradeButton == null &&
                profileSettingsButton.transform is RectTransform profileSettingsRect &&
                hudChestButton != null && hudChestButton.transform is RectTransform chestLayoutRect &&
                hudRebirthButton != null &&
                profileSettingsRect.anchorMin.x > closeRect.anchorMax.x &&
                Mathf.Abs(profileSettingsRect.anchorMin.y - closeRect.anchorMin.y) < 0.001f &&
                Mathf.Abs(profileSettingsRect.anchorMax.y - closeRect.anchorMax.y) < 0.001f &&
                chestLayoutRect.anchorMax.y <= 0.1f;
            Add(results, "HUD 平台避让布局", slotClearButtonLayout,
                "排行榜入口已删除；加速入口已删除；设置位于个人主页返回键右侧");
            var hudGold = new Color(1f, 0.84f, 0.2f, 1f);
            var shareRewardText = FindSceneObject(sceneObjects, "Share Reward Amount")?.GetComponent<Text>();
            var shareRewardRect = shareRewardText?.rectTransform;
            var shareRewardLayout = shareRewardText != null && shareRewardRect != null &&
                shareRewardText.alignment == TextAnchor.MiddleCenter &&
                shareRewardText.fontSize >= 19 &&
                shareRewardRect.anchorMin.x <= 0.11f && shareRewardRect.anchorMax.x >= 0.89f &&
                shareRewardRect.anchorMin.y < 0.05f && shareRewardRect.anchorMax.y > 0.27f;
            var hudGoldText = new[] { "Wave", "Coins", "Multiplier", "Total 秒伤", "Share Reward Amount" }
                .Select(name => FindSceneObject(sceneObjects, name)?.GetComponent<Text>())
                .All(text => text != null && Mathf.Abs(text.color.r - hudGold.r) < 0.001f &&
                    Mathf.Abs(text.color.g - hudGold.g) < 0.001f &&
                    Mathf.Abs(text.color.b - hudGold.b) < 0.001f &&
                    Mathf.Abs(text.color.a - hudGold.a) < 0.001f);
            var rebirthLabel = hudRebirthButton?.GetComponentInChildren<Text>(true);
            hudGoldText &= rebirthLabel != null && Mathf.Abs(rebirthLabel.color.r - hudGold.r) < 0.001f &&
                Mathf.Abs(rebirthLabel.color.g - hudGold.g) < 0.001f &&
                Mathf.Abs(rebirthLabel.color.b - hudGold.b) < 0.001f;
            var waveBannerColorLabel = FindSceneObject(sceneObjects, "Wave Banner Text")?.GetComponent<Text>();
            hudGoldText &= waveBannerColorLabel != null && waveBannerColorLabel.color == Color.white;
            Add(results, "HUD 主界面金色文字", hudGoldText,
                "主战斗状态与按钮状态使用金币金色，波次提示使用白色文字");
            Add(results, "分享收益数值对齐", shareRewardLayout,
                "分享按钮收益数值在按钮底部区域居中显示");
            var bottomBenefitsLayout = hudAdButton == null && hudShareButton != null &&
                hudChestButton != null && hudRebirthButton != null &&
                hudShareButton.transform is RectTransform shareRect &&
                hudChestButton.transform is RectTransform chestRect &&
                hudRebirthButton.transform is RectTransform rebirthRect &&
                hudChestButton.targetGraphic is Image chestImage && chestImage.sprite != null &&
                chestImage.sprite.name == "btn_chest" && chestImage.color.a > 0.99f &&
                shareRect.anchorMax.y <= 0.1f &&
                shareRect.anchorMax.x < chestRect.anchorMin.x &&
                chestRect.anchorMax.x < rebirthRect.anchorMin.x &&
                Mathf.Abs((chestRect.anchorMin.x + chestRect.anchorMax.x) * 0.5f - 0.5f) < 0.01f &&
                chestRect.anchorMax.x - chestRect.anchorMin.x > rebirthRect.anchorMax.x - rebirthRect.anchorMin.x &&
                chestRect.anchorMax.y - chestRect.anchorMin.y > rebirthRect.anchorMax.y - rebirthRect.anchorMin.y;
            Add(results, "HUD 底部福利入口", bottomBenefitsLayout,
                "分享和9.29开箱按钮位于底部，开箱按钮居中且大于重生按钮");
            var closeUpgrades = FindSceneObject(sceneObjects, "Close Profile Upgrades")?.GetComponent<Button>();
            var upgradePanel = FindSceneObject(sceneObjects, "Profile Upgrade Panel");
            Add(results, "HUD 福利入口精简", hudAdButton == null && hudShareButton != null &&
                hudUpgradeButton == null && upgradePanel == null && closeUpgrades == null &&
                FindSceneObject(sceneObjects, "Platform Benefits") == null &&
                typeof(GunArmyGame).GetMethod("ShareForOfflineReward") != null,
                "分享按钮直接调用平台分享，不创建分享弹窗");

            if (detailPanel != null) detailPanel.SetActive(false);
            if (collectionPanel != null) collectionPanel.SetActive(false);
            game?.SetInterfacePaused(false);
        }

        private static void RunSettingsFunctionalCheck(List<AuditResult> results, GunArmyGame game,
            GameObject[] sceneObjects)
        {
            var settingsButton = FindSceneObject(sceneObjects, "Profile Settings Button")?.GetComponent<Button>();
            var profileButton = FindSceneObject(sceneObjects, "HUD Profile")?.GetComponent<Button>();
            var profilePanel = FindSceneObject(sceneObjects, "Weapon Collection");
            var settingsPanel = FindSceneObject(sceneObjects, "Settings Panel");
            var closeButton = FindSceneObject(sceneObjects, "Close Settings")?.GetComponent<Button>();
            var musicButton = FindSceneObject(sceneObjects, "Music Toggle")?.GetComponent<Button>();
            var soundButton = FindSceneObject(sceneObjects, "Settings Sound Toggle")?.GetComponent<Button>();
            var vibrationButton = FindSceneObject(sceneObjects, "Settings Vibration Toggle")?.GetComponent<Button>();
            var damageNumbersButton = FindSceneObject(sceneObjects, "Damage Numbers Toggle")?.GetComponent<Button>();
            var musicVolumeSlider = FindSceneObject(sceneObjects, "Music Volume Slider")?.GetComponent<Slider>();
            var soundVolumeSlider = FindSceneObject(sceneObjects, "Sound Volume Slider")?.GetComponent<Slider>();
            var overlayImage = settingsPanel?.GetComponent<Image>();
            var pauseSnapshot = BeginUnpausedAuditCheck(game);
            var originalTimeScale = Time.timeScale;
            var originalMusicVolume = game.SaveData.MusicVolume;
            var originalSoundVolume = game.SaveData.SoundVolume;
            try
            {
                Time.timeScale = 1f;
                profileButton?.onClick.Invoke();
                var profileOpened = profilePanel != null && profilePanel.activeSelf && game.IsInterfacePaused;
                settingsButton?.onClick.Invoke();
                var panelOpenedWithoutPause = settingsPanel != null && settingsPanel.activeSelf &&
                    profileOpened && profilePanel != null && !profilePanel.activeSelf &&
                    !game.IsPaused && Mathf.Approximately(Time.timeScale, 1f);
                var panelIsModal = overlayImage != null && overlayImage.raycastTarget &&
                    settingsPanel.transform.GetSiblingIndex() == settingsPanel.transform.parent.childCount - 1;
                var controlsComplete = musicButton != null && soundButton != null && vibrationButton != null &&
                    damageNumbersButton != null && closeButton != null;
                var toggleButtons = new[] { musicButton, soundButton, vibrationButton, damageNumbersButton };
                var toggleValues = new[] { game.SaveData.MusicEnabled, game.SaveData.SoundEnabled,
                    game.SaveData.VibrationEnabled, game.SaveData.DamageNumbersEnabled };
                var toggleVisualsMatch = toggleButtons.Select((button, index) =>
                {
                    var sprite = button?.GetComponent<Image>()?.sprite;
                    var expectedSprite = toggleValues[index] ? "toggle_on" : "toggle_off";
                    return sprite != null && sprite.name == expectedSprite;
                }).All(matches => matches);

                Add(results, "个人主页设置入口", panelOpenedWithoutPause && panelIsModal,
                    $"已打开={settingsPanel != null && settingsPanel.activeSelf}，游戏暂停={game.IsPaused}，" +
                    $"时间倍率={Time.timeScale:0.##}，拦截下层点击={panelIsModal}");
                Add(results, "音乐音效震动设置入口", controlsComplete,
                    $"音乐={musicButton != null}，音效={soundButton != null}，震动={vibrationButton != null}，伤害数字={damageNumbersButton != null}，" +
                    "设置面板不包含排行入口");
                var volumeControlsComplete = musicVolumeSlider != null && soundVolumeSlider != null &&
                    Mathf.Approximately(musicVolumeSlider.value, game.SaveData.MusicVolume) &&
                    Mathf.Approximately(soundVolumeSlider.value, game.SaveData.SoundVolume);
                Add(results, "音乐与音效音量滑杆", volumeControlsComplete,
                    $"音乐={musicVolumeSlider?.value:0.00}，音效={soundVolumeSlider?.value:0.00}");
                var volumeSliderArtworkValid = new[] { musicVolumeSlider, soundVolumeSlider }.All(slider =>
                {
                    var backgroundRect = slider?.transform.Find("Background") as RectTransform;
                    var fillAreaRect = slider?.transform.Find("Fill Area") as RectTransform;
                    var handleAreaRect = slider?.transform.Find("Handle Slide Area") as RectTransform;
                    var backgroundImage = backgroundRect?.GetComponent<Image>();
                    var fillImage = slider?.transform.Find("Fill Area/Fill")?.GetComponent<Image>();
                    var handleImage = slider?.transform.Find("Handle Slide Area/Handle")?.GetComponent<Image>();
                    var trackAligned = backgroundRect != null && fillAreaRect != null && handleAreaRect != null &&
                        Mathf.Abs(backgroundRect.anchorMin.x - fillAreaRect.anchorMin.x) < 0.001f &&
                        Mathf.Abs(backgroundRect.anchorMax.x - fillAreaRect.anchorMax.x) < 0.001f &&
                        Mathf.Abs(backgroundRect.anchorMin.x - handleAreaRect.anchorMin.x) < 0.001f &&
                        Mathf.Abs(backgroundRect.anchorMax.x - handleAreaRect.anchorMax.x) < 0.001f &&
                        Mathf.Abs(backgroundRect.anchorMin.y - fillAreaRect.anchorMin.y) < 0.001f &&
                        Mathf.Abs(backgroundRect.anchorMax.y - fillAreaRect.anchorMax.y) < 0.001f;
                    return backgroundImage?.sprite != null && backgroundImage.sprite.name == "slider_track" &&
                        fillImage?.sprite != null && fillImage.sprite.name == "slider_track" &&
                        fillImage.type == Image.Type.Filled && handleImage?.sprite != null &&
                        handleImage.sprite.name == "slider_handle" &&
                        handleImage.rectTransform.rect.width > handleImage.rectTransform.rect.height &&
                        trackAligned;
                });
                Add(results, "音量滑杆使用美术资源", volumeSliderArtworkValid,
                    volumeSliderArtworkValid ? "滑轨、黄条进度和滑块共用同一条对齐线" : "音量滑杆资源、比例或对齐线异常");
                Add(results, "设置开关视觉与实际状态一致", toggleVisualsMatch,
                    toggleVisualsMatch ? "开启显示橙色，关闭显示灰色" : "设置开关图片与实际布尔值不一致");

                closeButton?.onClick.Invoke();
                Add(results, "设置面板关闭", settingsPanel != null && !settingsPanel.activeSelf,
                    settingsPanel != null && !settingsPanel.activeSelf ? "设置面板已关闭" : "设置面板未正确关闭");

                var saveFieldsComplete = typeof(GunArmySaveData).GetField("MusicEnabled") != null &&
                    typeof(GunArmySaveData).GetField("SoundEnabled") != null &&
                    typeof(GunArmySaveData).GetField("MusicVolume") != null &&
                    typeof(GunArmySaveData).GetField("SoundVolume") != null &&
                    typeof(GunArmySaveData).GetField("VibrationEnabled") != null &&
                    typeof(GunArmySaveData).GetField("DamageNumbersEnabled") != null;
                var feedback = Resources.FindObjectsOfTypeAll<GunArmyFeedback>()
                    .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid());
                var feedbackSources = feedback?.GetComponents<AudioSource>();
                var musicSeparated = feedbackSources != null && feedbackSources.Length >= 2 &&
                    feedbackSources.Any(source => source != null && source.loop);
                Add(results, "设置持久化与音乐音效分离", saveFieldsComplete && musicSeparated &&
                    typeof(GunArmyGame).GetMethod("ToggleMusic") != null &&
                    typeof(GunArmyFeedback).GetMethod("ApplySettings") != null,
                    $"设置字段={saveFieldsComplete}，独立循环音乐源={musicSeparated}");
                var weaponSoundRoutingComplete =
                    typeof(GunArmyFeedback).GetMethod("PlayWeaponShot") != null &&
                    Resources.Load<AudioClip>("GunArmyAudio/weapon_shot") != null &&
                    Resources.Load<AudioClip>("GunArmyAudio/background_loop") != null &&
                    Resources.Load<AudioClip>("GunArmyAudio/boss_battle") != null &&
                    System.Enum.IsDefined(typeof(GunArmySound), "WaveStart") &&
                    !System.Enum.IsDefined(typeof(GunArmySound), "Acceleration") &&
                    System.Enum.IsDefined(typeof(GunArmySound), "Rebirth");
                Add(results, "枪械与战斗事件音效", weaponSoundRoutingComplete,
                    weaponSoundRoutingComplete
                        ? "正式枪声与普通背景音乐已导入"
                        : "正式枪声、背景音乐或事件音效枚举不完整");
                game.SetMusicVolume(0.37f);
                game.SetSoundVolume(0.63f);
                var musicSource = feedbackSources?.FirstOrDefault(source => source != null && source.loop);
                var soundSource = feedbackSources?.FirstOrDefault(source => source != null && !source.loop);
                var volumeApplied = musicSource != null && soundSource != null &&
                    Mathf.Abs(musicSource.volume - GunArmyFeedback.BaseMusicVolume * 0.37f) < 0.001f &&
                    Mathf.Abs(soundSource.volume - GunArmyFeedback.BaseSoundVolume * 0.63f) < 0.001f;
                game.SetMusicVolume(originalMusicVolume);
                game.SetSoundVolume(originalSoundVolume);
                Add(results, "音乐音效音量立即生效", volumeApplied,
                    volumeApplied ? "两个 AudioSource 已分别应用滑杆比例" : "AudioSource 音量未按设置比例更新");

                var originalVibration = game.SaveData.VibrationEnabled;
                game.SaveData.VibrationEnabled = false;
                game.ShakeCamera(1f, 1f);
                var shakeTimer = typeof(GunArmyGame).GetField("shakeTimer",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var shakeIntensity = typeof(GunArmyGame).GetField("shakeIntensity",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var shakeStopped = shakeTimer != null && shakeIntensity != null &&
                    Mathf.Approximately((float)shakeTimer.GetValue(game), 0f) &&
                    Mathf.Approximately((float)shakeIntensity.GetValue(game), 0f);
                game.SaveData.VibrationEnabled = originalVibration;
                Add(results, "关闭震动立即生效", shakeStopped,
                    shakeStopped ? "设备震动开关同时阻止战斗镜头震动" : "关闭震动后仍产生镜头震动");
            }
            finally
            {
                game.SetMusicVolume(originalMusicVolume);
                game.SetSoundVolume(originalSoundVolume);
                if (settingsPanel != null) settingsPanel.SetActive(false);
                Time.timeScale = originalTimeScale;
                RestoreAuditPauseState(game, pauseSnapshot);
            }
        }

        private static void RunChestFunctionalCheck(List<AuditResult> results, GunArmyGame game,
            GameObject[] sceneObjects)
        {
            var coinsBefore = game.Coins;
            var originalChances = game.SaveData.ChestOpenChances;
            var originalPendingOffer = game.SaveData.HasPendingChestOffer;
            var originalPendingType = game.SaveData.PendingChestOfferType;
            var originalPendingQuality = game.SaveData.PendingChestOfferQuality;
            var originalFirstChestOfferGenerated = game.SaveData.FirstChestOfferGenerated;
            var originalPlayerPosition = game.Player.transform.position;
            try
            {
                game.SaveData.ChestOpenChances = 0;
                game.SaveData.FirstChestOfferGenerated = false;
                game.SaveData.HasPendingChestOffer = false;
                var chestObject = FindSceneObject(sceneObjects, "Home Base Chest");
                var chestIndicator = chestObject?.GetComponent<GunArmyHomeChestIndicator>();
                var chestRenderer = chestObject?.GetComponent<SpriteRenderer>();
                var chestAura = FindSceneObject(sceneObjects, "Home Chest Aura");
                chestIndicator?.RefreshNow();
                var chanceFieldIgnored = game.SaveData.ChestOpenChances == 0 &&
                    typeof(GunArmyGame).GetMethod("GrantChestOpenChance",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) == null;
                var statusText = FindSceneObject(sceneObjects, "Chest Access Status")?.GetComponent<Text>();
                var unlimitedVisual = chestIndicator != null && chestRenderer != null &&
                    chestRenderer.color.r > 0.9f && chestAura != null && chestAura.activeSelf &&
                    FindSceneObject(sceneObjects, "Home Chest Count") == null && statusText != null;
                var activePickupChest = Resources.FindObjectsOfTypeAll<GunArmyChest>()
                    .Any(item => item != null && item.gameObject.activeInHierarchy);

                var runtimeUi = Resources.FindObjectsOfTypeAll<GunArmyUI>()
                    .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid());
                var updateGuide = typeof(GunArmyUI).GetMethod("UpdateHomeChestGuide",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                game.Player.transform.position = GunArmyGame.HomeChestPosition + Vector2.up * 4.5f;
                updateGuide?.Invoke(runtimeUi, null);
                var guideText = FindSceneObject(sceneObjects, "Home Chest Guide")?.GetComponent<Text>();
                var farGuideVisible = guideText != null && guideText.gameObject.activeSelf &&
                    guideText.text.Contains("基地宝箱") && guideText.text.Contains("米") &&
                    guideText.text.Contains("可无限开启");

                game.Player.transform.position = GunArmyGame.PlayerRespawnPosition;
                var updateUi = typeof(GunArmyUI).GetMethod("Update",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                updateUi?.Invoke(runtimeUi, null);
                unlimitedVisual &= statusText != null && statusText.text.Contains("无限开启");
                var chestButton = FindSceneObject(sceneObjects, "Open Home Chest")?.GetComponent<Button>();
                var chestButtonImage = chestButton?.targetGraphic as Image;
                var nearButtonFeedback = chestButton != null && chestButton.gameObject.activeSelf &&
                    chestButton.interactable && chestButton.GetComponent<GunArmyUIReveal>() == null &&
                    chestButtonImage != null && chestButtonImage.raycastTarget &&
                    chestButtonImage.sprite != null && chestButtonImage.sprite.name == "btn_chest" &&
                    chestButtonImage.color.a > 0.99f;
                var firstOpenedFromBase = game.TryOpenBaseChest();
                var chestPanel = FindSceneObject(sceneObjects, "Chest Panel");
                var offerText = FindSceneObject(sceneObjects, "Chest Offer")?.GetComponentInChildren<Text>(true);
                var firstOpened = firstOpenedFromBase && game.IsChestOpen &&
                    chestPanel != null && chestPanel.activeSelf && offerText != null &&
                    offerText.text.Contains("伤害") && offerText.text.Contains("秒伤") && offerText.text.Contains("特性");
                var savedOfferType = game.ChestOffer.Type;
                var savedOfferQuality = game.ChestOfferQuality;
                var freshSaveDefaultsToFirstOffer = new GunArmySaveData().SaveVersion == 14 &&
                    !new GunArmySaveData().FirstChestOfferGenerated;
                var firstOfferFixed = firstOpenedFromBase && savedOfferType == WeaponType.MachinePistol &&
                    game.SaveData.FirstChestOfferGenerated && freshSaveDefaultsToFirstOffer;
                var chestCoins = FindSceneObject(sceneObjects, "Chest Coins")?.GetComponent<Text>();
                var oddsUiRemoved = FindSceneObject(sceneObjects, "Chest Odds") == null &&
                    FindSceneObject(sceneObjects, "Chest Odds Panel") == null &&
                    FindSceneObject(sceneObjects, "Chest Odds Toggle") == null &&
                    chestCoins != null && !chestCoins.text.Contains("免费无限开箱");
                game.CloseChest();
                var persistedOffer = game.SaveData.HasPendingChestOffer &&
                    game.SaveData.PendingChestOfferType == savedOfferType &&
                    game.SaveData.PendingChestOfferQuality == savedOfferQuality &&
                    PlayerPrefs.GetString("GunArmy.Save.v14", string.Empty).Contains("\"HasPendingChestOffer\":true") &&
                    PlayerPrefs.GetString("GunArmy.Save.v14", string.Empty).Contains("\"FirstChestOfferGenerated\":true");
                var secondOpenedFromBase = game.TryOpenBaseChest();
                var secondOpened = secondOpenedFromBase && game.IsChestOpen &&
                    game.ChestOffer.Type == savedOfferType && game.ChestOfferQuality == savedOfferQuality &&
                    !game.ChestOfferRequiresReveal;
                var chestCardFrame = FindSceneObject(sceneObjects, "Chest Card Frame")?.GetComponent<RectTransform>();
                var chestPrice = FindSceneObject(sceneObjects, "Chest Price")?.GetComponent<Text>();
                var chestName = FindSceneObject(sceneObjects, "Chest Weapon Name")?.GetComponent<Text>();
                var priceRect = chestPrice?.rectTransform;
                var priceInsideCard = chestCardFrame != null && priceRect != null &&
                    priceRect.anchorMin.x >= chestCardFrame.anchorMin.x &&
                    priceRect.anchorMax.x <= chestCardFrame.anchorMax.x &&
                    priceRect.anchorMin.y >= chestCardFrame.anchorMin.y + 24f / 1360f &&
                    priceRect.anchorMax.y <= chestCardFrame.anchorMax.y;
                var expectedNameColor = GunArmyProgression.RarityColor(game.ChestOffer.Rarity);
                var nameUsesRarityColor = chestName != null &&
                    (new Vector4(chestName.color.r, chestName.color.g, chestName.color.b, chestName.color.a) -
                     new Vector4(expectedNameColor.r, expectedNameColor.g, expectedNameColor.b, expectedNameColor.a))
                    .sqrMagnitude < 0.0001f;
                var paidOffer = game.ChestOfferPrice > 0 &&
                    offerText != null && offerText.text.Contains("价格") && offerText.text.Contains("金币") &&
                    offerText.supportRichText && offerText.text.Contains("<color=#FFD34D>");
                var leaveButton = FindSceneObject(sceneObjects, "Skip Chest")?.GetComponent<Button>();
                var closeButton = FindSceneObject(sceneObjects, "Close Chest")?.GetComponent<Button>();
                var exitControls = leaveButton != null && closeButton != null &&
                    leaveButton.GetComponentInChildren<Text>(true).text.Contains("稍后再买") &&
                    closeButton.GetComponent<Image>()?.sprite != null &&
                    closeButton.GetComponentInChildren<Text>(true).text == string.Empty;
                game.CloseChest();
                Add(results, "无限开箱与基地宝箱", chanceFieldIgnored && !activePickupChest && firstOpened &&
                    secondOpened && !game.IsChestOpen && game.SaveData.ChestOpenChances == 0 && game.Coins == coinsBefore,
                    $"旧机会字段忽略={chanceFieldIgnored}，直接掉落宝箱={activePickupChest}，连续开启={firstOpened && secondOpened}");
                Add(results, "宝箱报价保存与稍后购买", persistedOffer && secondOpened && exitControls,
                    $"已保存={persistedOffer}，重新进入同一报价={secondOpened}，退出控件={exitControls}");
                Add(results, "新玩家首次开箱固定机器手枪", firstOfferFixed && persistedOffer && secondOpened,
                    $"首次枪械={savedOfferType}，首次标记={game.SaveData.FirstChestOfferGenerated}，待处理报价保持={secondOpened}");
                Add(results, "开箱概率入口与无限文案已删除", oddsUiRemoved,
                    oddsUiRemoved ? "概率按钮／弹窗已删除，顶部不再显示免费无限开箱" : "仍存在概率入口或免费无限开箱文案");
                Add(results, "免费开箱与付费武器报价", paidOffer,
                    paidOffer ? $"报价价格={game.ChestOfferPrice}金币" : "开箱后的武器价格未正确显示");
                Add(results, "开箱售价位于卡片内", priceInsideCard,
                    priceInsideCard ? "售价与金币图标已避开卡片下边框" : "售价区域仍接近或越过卡片边框");
                Add(results, "开箱枪名使用星级颜色", nameUsesRarityColor,
                    nameUsesRarityColor ? $"{game.ChestOffer.DisplayName} 已应用星级颜色" : "枪械名称颜色与星级不一致");
                Add(results, "基地宝箱无限可用状态", unlimitedVisual,
                    $"旧机会为0时亮态和无限提示={unlimitedVisual}");
                Add(results, "远距离宝箱方向引导", farGuideVisible,
                    farGuideVisible ? guideText.text : "远距离方向、距离或无限开启提示未显示");
                Add(results, "底图开箱按钮图片热区", nearButtonFeedback,
                    $"按钮显示={chestButton != null && chestButton.gameObject.activeSelf}，图片可见且可交互={nearButtonFeedback}");
            }
            finally
            {
                if (game.IsChestOpen) game.CloseChest();
                game.Player.transform.position = originalPlayerPosition;
                game.SaveData.ChestOpenChances = originalChances;
                game.SaveData.HasPendingChestOffer = originalPendingOffer;
                game.SaveData.PendingChestOfferType = originalPendingType;
                game.SaveData.PendingChestOfferQuality = originalPendingQuality;
                game.SaveData.FirstChestOfferGenerated = originalFirstChestOfferGenerated;
                GunArmySave.Save(game.SaveData);
                Resources.FindObjectsOfTypeAll<GunArmyHomeChestIndicator>()
                    .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid())?.RefreshNow();
            }
        }

        private static void DespawnEnemy(GunArmyEnemy enemy)
        {
            if (enemy != null && enemy.gameObject.activeSelf) GunArmyPool.Despawn(enemy.gameObject);
        }

        private static void CaptureScreenshotAndFinish(List<AuditResult> results)
        {
            var screenshotPath = GetProjectPath(ScreenshotRelativePath);
            var camera = Camera.main;
            if (camera == null)
            {
                Finish(results);
                return;
            }

            const int width = 1080;
            const int height = 1920;
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var previousCameraPosition = camera.transform.position;
            var game = GunArmyGame.Instance;
            var auditDamageTexts = Resources.FindObjectsOfTypeAll<GunArmyDamageText>()
                .Where(item => item != null && item.gameObject.activeInHierarchy)
                .ToArray();
            for (var index = 0; index < auditDamageTexts.Length; index++)
            {
                GunArmyPool.Despawn(auditDamageTexts[index].gameObject);
            }
            var screenshotElite = game == null
                ? null
                : GunArmyEnemy.Spawn(game.BasePosition +
                    GunArmyGame.GetBaseOutwardDirection(game.BasePosition) * 4.8f, EnemyType.Elite);
            Add(results, "六段防线取景", game != null && !game.IsPlacingTurret &&
                FindSceneObject(Resources.FindObjectsOfTypeAll<GameObject>(), "Confirm Placement") == null &&
                Resources.FindObjectsOfTypeAll<GunArmyTurretSlotIndicator>()
                    .All(item => item == null || !item.gameObject.scene.IsValid()),
                "截图使用六段自动部署状态，不创建旧式枪位标记或人工放置控件");
            var hiddenDuringPlacement = new[]
            {
                "Placement Prompt", "Placement Action Bar", "Confirm Placement", "Cancel Placement",
                "Pause Button", "Pause Panel"
            }.All(name =>
            {
                var target = Resources.FindObjectsOfTypeAll<GameObject>()
                    .FirstOrDefault(item => item != null && item.scene.IsValid() && item.name == name);
                return target == null;
            });
            Add(results, "旧放置控件已清理", hiddenDuringPlacement,
                hiddenDuringPlacement ? "旧移动、导航及放置期专用控件未显示" : "仍有旧控件残留");
            var navigation = GameObject.Find("Navigation Direction");
            var navigationWasActive = navigation != null && navigation.activeSelf;
            var offlineRewardPanels = Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(item => item != null && item.scene.IsValid() && item.name == "Offline Reward Panel")
                .ToArray();
            var offlineRewardActiveStates = offlineRewardPanels.Select(item => item.activeSelf).ToArray();
            var canvases = Resources.FindObjectsOfTypeAll<Canvas>()
                .Where(item => item != null && item.gameObject.scene.IsValid() && item.gameObject.activeInHierarchy)
                .ToArray();
            var canvasModes = canvases.Select(item => item.renderMode).ToArray();
            var canvasCameras = canvases.Select(item => item.worldCamera).ToArray();
            var canvasDistances = canvases.Select(item => item.planeDistance).ToArray();
            try
            {
                for (var index = 0; index < canvases.Length; index++)
                {
                    canvases[index].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[index].worldCamera = camera;
                    canvases[index].planeDistance = 1f;
                }
                Canvas.ForceUpdateCanvases();
                var cameraTarget = game != null && game.IsPlacingTurret
                    ? GunArmyGame.PlacementCameraPosition
                    : game != null && game.Player != null
                    ? (Vector2)game.Player.transform.position
                    : GunArmyGame.BasePositionValue;
                camera.transform.position = new Vector3(cameraTarget.x, cameraTarget.y, -10f);
                if (navigation != null) navigation.SetActive(false);
                for (var index = 0; index < offlineRewardPanels.Length; index++)
                {
                    offlineRewardPanels[index].SetActive(false);
                }
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(screenshotPath, texture.EncodeToPNG());
            }
            finally
            {
                for (var index = 0; index < canvases.Length; index++)
                {
                    canvases[index].renderMode = canvasModes[index];
                    canvases[index].worldCamera = canvasCameras[index];
                    canvases[index].planeDistance = canvasDistances[index];
                }
                camera.targetTexture = previousTarget;
                camera.transform.position = previousCameraPosition;
                if (navigation != null) navigation.SetActive(navigationWasActive);
                for (var index = 0; index < offlineRewardPanels.Length; index++)
                {
                    offlineRewardPanels[index].SetActive(offlineRewardActiveStates[index]);
                }
                DespawnEnemy(screenshotElite);
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(texture);
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
            Finish(results);
        }

        private static void Finish(List<AuditResult> results)
        {
            Application.logMessageReceived -= CaptureRuntimeError;
            var passed = results.Count(item => item.Passed);
            var report = new StringBuilder();
            report.AppendLine("GunArmy Play Mode Audit");
            report.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
            report.AppendLine($"Result: {passed}/{results.Count} passed");
            report.AppendLine();
            foreach (var result in results)
            {
                report.AppendLine($"[{(result.Passed ? "PASS" : "FAIL")}] {result.Name}: {result.Detail}");
            }
            File.WriteAllText(GetProjectPath(ReportRelativePath), report.ToString());
            var requestPath = GetProjectPath(RequestRelativePath);
            if (File.Exists(requestPath)) File.Delete(requestPath);
            Debug.Log(report.ToString());
            auditRunning = false;
            EditorApplication.isPlaying = false;
        }

        private static void CaptureRuntimeError(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                RuntimeErrors.Add(condition + " " + stackTrace);
            }
        }

        private static void Add(List<AuditResult> results, string name, bool passed, string detail)
        {
            results.Add(new AuditResult(name, passed, detail));
        }

        private static GameObject FindSceneObject(IEnumerable<GameObject> objects, string name)
        {
            return objects.FirstOrDefault(item => item.name == name);
        }

        private static bool ContainsAnchors(RectTransform outer, RectTransform inner)
        {
            const float tolerance = 0.0001f;
            return outer != null && inner != null &&
                inner.anchorMin.x >= outer.anchorMin.x - tolerance &&
                inner.anchorMin.y >= outer.anchorMin.y - tolerance &&
                inner.anchorMax.x <= outer.anchorMax.x + tolerance &&
                inner.anchorMax.y <= outer.anchorMax.y + tolerance;
        }

        private static bool ValidateWeaponImageNormalization(Image image, WeaponType weaponType,
            bool normalizeFacingRight, out string detail)
        {
            detail = "对象或图片缺失";
            if (image == null || image.sprite == null)
            {
                return false;
            }

            if (!GunArmyArt.TryGetWeaponVisibleBounds(weaponType, image.sprite,
                    out var minimum, out var maximum))
            {
                detail = "缺少可见像素边界";
                return false;
            }

            var rectTransform = image.rectTransform;
            var container = rectTransform.rect.size;
            var spriteRect = image.sprite.rect.size;
            var fit = Mathf.Min(container.x / spriteRect.x, container.y / spriteRect.y);
            var visiblePixels = (maximum - minimum) * image.sprite.pixelsPerUnit;
            var visibleWidth = Mathf.Max(1f, visiblePixels.x * fit);
            var visibleHeight = Mathf.Max(1f, visiblePixels.y * fit);
            var expectedScale = GunArmyVisuals.CalculateWeaponScale(
                new Vector2(visibleWidth, visibleHeight), container);
            expectedScale = Mathf.Clamp(expectedScale, 0.05f, 12f);

            var flipHorizontally = normalizeFacingRight && GunArmyArt.WeaponArtworkFacesLeft(weaponType);
            var scale = rectTransform.localScale;
            var uniformScale = Mathf.Abs(Mathf.Abs(scale.x) - Mathf.Abs(scale.y)) < 0.001f &&
                Mathf.Abs(Mathf.Abs(scale.y) - expectedScale) < 0.01f;
            var facingPreserved = (scale.x < 0f) == flipHorizontally;

            var visibleCenterFromPivot = (minimum + maximum) * 0.5f;
            var centerInPixels = visibleCenterFromPivot * image.sprite.pixelsPerUnit + image.sprite.pivot;
            var centerOffset = centerInPixels - spriteRect * 0.5f;
            if (flipHorizontally) centerOffset.x = -centerOffset.x;
            var expectedPosition = -centerOffset * fit * expectedScale;
            var centered = Vector2.Distance(rectTransform.anchoredPosition, expectedPosition) < 1f;
            detail = $"缩放={Mathf.Abs(scale.y):0.###}/{expectedScale:0.###}，朝向保持={facingPreserved}，居中={centered}";
            return uniformScale && facingPreserved && centered;
        }

        private static void RunWeaponVisualFunctionalCheck(List<AuditResult> results,
            GameObject[] sceneObjects)
        {
            var colorImage = FindSceneObject(sceneObjects, "Chest Weapon Color")?.GetComponent<Image>();
            var shadowImage = FindSceneObject(sceneObjects, "Chest Weapon Silhouette")?.GetComponent<Image>();
            var profileImage = FindSceneObject(sceneObjects, "Profile Gun 0")?.GetComponent<Image>();
            var catalogImage = FindSceneObject(sceneObjects, "Weapon Icon")?.GetComponent<Image>();
            var detailImage = FindSceneObject(sceneObjects, "Weapon Reference")?.GetComponent<Image>();
            var normalize = typeof(GunArmyUI).GetMethod("NormalizeWeaponImageVisual",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
                null, new[] { typeof(Image), typeof(WeaponType), typeof(bool) }, null);
            if (colorImage == null || shadowImage == null || profileImage == null || catalogImage == null ||
                detailImage == null || normalize == null)
            {
                Add(results, "各界面与游戏枪械比例统一", false, "个人资料、开箱或通用枪械归一化入口缺失");
                return;
            }

            Canvas.ForceUpdateCanvases();
            var colorPassed = 0;
            var shadowPassed = 0;
            var profilePassed = 0;
            var catalogPassed = 0;
            var detailPassed = 0;
            var worldPassed = 0;
            foreach (var weapon in WeaponCatalog.All)
            {
                var sprite = GunArmyArt.GetWeaponReference(weapon.Type);
                colorImage.sprite = sprite;
                shadowImage.sprite = sprite;
                profileImage.sprite = sprite;
                catalogImage.sprite = sprite;
                detailImage.sprite = sprite;
                normalize.Invoke(null, new object[] { colorImage, weapon.Type, true });
                normalize.Invoke(null, new object[] { shadowImage, weapon.Type, true });
                normalize.Invoke(null, new object[] { profileImage, weapon.Type, false });
                normalize.Invoke(null, new object[] { catalogImage, weapon.Type, false });
                normalize.Invoke(null, new object[] { detailImage, weapon.Type, false });
                if (ValidateWeaponImageNormalization(colorImage, weapon.Type, true, out _)) colorPassed++;
                if (ValidateWeaponImageNormalization(shadowImage, weapon.Type, true, out _)) shadowPassed++;
                if (ValidateWeaponImageNormalization(profileImage, weapon.Type, false, out _)) profilePassed++;
                if (ValidateWeaponImageNormalization(catalogImage, weapon.Type, false, out _)) catalogPassed++;
                if (ValidateWeaponImageNormalization(detailImage, weapon.Type, false, out _)) detailPassed++;
                if (GunArmyArt.TryGetWeaponVisibleBounds(weapon.Type, sprite,
                        out var minimum, out var maximum))
                {
                    var visibleSize = maximum - minimum;
                    var logicalWorldArea = new Vector2(
                        GunArmyTurret.MountedWeaponWorldSize / GunArmyVisuals.WeaponMaximumWidthRatio,
                        GunArmyTurret.MountedWeaponWorldSize / GunArmyVisuals.WeaponVisibleHeightRatio);
                    var worldScale = GunArmyVisuals.CalculateWeaponScale(visibleSize, logicalWorldArea);
                    var largestWorldSide = Mathf.Max(visibleSize.x * worldScale, visibleSize.y * worldScale);
                    if (Mathf.Abs(largestWorldSide - GunArmyTurret.MountedWeaponWorldSize) < 0.01f)
                        worldPassed++;
                }
            }

            var expected = WeaponCatalog.All.Length;
            Add(results, "各界面与游戏枪械比例统一",
                colorPassed == expected && shadowPassed == expected && profilePassed == expected &&
                catalogPassed == expected && detailPassed == expected && worldPassed == expected,
                $"开箱彩色={colorPassed}/{expected}，剪影={shadowPassed}/{expected}，个人资料={profilePassed}/{expected}，" +
                $"图鉴={catalogPassed}/{expected}，详情={detailPassed}/{expected}，游戏枪位={worldPassed}/{expected}");
        }

        private static Transform FindChild(Transform root, string name)
        {
            return root == null ? null : root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == name);
        }

        private static string GetProjectPath(string relativePath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
        }

        private readonly struct AuditResult
        {
            public readonly string Name;
            public readonly bool Passed;
            public readonly string Detail;

            public AuditResult(string name, bool passed, string detail)
            {
                Name = name;
                Passed = passed;
                Detail = detail;
            }
        }
    }
}


