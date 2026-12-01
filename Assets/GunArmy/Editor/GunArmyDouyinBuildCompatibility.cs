#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GunArmy.Editor
{
    // TTSDK 6.9.4 may build into webgl/Build but convert from the parent Build folder.
    internal sealed class GunArmyDouyinBuildCompatibility : IPostprocessBuildWithReport
    {
        public int callbackOrder => 1000;

        public void OnPostprocessBuild(BuildReport report)
        {
            var outputPath = report.summary.outputPath;
            if (string.IsNullOrEmpty(outputPath))
                return;

            var sourceBuild = Path.Combine(outputPath, "Build");
            var outputDirectory = Directory.GetParent(outputPath);
            if (!Directory.Exists(sourceBuild))
            {
                var nestedWebglBuild = Path.Combine(outputPath, "webgl", "Build");
                if (Directory.Exists(nestedWebglBuild))
                {
                    sourceBuild = nestedWebglBuild;
                    outputDirectory = new DirectoryInfo(outputPath);
                }
            }

            if (outputDirectory == null || !Directory.Exists(sourceBuild))
                return;

            var expectedBuild = Path.Combine(outputDirectory.FullName, "Build");
            if (!string.Equals(Path.GetFullPath(sourceBuild).TrimEnd(Path.DirectorySeparatorChar),
                    Path.GetFullPath(expectedBuild).TrimEnd(Path.DirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase))
            {
                Directory.CreateDirectory(expectedBuild);
                foreach (var sourceFile in Directory.EnumerateFiles(sourceBuild, "*", SearchOption.AllDirectories))
                {
                    var relativePath = sourceFile.Substring(sourceBuild.Length)
                        .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    var destinationFile = Path.Combine(expectedBuild, relativePath);
                    var destinationDirectory = Path.GetDirectoryName(destinationFile);
                    if (!string.IsNullOrEmpty(destinationDirectory))
                        Directory.CreateDirectory(destinationDirectory);
                    File.Copy(sourceFile, destinationFile, true);
                }

                Debug.Log($"[GunArmy] TTSDK compatibility files synchronized: {expectedBuild}");
            }

            // TTSDK finishes the new-format conversion after this callback. Zip it on the next editor tick.
            EditorApplication.delayCall += () =>
            {
                EditorApplication.delayCall += () =>
                {
                    PatchDouyinFramework(Path.Combine(outputDirectory.FullName, "tt-minigame"));
                    CreateDouyinZip(outputDirectory.FullName);
                };
            };
        }

        [MenuItem("GunArmy/Package DouYin Folder as Zip")]
        public static void PackageCurrentDouyinFolder()
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
            if (!string.IsNullOrEmpty(projectRoot))
            {
                var buildRoot = Path.Combine(projectRoot, "Builds", "Douyin");
                PatchDouyinFramework(Path.Combine(buildRoot, "tt-minigame"));
                CreateDouyinZip(buildRoot);
            }
        }

        private static void PatchDouyinFramework(string packageDirectory)
        {
            ApplyLoadingPage(packageDirectory);
            var frameworkPath = Path.Combine(packageDirectory, "webgl.framework.js");
            if (!File.Exists(frameworkPath))
                return;

            var source = File.ReadAllText(frameworkPath);
            const string original = "screen.orientation.lock(type).then(function()";
            const string replacement = "Promise.resolve(screen.orientation.lock(type)).then(function()";
            if (source.IndexOf(original, StringComparison.Ordinal) < 0)
                return;

            File.WriteAllText(frameworkPath, source.Replace(original, replacement), new UTF8Encoding(false));
            Debug.Log($"[GunArmy] Patched orientation lock compatibility: {frameworkPath}");
        }

        internal static string LoadingArtworkPath => Path.GetFullPath(Path.Combine(Application.dataPath,
            "../../../美术尺寸更正版/UI/NewVersion/Loading/loading_adaptive_720x1560.jpg"));

        private static void ApplyLoadingPage(string packageDirectory)
        {
            var gamePath = Path.Combine(packageDirectory, "game.js");
            if (!File.Exists(gamePath)) return;
            var script = Path.Combine(Application.dataPath, "GunArmy/Platform/Douyin/loading_page_config.js");
            var artwork = LoadingArtworkPath;
            if (!File.Exists(script))
                throw new BuildFailedException("Missing GunArmy loading-page script: " + script);
            if (!File.Exists(artwork))
                throw new BuildFailedException("缺少抖音专用加载图：" + artwork);
            const string marker = "Object.assign(managerConfig, require('./gunarmy-loading.js')(scaleMode));";
            const string hook = "const gameManager = new UnityManager(canvas, managerConfig, unityNamespace);";
            var source = File.ReadAllText(gamePath);
            if (!source.Contains(marker))
            {
                if (!source.Contains(hook))
                    throw new BuildFailedException("TTSDK game.js startup hook changed; loading page was not patched.");
                source = source.Replace(hook, marker + "\n  " + hook);
                File.WriteAllText(gamePath, source, new UTF8Encoding(false));
            }
            // The project loading configuration replaces the SDK background and hides its icon.
            var startup = File.ReadAllText(gamePath)
                .Replace("images/background.png", "images/loading_weapon_throwing.jpg")
                .Replace("images/unity_logo.png", "images/loading_weapon_throwing.jpg")
                .Replace("images/map_720x1600.jpg", "images/loading_weapon_throwing.jpg");
            File.WriteAllText(gamePath, startup, new UTF8Encoding(false));
            Directory.CreateDirectory(Path.Combine(packageDirectory, "images"));
            File.Delete(Path.Combine(packageDirectory, "images/background.png"));
            File.Delete(Path.Combine(packageDirectory, "images/unity_logo.png"));
            File.Delete(Path.Combine(packageDirectory, "images/map_720x1600.jpg"));
            File.Delete(Path.Combine(packageDirectory, "images/loading_weapon_throwing.png"));
            File.Copy(script, Path.Combine(packageDirectory, "gunarmy-loading.js"), true);
            File.Copy(artwork, Path.Combine(packageDirectory, "images/loading_weapon_throwing.jpg"), true);
            Debug.Log("[GunArmy] Dedicated Douyin loading page applied: " + packageDirectory);
        }

        private static void CreateDouyinZip(string buildRoot)
        {
            var packageDirectory = Path.Combine(buildRoot, "tt-minigame");
            if (!Directory.Exists(packageDirectory))
            {
                Debug.LogWarning($"[GunArmy] TTSDK package directory not found yet: {packageDirectory}");
                return;
            }

            var zipPath = Path.Combine(buildRoot,
                $"webgl_package-{DateTime.Now:yyyyMMdd_HHmmss}.zip");
            if (File.Exists(zipPath))
                File.Delete(zipPath);

            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                foreach (var sourceFile in Directory.EnumerateFiles(packageDirectory, "*", SearchOption.AllDirectories))
                {
                    var relativePath = sourceFile.Substring(packageDirectory.Length)
                        .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                        .Replace(Path.DirectorySeparatorChar, '/');
                    // Symbols are editor diagnostics and are not referenced by game.json/game.js.
                    if (string.Equals(relativePath, "webgl.symbols.json", StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (string.Equals(relativePath, "images/loading_weapon_throwing.png", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var entry = archive.CreateEntry(relativePath,
                        System.IO.Compression.CompressionLevel.Optimal);
                    using (var input = File.OpenRead(sourceFile))
                    using (var output = entry.Open())
                        input.CopyTo(output);
                }
            }
            Debug.Log($"[GunArmy] DouYin zip package created: {zipPath}");
        }
    }
}
#endif
