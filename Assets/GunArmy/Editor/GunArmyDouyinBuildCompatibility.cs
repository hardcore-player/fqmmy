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
        private static void PackageCurrentDouyinFolder()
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
                        .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    // Symbols are editor diagnostics and are not referenced by game.json/game.js.
                    if (string.Equals(relativePath, "webgl.symbols.json", StringComparison.OrdinalIgnoreCase))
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
