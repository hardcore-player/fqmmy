using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace GunArmy.Editor
{
    internal static class GunArmyResourceAudit
    {
        private const string ResourceRoot = "Assets/GunArmy/Resources";
        private const string ReportPath = "Library/GunArmyResourceAuditReport.txt";

        [MenuItem("GunArmy/Audit Mounted Weapon Centers")]
        public static void AuditMountedWeaponCenters()
        {
            var root = new GameObject("Temporary Weapon Center Audit") { hideFlags = HideFlags.HideAndDontSave };
            var randomState = UnityEngine.Random.state;
            var errors = new List<string>();
            var samples = 0;
            try
            {
                var align = typeof(GunArmyTurret).GetMethod("AlignWeaponArtwork",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                foreach (var weapon in WeaponCatalog.All)
                {
                    var turret = GunArmyTurret.Create(new GunArmyTurretPlacementData { Type = weapon.Type },
                        new GunArmySaveData(), root.transform, 0, new Vector2(1f, -4f));
                    var renderer = turret.GetComponentsInChildren<SpriteRenderer>()
                        .First(item => item.name == "Mounted Weapon");
                    if (!GunArmyArt.TryGetWeaponVisibleBounds(weapon.Type, renderer.sprite, out var min, out var max))
                        throw new InvalidOperationException("Missing weapon bounds: " + weapon.DisplayName);
                    foreach (var facingLeft in new[] { false, true })
                    foreach (var angle in new[] { 0f, 45f, 90f, 135f, 180f })
                    {
                        renderer.transform.parent.localRotation = Quaternion.Euler(0f, 0f, angle);
                        renderer.flipY = facingLeft;
                        renderer.transform.localRotation = Quaternion.Euler(0f, 0f,
                            GunArmyArt.WeaponArtworkAimCorrection(weapon.Type, facingLeft));
                        align.Invoke(turret, null);
                        var center = (min + max) * 0.5f;
                        if (renderer.flipX) center.x = -center.x;
                        if (renderer.flipY) center.y = -center.y;
                        var distance = Vector2.Distance(renderer.transform.TransformPoint(center), turret.transform.position);
                        if (distance > 0.001f)
                            errors.Add(weapon.DisplayName + " center drift=" + distance);
                        samples++;
                    }
                    UnityEngine.Object.DestroyImmediate(turret.gameObject);
                }
            }
            finally
            {
                UnityEngine.Random.state = randomState;
                UnityEngine.Object.DestroyImmediate(root);
            }
            var result = errors.Count == 0 ? "PASS: " + samples + " weapon rotation/flip center samples." : string.Join("\n", errors);
            File.WriteAllText("Library/GunArmyWeaponCenterAudit.txt", result, Encoding.UTF8);
            if (errors.Count > 0) throw new InvalidOperationException(result);
            Debug.Log(result);
        }

        [MenuItem("GunArmy/Audit Imported Combat Art")]
        public static void AuditImportedCombatArt()
        {
            GunArmyArtReimporter.EnsureImported();
            var errors = new List<string>();
            var paths = GunArmyArtifactArt.RequiredPaths().Concat(GunArmyWeaponEffectData.RequiredPaths()).ToArray();
            foreach (var path in paths)
                if (Resources.Load<Sprite>("GunArmyArt/" + path) == null) errors.Add("Missing Sprite: " + path);
            if (GunArmyWeaponEffectData.RequiredPaths().Distinct().Count() != 15)
                errors.Add("Expected 15 distinct attack-effect sprites.");
            for (var i = 0; i < WeaponCatalog.All.Length; i++)
                if (GunArmyArtifactArt.CatalogIndex(WeaponCatalog.All[i].Type) != i ||
                    WeaponCatalog.All[i].DisplayName != GunArmyArtifactArt.WeaponNames[i])
                    errors.Add("Catalog mapping mismatch: " + i);
            if (string.Join(",", GunArmyWeaponEffectData.StarNames) != "厚土,御风,玄冰,幽冥,烈焰,雷霆,纯阳")
                errors.Add("Star effect order mismatch.");
            foreach (var weapon in WeaponCatalog.All)
            {
                var effectFrames = GunArmyWeaponEffectData.Frames(weapon.Type);
                var times = GunArmyWeaponEffectData.FrameDurations(weapon.Type);
                if (effectFrames.Length != 5 || effectFrames.Any(item => item == null) ||
                    times.Length != 5 || times.Any(item => item <= 0f))
                    errors.Add("Effect frame/timing mismatch: " + weapon.DisplayName);
            }
            if (WeaponCatalog.All.Select(weapon => GunArmyWeaponEffectData.StarColor(weapon.Type))
                    .Distinct().Count() != 7)
                errors.Add("Expected a distinct effect color for each of the seven stars.");
            if (GunArmyWeaponEffectData.Shape(WeaponType.AutoSniper) != GunArmyWeaponEffectShape.Ring)
                errors.Add("紫金铃 must use the ring effect.");

            var text = errors.Count == 0
                ? $"PASS: {paths.Distinct().Count()} combat sprites; 40 weapon/effect mappings; seven distinct star colors."
                : string.Join("\n", errors);
            File.WriteAllText("Library/GunArmyCombatArtAudit.txt", text, Encoding.UTF8);
            if (errors.Count > 0) throw new InvalidOperationException(text);
            Debug.Log(text);
        }
        private static readonly string[] RetiredRuntimePaths =
        {
            "Assets/GunArmy/Resources/GunArmyArt/Backgrounds/arena.png",
            "Assets/GunArmy/Resources/GunArmyArt/Backgrounds/battle_desert.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260921/UI_Battle",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260921/UI_Upgrade",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260921/UI_Settings",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260918/UI",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260918/UI_Profile",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260918/UI_Upgrade",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260918/UI_Leaderboard",
            "Assets/GunArmy/Resources/GunArmyArt/UI/Delivery20260918/UI_Settings",
            "Assets/GunArmy/Resources/GunArmyArt/UI/HUD/btn_ad.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/HUD/btn_speed.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/HUD/btn_upgrade.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/HUD/hud_top_bg.png",
            "Assets/GunArmy/Resources/GunArmyArt/UI/FinalAdjustments20260927/Battle/chest_button.png",
            "Assets/GunArmy/Resources/GunArmyArt/Weapons/References",
            "Assets/GunArmy/Resources/GunArmyArt/Weapons/pistol.png",
            "Assets/GunArmy/Resources/GunArmyArt/Weapons/shotgun.png",
            "Assets/GunArmy/Resources/GunArmyArt/Weapons/smg.png",
            "Assets/GunArmy/Resources/GunArmyArt/Weapons/rifle.png",
            "Assets/GunArmy/Resources/GunArmyArt/Weapons/sniper.png"
        };

        [MenuItem("GunArmy/Audit Runtime Resources")]
        private static void RunFromMenu()
        {
            var report = BuildReport();
            File.WriteAllText(ReportPath, report, Encoding.UTF8);
            Debug.Log(report);
        }

        internal static string BuildReport()
        {
            var files = Directory.Exists(ResourceRoot)
                ? Directory.GetFiles(ResourceRoot, "*", SearchOption.AllDirectories)
                    .Where(path => !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    .ToArray()
                : Array.Empty<string>();
            var totalBytes = files.Sum(path => new FileInfo(path).Length);
            var retiredStillPackaged = new List<string>();
            foreach (var path in RetiredRuntimePaths)
            {
                if (File.Exists(path) || Directory.Exists(path)) retiredStillPackaged.Add(path);
            }

            var report = new StringBuilder();
            report.AppendLine("GunArmy runtime resource audit");
            report.AppendLine($"Files: {files.Length}");
            report.AppendLine($"Source size: {totalBytes / 1048576d:0.00} MB");
            report.AppendLine($"Retired assets still under Resources: {retiredStillPackaged.Count}");
            foreach (var path in retiredStillPackaged) report.AppendLine("- " + path);
            return report.ToString();
        }
    }
}
