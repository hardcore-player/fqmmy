using UnityEditor;
using UnityEngine;

namespace GunArmy.Editor
{
    internal sealed class GunArmyArtImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/GunArmy/Resources/GunArmyArt/";
        private const string AudioRoot = "Assets/GunArmy/Resources/GunArmyAudio/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot, System.StringComparison.Ordinal))
            {
                return;
            }

            Configure((TextureImporter)assetImporter);
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot, System.StringComparison.Ordinal))
            {
                return;
            }

            var importer = (AudioImporter)assetImporter;
            var isWeaponShot = assetPath.EndsWith("/weapon_shot.wav", System.StringComparison.Ordinal);
            importer.forceToMono = isWeaponShot;
            importer.loadInBackground = !isWeaponShot;
            importer.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = isWeaponShot ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = isWeaponShot ? 0.7f : 0.45f,
                sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate,
                preloadAudioData = isWeaponShot
            };
        }

        internal static bool Configure(TextureImporter importer)
        {
            var isDirectionalHero = importer.assetPath.Contains("/Characters/hero_",
                System.StringComparison.Ordinal);
            var isSpineTexture = importer.assetPath.Contains("/Enemies/Spine/",
                System.StringComparison.Ordinal);
            var isThemeEnemy = importer.assetPath.Contains("/Enemies/Themes/",
                System.StringComparison.Ordinal);
            var isWeaponAnimation = importer.assetPath.Contains("/Weapons/Animations/",
                System.StringComparison.Ordinal);
            var isWeaponTexture = importer.assetPath.Contains("/Weapons/",
                System.StringComparison.Ordinal);
            var isDeliveredUi = importer.assetPath.Contains("/UI/Delivery20260918/",
                System.StringComparison.Ordinal);
            var isUpdatedUi = importer.assetPath.Contains("/UI/Delivery20260921/",
                System.StringComparison.Ordinal);
            var isTutorialUi = importer.assetPath.Contains("/UI/Tutorial20260923/",
                System.StringComparison.Ordinal);
            var isFinalAdjustmentUi = importer.assetPath.Contains("/UI/FinalAdjustments20260927/",
                System.StringComparison.Ordinal);
            var is1105UpdatedUi = importer.assetPath.Contains("/UI/Update20261105/",
                System.StringComparison.Ordinal);
            var is1105FullPageBackground = is1105UpdatedUi &&
                (importer.assetPath.EndsWith("/MainInterface/main_interface_1104.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/Backpack/backpack_1106.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/Settings/settings_1104.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/Rebirth/rebirth_1104.png", System.StringComparison.Ordinal));
            var isUpdatedFullPageBackground = isUpdatedUi &&
                (importer.assetPath.EndsWith("/UI_Battle/background.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/UI_Profile/bg_page.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/UI_Upgrade/bg_page.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/UI_Leaderboard/bg_page.png", System.StringComparison.Ordinal));
            var isHudTexture = importer.assetPath.Contains("/UI/HUD/",
                System.StringComparison.Ordinal);
            var isMainInterfaceUi = importer.assetPath.Contains("/UI/MainInterface/",
                System.StringComparison.Ordinal);
            var isMainInterfaceBackground = importer.assetPath.EndsWith("/UI/MainInterface/battle_background.png",
                System.StringComparison.Ordinal) || importer.assetPath.EndsWith("/UI/MainInterface/layout_reference.png",
                System.StringComparison.Ordinal) || importer.assetPath.EndsWith("/UI/MainInterface/battle_background_cool_no_side_light.png",
                System.StringComparison.Ordinal);
            var isBattleDesert = importer.assetPath.EndsWith("/Backgrounds/battle_desert.png",
                System.StringComparison.Ordinal);
            var targetPixelsPerUnit = isThemeEnemy || isWeaponAnimation || isDeliveredUi || isUpdatedUi ||
                isTutorialUi || isFinalAdjustmentUi || is1105UpdatedUi || isMainInterfaceUi ? 32f :
                isSpineTexture ? 64f : 100f;
            var isFinalFullPageBackground = isFinalAdjustmentUi &&
                (importer.assetPath.EndsWith("/Battle/background.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/Battle/background_mobile_defense.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/Battle/background_mobile_defense_v2.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/Battle/background_mobile_defense_chibi_720x1400.png", System.StringComparison.Ordinal) ||
                 importer.assetPath.EndsWith("/Battle/background_fresh_chibi_720x1400.png", System.StringComparison.Ordinal));
            var isOptimizedUi = isDeliveredUi || isUpdatedUi || isTutorialUi || isFinalAdjustmentUi ||
                is1105UpdatedUi || isHudTexture || isMainInterfaceUi;
            var isCompactLegacyUi = isDeliveredUi || isUpdatedUi;
            var isOptimizedWeapon = isWeaponTexture;
            // Keep runtime UI textures compact so the Douyin data package stays
            // within the upload limit. Monster and Spine textures keep their
            // existing import rules below and are intentionally not resized here.
            // 20261029 Douyin size pass.
            var targetMaxSize = isOptimizedWeapon ? 512 : isMainInterfaceBackground ||
                isUpdatedFullPageBackground || isFinalFullPageBackground || is1105FullPageBackground ? 1024 : isCompactLegacyUi ? 256 : isOptimizedUi ? 512 :
                isThemeEnemy || isWeaponAnimation || isSpineTexture ? 1024 :
                importer.assetPath.Contains("/Backgrounds/") ||
                importer.assetPath.Contains("/Weapons/References/") ? 1024 : 512;
            var targetFilterMode = isDirectionalHero || isSpineTexture || isThemeEnemy || isWeaponAnimation ||
                isDeliveredUi || isUpdatedUi || isTutorialUi || isFinalAdjustmentUi || is1105UpdatedUi ||
                isHudTexture || isMainInterfaceUi || isBattleDesert
                ? FilterMode.Point
                : FilterMode.Bilinear;
            // Keep UI textures within the Douyin package cap while preserving sprite geometry.
            var targetCompression = isOptimizedUi || isOptimizedWeapon ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;
            var targetCrunchedCompression = isOptimizedUi || isOptimizedWeapon;
            var targetCompressionQuality = isOptimizedUi || isOptimizedWeapon ? 10 : 50;
            var targetTextureType = isSpineTexture ? TextureImporterType.Default : TextureImporterType.Sprite;
            var targetSpriteMeshType = isWeaponAnimation ? SpriteMeshType.Tight : SpriteMeshType.FullRect;
            var targetBorder = isDeliveredUi || isUpdatedUi || isFinalAdjustmentUi
                ? GetDeliveredBorder(importer.assetPath) : importer.spriteBorder;
            var textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            var changed = importer.textureType != targetTextureType ||
                (!isSpineTexture && importer.spriteImportMode != SpriteImportMode.Single) ||
                (!isSpineTexture && textureSettings.spriteMeshType != targetSpriteMeshType) ||
                importer.npotScale != TextureImporterNPOTScale.None ||
                !importer.alphaIsTransparency || !importer.sRGBTexture || importer.mipmapEnabled ||
                importer.maxTextureSize != targetMaxSize ||
                (!isSpineTexture && importer.spritePixelsPerUnit != targetPixelsPerUnit) ||
                importer.filterMode != targetFilterMode ||
                importer.wrapMode != TextureWrapMode.Clamp ||
                importer.textureCompression != targetCompression ||
                importer.crunchedCompression != targetCrunchedCompression ||
                importer.compressionQuality != targetCompressionQuality ||
                ((isDeliveredUi || isUpdatedUi || isFinalAdjustmentUi) && importer.spriteBorder != targetBorder);

            importer.textureType = targetTextureType;
            if (!isSpineTexture)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = targetPixelsPerUnit;
                textureSettings.spriteMeshType = targetSpriteMeshType;
                importer.SetTextureSettings(textureSettings);
            }
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.filterMode = targetFilterMode;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = targetMaxSize;
            importer.textureCompression = targetCompression;
            importer.crunchedCompression = targetCrunchedCompression;
            importer.compressionQuality = targetCompressionQuality;
            if (isDeliveredUi || isUpdatedUi || isFinalAdjustmentUi) importer.spriteBorder = targetBorder;
            return changed;
        }

        private static Vector4 GetDeliveredBorder(string path)
        {
            if (path.EndsWith("/UI/card_frame.png", System.StringComparison.Ordinal)) return new Vector4(32f, 32f, 32f, 32f);
            if (path.EndsWith("/UI/btn_buy.png", System.StringComparison.Ordinal) ||
                path.EndsWith("/UI/btn_skip.png", System.StringComparison.Ordinal)) return new Vector4(24f, 24f, 24f, 24f);
            if (path.EndsWith("/UI_Settings/settings_panel.png", System.StringComparison.Ordinal)) return new Vector4(20f, 20f, 20f, 20f);
            if (path.EndsWith("/UI_Profile/progress_bar.png", System.StringComparison.Ordinal)) return new Vector4(10f, 4f, 10f, 4f);
            if (path.EndsWith("/UI_Result/result_panel_bg.png", System.StringComparison.Ordinal))
                return new Vector4(20f, 20f, 20f, 20f);
            if (path.EndsWith("/UI_Profile/stat_box.png", System.StringComparison.Ordinal) ||
                path.EndsWith("/UI_Profile/gun_slot.png", System.StringComparison.Ordinal)) return new Vector4(8f, 8f, 8f, 8f);
            if (path.EndsWith("/UI_Leaderboard/bg_page.png", System.StringComparison.Ordinal) ||
                path.EndsWith("/UI_Upgrade/bg_page.png", System.StringComparison.Ordinal)) return new Vector4(10f, 30f, 10f, 8f);
            if (path.EndsWith("/UI_Leaderboard/row_bg.png", System.StringComparison.Ordinal)) return new Vector4(4f, 4f, 4f, 4f);
            if (path.EndsWith("/UI_Profile/player_card.png", System.StringComparison.Ordinal) ||
                path.EndsWith("/UI_Profile/mile_panel.png", System.StringComparison.Ordinal) ||
                path.EndsWith("/UI_Profile/gun_panel.png", System.StringComparison.Ordinal) ||
                path.EndsWith("/UI_Upgrade/row_panel.png", System.StringComparison.Ordinal) ||
                path.EndsWith("/UI_Settings/title_settings.png", System.StringComparison.Ordinal))
                return new Vector4(10f, 10f, 10f, 10f);
            return Vector4.zero;
        }
    }

    [InitializeOnLoad]
    internal static class GunArmyArtReimporter
    {
        static GunArmyArtReimporter()
        {
            EditorApplication.delayCall += EnsureImportedAfterReload;
        }

        private static void EnsureImportedAfterReload()
        {
            EnsureImported();
        }

        [MenuItem("GunArmy/Reimport GunArmy Art")]
        private static void ReimportFromMenu()
        {
            var importedCount = EnsureImported();
            Debug.Log($"GunArmy art import check complete. Reimported {importedCount} texture(s).");
        }

        internal static int EnsureImported()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/GunArmy/Resources/GunArmyArt" });
            var importedCount = 0;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && GunArmyArtImporter.Configure(importer))
                {
                    importer.SaveAndReimport();
                    importedCount++;
                }
            }
            return importedCount;
        }
    }
}
