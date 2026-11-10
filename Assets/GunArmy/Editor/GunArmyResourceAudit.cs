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
