using UnityEditor;
using UnityEngine;

namespace GunArmy.Editor
{
    internal sealed class GunArmyArtImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/GunArmy/Resources/GunArmyArt/";
        private const string AudioRoot = "Assets/GunArmy/Resources/GunArmyAudio/";

        private const int FullResolutionLimit = 8192;

        private static bool ConfigureUncompressedTexture(TextureImporter importer)
        {
            var changed = importer.npotScale != TextureImporterNPOTScale.None;
            importer.npotScale = TextureImporterNPOTScale.None;
            var defaults = importer.GetDefaultPlatformTextureSettings();
            if (ApplyUncompressed(defaults))
            {
                importer.SetPlatformTextureSettings(defaults);
                changed = true;
            }
            foreach (var platform in new[] { "Standalone", "Server", "WebGL", "WeixinMiniGame", "PlayableAds", "Android", "iPhone" })
            {
                var settings = importer.GetPlatformTextureSettings(platform);
                if (!settings.overridden || !ApplyUncompressed(settings)) continue;
                importer.SetPlatformTextureSettings(settings);
                changed = true;
            }
            return changed;
        }

        private static bool ApplyUncompressed(TextureImporterPlatformSettings settings)
        {
            if (settings.maxTextureSize == FullResolutionLimit && settings.format == TextureImporterFormat.Automatic &&
                settings.textureCompression == TextureImporterCompression.Uncompressed && !settings.crunchedCompression)
                return false;

            settings.maxTextureSize = FullResolutionLimit;
            settings.format = TextureImporterFormat.Automatic;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            settings.crunchedCompression = false;
            return true;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/", System.StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(ArtRoot, System.StringComparison.Ordinal)) Configure(importer);
            else ConfigureUncompressedTexture(importer);
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot, System.StringComparison.Ordinal))
            {
                return;
            }

            var importer = (AudioImporter)assetImporter;
            var isMusic = assetPath.EndsWith("/background_loop.wav", System.StringComparison.Ordinal);
            importer.forceToMono = !isMusic;
            // Normalize is serialized but not a public AudioImporter property in this editor.
            var serialized = new SerializedObject(importer);
            var normalize = serialized.FindProperty("m_Normalize");
            if (normalize != null)
            {
                normalize.boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            importer.loadInBackground = isMusic;
            importer.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad,
                compressionFormat = AudioCompressionFormat.PCM,
                quality = 1f,
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                preloadAudioData = !isMusic
            };
        }

        internal static bool Configure(TextureImporter importer)
        {
            var compressionChanged = ConfigureUncompressedTexture(importer);
            if (importer.assetPath.Contains("/Weapons/Artifacts/", System.StringComparison.Ordinal) ||
                importer.assetPath.Contains("/WeaponEffects/", System.StringComparison.Ordinal) ||
                importer.assetPath.Contains("/Enemies/Spirits/", System.StringComparison.Ordinal))
            {
                // FullRect preserves the shared animation canvas and pivot between frames.
                var previous = new TextureImporterSettings();
                importer.ReadTextureSettings(previous);
                var combatSettingsChanged = importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    importer.spritePixelsPerUnit != 100f || importer.npotScale != TextureImporterNPOTScale.None ||
                    !importer.alphaIsTransparency || !importer.sRGBTexture || importer.mipmapEnabled ||
                    importer.filterMode != FilterMode.Bilinear || importer.wrapMode != TextureWrapMode.Clamp ||
                    previous.spriteMeshType != SpriteMeshType.FullRect ||
                    previous.spriteAlignment != (int)SpriteAlignment.Center;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spritePivot = new Vector2(0.5f, 0.5f);
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                var delivered = new TextureImporterSettings();
                importer.ReadTextureSettings(delivered);
                delivered.spriteMeshType = SpriteMeshType.FullRect;
                delivered.spriteAlignment = (int)SpriteAlignment.Center;
                importer.SetTextureSettings(delivered);
                return combatSettingsChanged || compressionChanged;
            }
            var isDirectionalHero = importer.assetPath.Contains("/Characters/hero_",
                System.StringComparison.Ordinal);
            var isSpineTexture = importer.assetPath.Contains("/Enemies/Spine/",
                System.StringComparison.Ordinal);
            var isThemeEnemy = importer.assetPath.Contains("/Enemies/Themes/",
                System.StringComparison.Ordinal);
            var isWeaponAnimation = importer.assetPath.Contains("/Weapons/Animations/",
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
            var is1111UpdatedUi = importer.assetPath.Contains("/UI/Update20261111/",
                System.StringComparison.Ordinal);
            var isHudTexture = importer.assetPath.Contains("/UI/HUD/", System.StringComparison.Ordinal);
            var isMainInterfaceUi = importer.assetPath.Contains("/UI/MainInterface/",
                System.StringComparison.Ordinal);
            var isBattleDesert = importer.assetPath.EndsWith("/Backgrounds/battle_desert.png",
                System.StringComparison.Ordinal);
            var targetPixelsPerUnit = isThemeEnemy || isWeaponAnimation || isDeliveredUi || isUpdatedUi ||
                isTutorialUi || isFinalAdjustmentUi || is1105UpdatedUi || is1111UpdatedUi ||
                isMainInterfaceUi ? 32f :
                isSpineTexture ? 64f : 100f;
            var targetFilterMode = isDirectionalHero || isSpineTexture || isThemeEnemy || isWeaponAnimation ||
                isDeliveredUi || isUpdatedUi || isTutorialUi || isFinalAdjustmentUi || is1105UpdatedUi ||
                is1111UpdatedUi || isHudTexture || isMainInterfaceUi || isBattleDesert
                ? FilterMode.Point
                : FilterMode.Bilinear;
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
                (!isSpineTexture && importer.spritePixelsPerUnit != targetPixelsPerUnit) ||
                importer.filterMode != targetFilterMode ||
                importer.wrapMode != TextureWrapMode.Clamp ||
                ((isDeliveredUi || isUpdatedUi || isFinalAdjustmentUi) && importer.spriteBorder != targetBorder);

            if (!isSpineTexture)
            {
                textureSettings.spriteMeshType = targetSpriteMeshType;
                // Apply the old settings snapshot before setting the desired type/mode.
                // Otherwise SetTextureSettings restores Default/None for new textures.
                importer.SetTextureSettings(textureSettings);
            }
            importer.textureType = targetTextureType;
            if (!isSpineTexture)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = targetPixelsPerUnit;
            }
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.filterMode = targetFilterMode;
            importer.wrapMode = TextureWrapMode.Clamp;
            if (isDeliveredUi || isUpdatedUi || isFinalAdjustmentUi) importer.spriteBorder = targetBorder;
            return changed || compressionChanged;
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

