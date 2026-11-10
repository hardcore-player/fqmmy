using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace GunArmy.Editor
{
    [InitializeOnLoad]
    internal static class GunArmyResetLocalProgress
    {
        private const string RequestName = "GunArmyResetLocalProgress.request";
        private const string ReportName = "GunArmyResetLocalProgress.report.txt";
        private const string RequestToken = "RESET_GUNARMY_LOCAL_PROGRESS_V1_TO_V14";
        private static double nextCheckTime;
        private static bool failed;

        static GunArmyResetLocalProgress()
        {
            EditorApplication.update -= CheckRequest;
            EditorApplication.update += CheckRequest;
        }

        [MenuItem("GunArmy/Reset Local Progress (Wave 1)")]
        private static void ResetFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("GunArmy", "请先退出 Play Mode，再重置本地进度。", "确定");
                return;
            }
            if (!EditorUtility.DisplayDialog("GunArmy", "备份并清除本机 GunArmy.Save.v1～v14？\n" +
                "联机玩家 ID 与服务端好友关系不会删除。", "重置", "取消")) return;
            Reset();
        }

        private static void CheckRequest()
        {
            if (failed || EditorApplication.timeSinceStartup < nextCheckTime) return;
            nextCheckTime = EditorApplication.timeSinceStartup + 1d;
            var requestPath = Path.Combine(ProjectLibrary, RequestName);
            if (!File.Exists(requestPath)) return;
            if (File.ReadAllText(requestPath).Trim() != RequestToken)
            {
                Debug.LogError("GunArmy local reset request token is invalid; no data was changed.");
                failed = true;
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            try
            {
                Reset();
                File.Delete(requestPath);
            }
            catch (Exception exception)
            {
                failed = true;
                Debug.LogError("GunArmy local progress reset failed: " + exception);
            }
        }

        private static void Reset()
        {
            Directory.CreateDirectory(ProjectLibrary);
            var backupLines = new List<string>();
            for (var version = 1; version <= 14; version++)
            {
                var key = "GunArmy.Save.v" + version;
                if (!PlayerPrefs.HasKey(key)) continue;
                var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(PlayerPrefs.GetString(key)));
                backupLines.Add(key + "\t" + encoded);
            }

            var backupPath = string.Empty;
            if (backupLines.Count > 0)
            {
                backupPath = Path.Combine(ProjectLibrary,
                    "GunArmySaveBackup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt");
                File.WriteAllLines(backupPath, backupLines, Encoding.UTF8);
            }

            for (var version = 1; version <= 14; version++)
                PlayerPrefs.DeleteKey("GunArmy.Save.v" + version);
            PlayerPrefs.Save();

            var remaining = 0;
            for (var version = 1; version <= 14; version++)
                if (PlayerPrefs.HasKey("GunArmy.Save.v" + version)) remaining++;
            var report = "Local GunArmy progress reset: " + (remaining == 0 ? "SUCCESS" : "FAILED") +
                Environment.NewLine + "Time: " + DateTime.Now.ToString("O") +
                Environment.NewLine + "Backed up save keys: " + backupLines.Count +
                Environment.NewLine + "Remaining save keys: " + remaining +
                Environment.NewLine + "Backup: " + (backupPath.Length == 0 ? "none" : backupPath) +
                Environment.NewLine + "Network player ID and server social data: untouched";
            File.WriteAllText(Path.Combine(ProjectLibrary, ReportName), report, Encoding.UTF8);
            if (remaining != 0) throw new InvalidOperationException("Save keys remain after PlayerPrefs.Save().");
            Debug.Log("GunArmy local progress reset succeeded. Next Play Mode starts a new save at wave 1.");
        }

        private static string ProjectLibrary => Path.Combine(
            Directory.GetParent(Application.dataPath).FullName, "Library");
    }
}
