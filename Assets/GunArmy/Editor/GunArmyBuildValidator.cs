using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GunArmy.Editor
{
    internal sealed class GunArmyBuildValidator : IPreprocessBuildWithReport
    {
        private const string StartupScenePath = "Assets/GunArmy/Scenes/GunArmy.unity";
        private const string ZombieThemeRoot =
            "Assets/GunArmy/Resources/GunArmyArt/Enemies/Spine/Zombies/";
        private const string SkeletonThemeRoot =
            "Assets/GunArmy/Resources/GunArmyArt/Enemies/Spine/Skeletons/";
        private const string WolfThemeRoot =
            "Assets/GunArmy/Resources/GunArmyArt/Enemies/Spine/Wolf/";
        private const string ElementThemeRoot =
            "Assets/GunArmy/Resources/GunArmyArt/Enemies/Spine/Element/";
        private const string ZombieRuntimeMaterialPath =
            "Assets/GunArmy/Resources/GunArmyArt/Enemies/Spine/SpineRuntimeBase.mat";
        private static readonly string[] ZombieThemeSkeletons =
        {
            "g1_bc_2", "g1_bc_3", "g1_bc_4", "g1_bc_5", "g1_boss_2_V2"
        };
        private static readonly string[] SkeletonThemeSkeletons =
        {
            "skeleton_1", "skeleton_2", "skeleton_3", "skeleton_4", "skeleton_5",
            "skeleton_6", "skeleton_7", "skeleton_boss_1", "skeleton_boss_2"
        };
        private static readonly string[] WolfThemeSkeletons =
        {
            "wolf_1", "wolf_2", "wolf_3", "wolf_4", "wolf_5", "wolf_6", "wolf_7", "wolf_8",
            "wolf_boss_1", "wolf_boss_2"
        };
        private static readonly string[] ElementThemeSkeletons =
        {
            "element_1", "element_2", "element_3", "element_4", "element_5",
            "element_boss_1", "element_boss_2"
        };

        private static readonly string[] RequiredSprites =
        {
            "Assets/GunArmy/Resources/GunArmyArt/背包素材改/背包素材改/PNG素材/信息.png",
            "Assets/GunArmy/Resources/GunArmyArt/背包素材改/背包素材改/PNG素材/卸下.png",
            "Assets/GunArmy/Resources/GunArmyArt/背包素材改/背包素材改/PNG素材/卸下框.png",
            "Assets/GunArmy/Resources/GunArmyArt/背包素材改/背包素材改/PNG素材/框1.png",
            "Assets/GunArmy/Resources/GunArmyArt/背包素材改/背包素材改/PNG素材/武器框.png",
            "Assets/GunArmy/Resources/GunArmyArt/背包素材改/背包素材改/PNG素材/装备.png",
            "Assets/GunArmy/Resources/GunArmyArt/背包素材改/背包素材改/PNG素材/装备框.png",
            "Assets/GunArmy/Resources/GunArmyArt/宝袋特效/宝袋金粉辉光-完整淡出版-720适配/分帧PNG/frame_01.png",
            "Assets/GunArmy/Resources/GunArmyArt/宝袋特效/宝袋金粉辉光-完整淡出版-720适配/分帧PNG/frame_02.png",
            "Assets/GunArmy/Resources/GunArmyArt/宝袋特效/宝袋金粉辉光-完整淡出版-720适配/分帧PNG/frame_03.png",
            "Assets/GunArmy/Resources/GunArmyArt/宝袋特效/宝袋金粉辉光-完整淡出版-720适配/分帧PNG/frame_04.png",
            "Assets/GunArmy/Resources/GunArmyArt/宝袋特效/宝袋金粉辉光-完整淡出版-720适配/分帧PNG/frame_05.png",
            "Assets/GunArmy/Resources/GunArmyArt/宝袋特效/宝袋金粉辉光-完整淡出版-720适配/分帧PNG/frame_06.png",
            "Assets/GunArmy/Resources/GunArmyArt/开袋1130/底框.png",
            "Assets/GunArmy/Resources/GunArmyArt/开袋1130/开袋按钮-高110.png",
            "Assets/GunArmy/Resources/GunArmyArt/开袋1130/开袋按钮2-高110.png",
            "Assets/GunArmy/Resources/GunArmyArt/开袋1130/星-50x50.png",
            "Assets/GunArmy/Resources/GunArmyArt/开袋1130/紫色按键-高110.png",
            "Assets/GunArmy/Resources/GunArmyArt/1124新增/1124新增/左上标1124.png",
            "Assets/GunArmy/Resources/GunArmyArt/1124新增/1124新增/总秒伤.png",

            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/入口奖励/素材PNG/奖励展示框_552x230.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/入口奖励/素材PNG/步骤一教程截图_552x111.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/入口奖励/素材PNG/步骤二教程截图_552x312.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/入口奖励/素材PNG/步骤序号底_47x47.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/入口奖励/素材PNG/分隔线_560x59.png",



            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/入口奖励/素材PNG/进入侧边栏按钮_440x120.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/在线奖励/素材PNG/分隔线_290x31.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/在线奖励/素材PNG/右翻页按钮_48x62.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/在线奖励/素材PNG/奖励展示框_448x600.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/在线奖励/素材PNG/左翻页按钮_48x62.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/在线奖励/素材PNG/金币堆_232x224.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/在线奖励/素材PNG/页码圆点_普通_11x11.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/在线奖励/素材PNG/页码圆点_选中_11x11.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/在线奖励/素材PNG/领取按钮_298x81.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/订阅奖励/素材PNG/奖励框_242x440.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/订阅奖励/素材PNG/订阅领取按钮_540x147.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/订阅奖励/素材PNG/金币图标_30x30.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/订阅奖励/素材PNG/金币堆_162x157.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/订阅奖励/素材PNG/铃铛图标_61x61.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/重生/素材PNG/信息卡底板_186x145.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/重生/素材PNG/倍率成长图标_47x47.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/重生/素材PNG/关闭按钮_65x93.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/重生/素材PNG/当前进度图标_47x47.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/重生/素材PNG/确认重生按钮_250x68.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/重生/素材PNG/返回按钮_240x77.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/重生/素材PNG/重生主插图_286x276.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/四类弹窗-适配拆分素材/重生/素材PNG/重生奖励图标_47x47.png",
            "Assets/GunArmy/Resources/GunArmyArt/1127改/统一弹窗底板-美术交付/panel_bg_vertical_768x1024.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/MainInterface/artifact_base.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/MainInterface/bag.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/MainInterface/bag_shadow.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/MainInterface/button_backpack.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/MainInterface/button_rebirth.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/MainInterface/rebirth_lock.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/MainInterface/defense_line.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/Map/map.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/RewardSidebar/arrow_collapse.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/RewardSidebar/arrow_expand.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/RewardSidebar/entry_reward.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/RewardSidebar/online.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/RewardSidebar/settings.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/NewVersion/RewardSidebar/subscription.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/Settings/settings_1104.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/Settings/vibration_check.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/OfflineReward/offline_reward_1110.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_header.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_equipped_panel.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_catalog_panel.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_capacity_frame.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_filter_menu.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_section_icon.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_star.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_section_label.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_button_filter.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_page_previous.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_page_next.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_page_frame.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261117/WaveBanner/panel.png",
            "Assets/GunArmy/Resources/GunArmyArt/Projectiles/shot_1.png",
            "Assets/GunArmy/Resources/GunArmyArt/Projectiles/shot_2.png",
            "Assets/GunArmy/Resources/GunArmyArt/Projectiles/shot_3.png",
            "Assets/GunArmy/Resources/GunArmyArt/Projectiles/shot_4.png",
            "Assets/GunArmy/Resources/GunArmyArt/Projectiles/shot_5.png",




            "Assets/GunArmy/Resources/GunArmyArt/CoinDrop1117/frame_01.png",
            "Assets/GunArmy/Resources/GunArmyArt/CoinDrop1117/frame_02.png",
            "Assets/GunArmy/Resources/GunArmyArt/CoinDrop1117/frame_03.png",
            "Assets/GunArmy/Resources/GunArmyArt/CoinDrop1117/frame_04.png",
            "Assets/GunArmy/Resources/GunArmyArt/CoinDrop1117/frame_05.png",
            "Assets/GunArmy/Resources/GunArmyArt/CoinDrop1117/frame_06.png",
            "Assets/GunArmy/Resources/GunArmyArt/CoinDrop1117/frame_07.png",
            "Assets/GunArmy/Resources/GunArmyArt/CoinDrop1117/frame_08.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/panel.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/star_plaque.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/divider.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/bag.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/sparkle.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/ad_card.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/ad_film.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/auto_buy_banner.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/coin_stack.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/close_button.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/prop_lantern.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/prop_stone_lantern.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/prop_plant.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261111/OpenBag/prop_plant_tall.png"
        };
        private static readonly string[] RequiredAudioClips =
        {
            "Assets/GunArmy/Resources/GunArmyAudio/background_loop.wav",
            "Assets/GunArmy/Resources/GunArmyAudio/artifact_sword.wav",
            "Assets/GunArmy/Resources/GunArmyAudio/artifact_bell.wav",
            "Assets/GunArmy/Resources/GunArmyAudio/artifact_electric.wav",
            "Assets/GunArmy/Resources/GunArmyAudio/artifact_fire.wav",
            "Assets/GunArmy/Resources/GunArmyAudio/ui_click.wav",
            "Assets/GunArmy/Resources/GunArmyAudio/artifact_reward.wav",
            "Assets/GunArmy/Resources/GunArmyAudio/artifact_upgrade.wav",
            "Assets/GunArmy/Resources/GunArmyAudio/coin_collect.wav"
        };

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            Validate(true);
        }

        [MenuItem("GunArmy/Validate Mini Game Build")]
        private static void ValidateFromMenu()
        {
            Validate(false);
        }

        // The source pack is shared by the Unity project and its export tooling.
        private static void ValidateImageSources(List<string> errors)
        {
            var source = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../美术尺寸更正版"));
            if (!Directory.Exists(source))
            {
                errors.Add("Missing approved artwork directory: " + source);
                return;
            }
            const string artRoot = "Assets/GunArmy/Resources/GunArmyArt/";
            using (var sha = SHA256.Create())
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!(AssetImporter.GetAtPath(path) is TextureImporter)) continue;
                    if (!path.StartsWith(artRoot, System.StringComparison.Ordinal))
                    {
                        errors.Add("Texture outside approved art root: " + path);
                        continue;
                    }
                    var relative = path.Substring(artRoot.Length);
                    string framePrefix = null;
                    if (relative.StartsWith("Weapons/Artifacts/"))
                    {
                        framePrefix = "attack_";
                    }
                    else if (relative.StartsWith("Enemies/Spirits/"))
                    {
                        var parts = relative.Split('/');
                        if (parts.Length == 4 && int.TryParse(parts[2], out var kind) &&
                            kind >= 0 && kind < GunArmyArtifactArt.EnemyNames.Length)
                        {
                            relative = "交付_图片缩小_20261201/怪物运动/" +
                                GunArmyArtifactArt.EnemyNames[kind] + "/" + parts[3];
                            framePrefix = "walk_";
                        }
                    }
                    else if (relative.StartsWith("WeaponEffects/Attack/"))
                        relative = "交付_图片缩小_20261201/攻击特效透明资源/" +
                            relative.Substring("WeaponEffects/Attack/".Length);
                    else if (relative == "开袋1130/开袋按钮-高110.png" ||
                        relative == "开袋1130/开袋按钮2-高110.png" ||
                        relative == "开袋1130/星-50x50.png" ||
                        relative == "开袋1130/紫色按键-高110.png")
                        relative = "开袋1130/" + relative;
                    else if (relative == "UI/NewVersion/MainInterface/artifact_base.png")
                        relative = "1126改/石板.png";
                    else if (relative == "UI/NewVersion/MainInterface/rebirth_lock.png")
                        relative = "1126改/lock-chain-metal-250.png";
                    else if (relative == "1124新增/1124新增/左上标1124.png")
                        relative = "1124新增_两张透明PNG/金币栏_208x49.png";
                    else if (relative == "1124新增/1124新增/总秒伤.png")
                        relative = "1124新增_两张透明PNG/总秒伤_198x54.png";
                    var stem = Path.GetFileNameWithoutExtension(relative);
                    if (framePrefix != null && stem.StartsWith(framePrefix) &&
                        int.TryParse(stem.Substring(framePrefix.Length), out var frame))
                        relative = Path.Combine(Path.GetDirectoryName(relative), $"frame_{frame + 1:00}.png");
                    var original = Path.Combine(source, relative);
                    if (!File.Exists(original))
                    {
                        errors.Add("No approved source: " + path + " (expected " + original + ")");
                        continue;
                    }
                    using (var input = File.OpenRead(original))
                    using (var imported = File.OpenRead(path))
                        if (input.Length != imported.Length || !sha.ComputeHash(input).SequenceEqual(sha.ComputeHash(imported)))
                            errors.Add("Texture differs from approved source: " + path);
                }
            }
        }

        private static void Validate(bool failBuild)
        {
            GunArmyArtReimporter.EnsureImported();
            var errors = new List<string>();
            var warnings = new List<string>();
            var group = EditorUserBuildSettings.selectedBuildTargetGroup;

            if (group != BuildTargetGroup.Standalone &&
                PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait)
            {
                errors.Add("Player orientation must be Portrait.");
            }
            if (PlayerSettings.productName != "法器慢慢养")
            {
                warnings.Add("Product name is not 法器慢慢养.");
            }

            ValidateImageSources(errors);
            if (!File.Exists(GunArmyDouyinBuildCompatibility.LoadingArtworkPath))
                errors.Add("Missing approved Douyin loading artwork: " + GunArmyDouyinBuildCompatibility.LoadingArtworkPath);
            foreach (var path in RequiredSprites)
            {
                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                {
                    errors.Add("Missing or non-Sprite resource: " + path);
                }
            }
            foreach (var path in RequiredAudioClips)
            {
                if (AssetDatabase.LoadAssetAtPath<AudioClip>(path) == null)
                {
                    errors.Add("Missing or invalid AudioClip resource: " + path);
                }
            }
            if (WeaponCatalog.All.Length != GunArmyGame.TurretSlotCount)
            {
                errors.Add("Weapon catalog must contain exactly one weapon for each of the 40 slots.");
            }
            // Current spirit/artefact art replaces the retired gun and Spine sets.
            var combatPaths = new List<string>(GunArmyArtifactArt.RequiredPaths());
            combatPaths.AddRange(GunArmyWeaponEffectData.RequiredPaths());
            foreach (var relative in combatPaths)
            {
                var path = "Assets/GunArmy/Resources/GunArmyArt/" + relative + ".png";
                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                    errors.Add("Missing combat Sprite: " + path);
            }

            var enabledSceneCount = 0;
            var firstEnabledScene = string.Empty;
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (!scene.enabled) continue;
                if (enabledSceneCount == 0) firstEnabledScene = scene.path;
                enabledSceneCount++;
            }
            if (enabledSceneCount == 0)
            {
                errors.Add("At least one enabled startup scene is required.");
            }
            else if (firstEnabledScene != StartupScenePath)
            {
                errors.Add("The first enabled scene must be " + StartupScenePath + ".");
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(StartupScenePath) == null)
            {
                errors.Add("Missing startup scene: " + StartupScenePath);
            }

            var defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
            var officialWeChat = false;
            var officialDouyin = false;
