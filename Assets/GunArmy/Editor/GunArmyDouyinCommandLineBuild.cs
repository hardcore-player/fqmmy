#if TUANJIE_1_5_OR_NEWER
using System;
using System.IO;
using TTSDK.Tool;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace GunArmy.Editor
{
    internal static class GunArmyDouyinCommandLineBuild
    {
        private const string ProfilePath = "Assets/Settings/Build Profiles/New DouYin Profile.asset";
        private const string BuildOnceMarker = "Temp/GunArmyDouyinBuildOnce.flag";
        private const string DevelopmentBuildOnceMarker = "Temp/GunArmyDouyinDevelopmentBuildOnce.flag";
        private const string BuildResultPath = "Library/GunArmyDouyinBuildResult.txt";

        [InitializeOnLoadMethod]
        private static void ScheduleBuildOnce()
        {
            if (!File.Exists(BuildOnceMarker) && !File.Exists(DevelopmentBuildOnceMarker))
            {
                return;
            }

            EditorApplication.delayCall += BuildAndRecordResult;
        }

        private static void BuildAndRecordResult()
        {
            var development = File.Exists(DevelopmentBuildOnceMarker);
            if (!File.Exists(BuildOnceMarker) && !development)
            {
                return;
            }

            File.Delete(BuildOnceMarker);
            File.Delete(DevelopmentBuildOnceMarker);
            try
            {
                BuildWithOptions(development ? BuildOptions.Development : BuildOptions.None);
                File.WriteAllText(BuildResultPath,
                    $"Succeeded|{DateTime.Now:O}|{(development ? "Development" : "Release")}");
            }
            catch (Exception exception)
            {
                File.WriteAllText(BuildResultPath, $"Failed|{DateTime.Now:O}|{exception}");
                Debug.LogException(exception);
            }
        }

        public static void Build()
        {
            BuildWithOptions(BuildOptions.None);
        }

        public static void BuildCurrentTarget()
        {
            if ((int)EditorUserBuildSettings.activeBuildTarget != 47)
                throw new InvalidOperationException("Current target is not MiniGame; refusing to switch targets automatically.");
            Build();
            // Batch mode exits before delayed editor callbacks run.
            GunArmyDouyinBuildCompatibility.PackageCurrentDouyinFolder();
        }

        public static void BuildDevelopment()
        {
            BuildWithOptions(BuildOptions.Development);
        }

        private static void BuildWithOptions(BuildOptions options)
        {
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(ProfilePath);
            if (profile == null)
            {
                throw new InvalidOperationException($"Douyin build profile is missing: {ProfilePath}");
            }

            var reimportedCount = GunArmyArtReimporter.EnsureImported();
            AssetDatabase.SaveAssets();
            Debug.Log($"GunArmy Douyin build: reimported {reimportedCount} optimized texture(s).");

            var result = new DouYinSubplatformInterface().Build(profile, options);
            if (result != BuildMiniGameError.Succeeded)
            {
                throw new BuildFailedException($"Douyin build failed: {result}");
            }
        }
    }
}
#endif
