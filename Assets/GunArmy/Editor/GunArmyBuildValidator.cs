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
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/MainInterface/main_interface_1104.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/Settings/settings_1104.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/Rebirth/rebirth_1104.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/OfflineReward/offline_reward_1110.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_header.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_equipped_panel.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_catalog_panel.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_cell_frame.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_capacity_frame.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_filter_menu.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_equip_actions_frame.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_section_icon.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_star.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_check.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_section_label.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_button_filter.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_button_equip.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_button_info.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Update20261105/BackpackParts/backpack_button_remove.png"
        };
        private static readonly string[] RequiredAudioClips =
        {
            "Assets/GunArmy/Resources/GunArmyAudio/background_loop.mp3",
            "Assets/GunArmy/Resources/GunArmyAudio/boss_battle.mp3",
            "Assets/GunArmy/Resources/GunArmyAudio/weapon_shot.wav"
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
            for (var weaponIndex = 0; weaponIndex < WeaponCatalog.All.Length; weaponIndex++)
            {
                var weapon = WeaponCatalog.All[weaponIndex];
                var folder = $"{weaponIndex + 1:00}{weapon.DisplayName}";
                var frameNames = new[] { "帧01待机", "帧02开火后坐", "帧03回弹恢复" };
                foreach (var frameName in frameNames)
                {
                    var path = "Assets/GunArmy/Resources/GunArmyArt/Weapons/Animations/" +
                        folder + "/" + frameName + ".png";
                    if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                        errors.Add("Missing or non-Sprite weapon animation frame: " + path);
                }
            }

            foreach (var skeletonName in ZombieThemeSkeletons)
            {
                var skeletonPath = ZombieThemeRoot + skeletonName + ".json";
                var atlasPath = ZombieThemeRoot + skeletonName + ".atlas.txt";
                var texturePath = ZombieThemeRoot + skeletonName + ".png";
                var skeleton = AssetDatabase.LoadAssetAtPath<TextAsset>(skeletonPath);
                var atlas = AssetDatabase.LoadAssetAtPath<TextAsset>(atlasPath);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (skeleton == null)
                {
                    errors.Add("Missing themed Zombie Spine skeleton: " + skeletonPath);
                    continue;
                }
                if (!skeleton.text.Contains("\"spine\":\"3.8.99\""))
                    errors.Add("Themed Zombie must use Spine 3.8.99: " + skeletonPath);
                foreach (var animationName in new[] { "idle", "walk", "death" })
                    if (!skeleton.text.Contains("\"" + animationName + "\""))
                        errors.Add($"{skeletonName} is missing animation: {animationName}");
                if (skeletonName != "g1_boss_2_V2" && !skeleton.text.Contains("\"hurt\""))
                    errors.Add(skeletonName + " is missing animation: hurt");
                if (atlas == null)
                    errors.Add("Missing themed Zombie Spine atlas: " + atlasPath);
                else if (!atlas.text.Contains(skeletonName + ".png"))
                    errors.Add($"{skeletonName} atlas does not reference its imported PNG.");
                if (texture == null)
                    errors.Add("Missing themed Zombie Spine texture: " + texturePath);
            }
            foreach (var skeletonName in SkeletonThemeSkeletons)
            {
                var skeletonPath = SkeletonThemeRoot + skeletonName + ".json";
                var atlasPath = SkeletonThemeRoot + skeletonName + ".atlas.txt";
                var texturePath = SkeletonThemeRoot + skeletonName + ".png";
                var skeleton = AssetDatabase.LoadAssetAtPath<TextAsset>(skeletonPath);
                var atlas = AssetDatabase.LoadAssetAtPath<TextAsset>(atlasPath);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (skeleton == null)
                {
                    errors.Add("Missing themed Skeleton Spine skeleton: " + skeletonPath);
                    continue;
                }
                if (!skeleton.text.Contains("\"spine\":\"3.8.99\""))
                    errors.Add("Themed Skeleton must use Spine 3.8.99: " + skeletonPath);
                foreach (var animationName in new[] { "idle", "walk", "hurt", "death" })
                    if (!skeleton.text.Contains("\"" + animationName + "\""))
                        errors.Add($"{skeletonName} is missing animation: {animationName}");
                if (atlas == null)
                    errors.Add("Missing themed Skeleton Spine atlas: " + atlasPath);
                else if (!atlas.text.Contains(skeletonName + ".png"))
                    errors.Add($"{skeletonName} atlas does not reference its imported PNG.");
                if (texture == null)
                    errors.Add("Missing themed Skeleton Spine texture: " + texturePath);
            }
            foreach (var skeletonName in WolfThemeSkeletons)
            {
                ValidateSpineSet(errors, WolfThemeRoot, skeletonName,
                    "idle", "walk", "hurt", "death");
            }
            foreach (var skeletonName in ElementThemeSkeletons)
            {
                ValidateSpineSet(errors, ElementThemeRoot, skeletonName,
                    "move", "death");
                if (skeletonName.StartsWith("element_boss", System.StringComparison.Ordinal))
                    ValidateSpineSet(errors, ElementThemeRoot, skeletonName, "move", "hurt", "death");
            }
            var zombieRuntimeMaterial = AssetDatabase.LoadAssetAtPath<Material>(ZombieRuntimeMaterialPath);
            if (zombieRuntimeMaterial == null || zombieRuntimeMaterial.shader == null ||
                zombieRuntimeMaterial.shader.name != "Spine/Skeleton")
            {
                errors.Add("Missing packaged Spine/Skeleton runtime material: " + ZombieRuntimeMaterialPath);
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