#if MINIGAME_SUBPLATFORM_WEIXIN
            officialWeChat = true;
#endif
#if MINIGAME_SUBPLATFORM_DOUYIN
            officialDouyin = true;
#endif
            var hasWeChat = officialWeChat || HasDefine(defines, "GUNARMY_WECHAT");
            var hasDouyin = officialDouyin || HasDefine(defines, "GUNARMY_DOUYIN");
            if (hasWeChat && hasDouyin)
            {
                errors.Add("GUNARMY_WECHAT and GUNARMY_DOUYIN cannot be enabled together.");
            }
            else if (!hasWeChat && !hasDouyin)
            {
                warnings.Add("No mini-game platform define is selected; Editor Mock will be used.");
            }

            foreach (var warning in warnings)
            {
                Debug.LogWarning("GunArmy build check: " + warning);
            }
            if (errors.Count == 0)
            {
                Debug.Log("GunArmy build check passed.");
                return;
            }

            var message = "GunArmy build check failed:\n- " + string.Join("\n- ", errors);
            if (failBuild)
            {
                throw new BuildFailedException(message);
            }
            Debug.LogError(message);
        }

        private static void ValidateSpineSet(List<string> errors, string root, string skeletonName,
            params string[] requiredAnimations)
        {
            var skeletonPath = root + skeletonName + ".json";
            var atlasPath = root + skeletonName + ".atlas.txt";
            var texturePath = root + skeletonName + ".png";
            var skeleton = AssetDatabase.LoadAssetAtPath<TextAsset>(skeletonPath);
            var atlas = AssetDatabase.LoadAssetAtPath<TextAsset>(atlasPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (skeleton == null)
            {
                errors.Add("Missing themed Spine skeleton: " + skeletonPath);
                return;
            }
            if (!skeleton.text.Contains("\"spine\":\"3.8.99\""))
                errors.Add("Themed Spine must use Spine 3.8.99: " + skeletonPath);
            foreach (var animationName in requiredAnimations)
                if (!skeleton.text.Contains("\"" + animationName + "\""))
                    errors.Add($"{skeletonName} is missing animation: {animationName}");
            if (atlas == null)
                errors.Add("Missing themed Spine atlas: " + atlasPath);
            else if (!atlas.text.Contains(skeletonName + ".png"))
                errors.Add($"{skeletonName} atlas does not reference its imported PNG.");
            if (texture == null)
                errors.Add("Missing themed Spine texture: " + texturePath);
        }

        private static bool HasDefine(string symbols, string target)
        {
            var parts = symbols.Split(';');
            foreach (var part in parts)
            {
                if (part.Trim() == target)
                {
                    return true;
                }
            }
            return false;
        }
    }
}


