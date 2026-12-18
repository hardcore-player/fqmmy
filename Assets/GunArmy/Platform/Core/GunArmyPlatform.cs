using System;
using UnityEngine;

namespace GunArmy
{
    public enum GunArmyPlatformKind
    {
        WeChat,
        Douyin
    }

    [Serializable]
    public sealed class GunArmyLeaderboardEntry
    {
        public string PlayerName;
        public long Score;
        public bool IsSelf;

        public GunArmyLeaderboardEntry(string playerName, long score, bool isSelf = false)
        {
            PlayerName = playerName;
            Score = score;
            IsSelf = isSelf;
        }
    }

    public interface IGunArmySdkBridge
    {
        GunArmyPlatformKind Kind { get; }
        bool SupportsRewardedVideo { get; }
        bool SupportsShare { get; }
        bool SupportsPurchase { get; }
        bool SupportsFriendLeaderboard { get; }
        void Initialize();
        void Login(Action<bool> completed);
        void ShowRewardedVideo(Action<bool> completed);
        void Share(Action<bool> completed);
        void Purchase(string productId, Action<bool> completed);
        void LoadFriendLeaderboard(Action<GunArmyLeaderboardEntry[]> completed);
        void SubmitLeaderboardScore(long score, Action<bool> completed);
        void VibrateShort();
        bool TryGetLocalString(string key, out string value);
        bool SetLocalString(string key, string value);
        void SaveCloud(string json, Action<bool> completed);
        void OnApplicationPause(bool paused);
    }

    public interface IGunArmySidebarBridge : IGunArmySdkBridge
    {
        void OpenSidebar(Action<bool> completed);
    }

    public static class GunArmyPlatformBridgeRegistry
    {
        public static IGunArmySdkBridge Current { get; private set; }

        public static void Register(IGunArmySdkBridge bridge)
        {
            Current = bridge;
        }

        public static void Unregister(IGunArmySdkBridge bridge)
        {
            if (ReferenceEquals(Current, bridge))
            {
                Current = null;
            }
        }

        internal static IGunArmySdkBridge Get(GunArmyPlatformKind kind)
        {
            return Current != null && Current.Kind == kind ? Current : null;
        }
    }

    public interface IGunArmyPlatform
    {
        string PlatformName { get; }
        bool SupportsRewardedVideo { get; }
        bool SupportsShare { get; }
        bool SupportsPurchase { get; }
        bool SupportsFriendLeaderboard { get; }
        void Initialize();
        void Login(Action<bool> completed);
        void ShowRewardedVideo(Action<bool> completed);
        void Share(Action<bool> completed);
        void Purchase(string productId, Action<bool> completed);
        void LoadFriendLeaderboard(Action<GunArmyLeaderboardEntry[]> completed);
        void SubmitLeaderboardScore(long score, Action<bool> completed);
        void VibrateShort();
        bool TryGetLocalString(string key, out string value);
        bool SetLocalString(string key, string value);
        void SaveCloud(string json, Action<bool> completed);
        void OnApplicationPause(bool paused);
    }

    public static class GunArmyPlatformService
    {
        public static IGunArmyPlatform Current { get; private set; }

        public static void Initialize()
        {
#if UNITY_EDITOR
            Current = new GunArmyEditorPlatform();
#elif GUNARMY_WECHAT || MINIGAME_SUBPLATFORM_WEIXIN
            Current = new GunArmyWeChatPlatform();
#elif GUNARMY_DOUYIN || MINIGAME_SUBPLATFORM_DOUYIN
            Current = new GunArmyDouyinPlatform();
#else
            Current = new GunArmyEditorPlatform();
#endif
            Current.Initialize();
            Current.Login(_ => { });
        }

        public static void NotifyApplicationPause(bool paused)
        {
            Current?.OnApplicationPause(paused);
        }

        public static bool TryGetLocalString(string key, out string value)
        {
            if (Current != null && Current.TryGetLocalString(key, out value))
            {
                return true;
            }

            if (PlayerPrefs.HasKey(key))
            {
                value = PlayerPrefs.GetString(key, string.Empty);
                // One-time migration for builds that previously wrote PlayerPrefs.
                Current?.SetLocalString(key, value);
                return true;
            }

            value = null;
            return false;
        }

        public static bool SetLocalString(string key, string value)
        {
            if (Current != null && Current.SetLocalString(key, value))
            {
                return true;
            }

            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
            return true;
        }
    }

    internal sealed class GunArmyEditorPlatform : IGunArmyPlatform
    {
        public string PlatformName => "Editor Mock";
#if UNITY_EDITOR
        public bool SupportsRewardedVideo => true;
#else
        public bool SupportsRewardedVideo => false;
#endif
        public bool SupportsShare => true;
        public bool SupportsPurchase => true;
        public bool SupportsFriendLeaderboard => false;
        public void Initialize() { }
        public void Login(Action<bool> completed) => completed?.Invoke(true);
        public void ShowRewardedVideo(Action<bool> completed) => completed?.Invoke(SupportsRewardedVideo);
        public void Share(Action<bool> completed) => completed?.Invoke(true);
        public void Purchase(string productId, Action<bool> completed) => completed?.Invoke(!string.IsNullOrEmpty(productId));
        public void LoadFriendLeaderboard(Action<GunArmyLeaderboardEntry[]> completed) => completed?.Invoke(null);
        public void SubmitLeaderboardScore(long score, Action<bool> completed) => completed?.Invoke(false);
        public void VibrateShort() { }
        public bool TryGetLocalString(string key, out string value)
        {
            if (PlayerPrefs.HasKey(key))
            {
                value = PlayerPrefs.GetString(key, string.Empty);
                return true;
            }
            value = null;
            return false;
        }
        public bool SetLocalString(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
            return true;
        }
        public void SaveCloud(string json, Action<bool> completed) => completed?.Invoke(true);
        public void OnApplicationPause(bool paused) { }
    }

    internal sealed class GunArmyWeChatPlatform : IGunArmyPlatform
    {
        public string PlatformName => "WeChat Mini Game";
        private IGunArmySdkBridge Bridge => GunArmyPlatformBridgeRegistry.Get(GunArmyPlatformKind.WeChat);
        public bool SupportsRewardedVideo => Bridge != null && Bridge.SupportsRewardedVideo;
        public bool SupportsShare => Bridge != null && Bridge.SupportsShare;
        public bool SupportsPurchase => Bridge != null && Bridge.SupportsPurchase;
        public bool SupportsFriendLeaderboard => Bridge != null && Bridge.SupportsFriendLeaderboard;
        public void Initialize()
        {
            if (Bridge == null) Debug.LogWarning("GunArmy: WeChat SDK bridge is not registered.");
            else Bridge.Initialize();
        }
        public void Login(Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.Login(completed); }
        public void ShowRewardedVideo(Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.ShowRewardedVideo(completed); }
        public void Share(Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.Share(completed); }
        public void Purchase(string productId, Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.Purchase(productId, completed); }
        public void LoadFriendLeaderboard(Action<GunArmyLeaderboardEntry[]> completed) { if (Bridge == null) completed?.Invoke(null); else Bridge.LoadFriendLeaderboard(completed); }
        public void SubmitLeaderboardScore(long score, Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.SubmitLeaderboardScore(score, completed); }
        public void VibrateShort() => Bridge?.VibrateShort();
        public bool TryGetLocalString(string key, out string value)
        {
            if (Bridge != null) return Bridge.TryGetLocalString(key, out value);
            value = null;
            return false;
        }
        public bool SetLocalString(string key, string value) => Bridge != null && Bridge.SetLocalString(key, value);
        public void SaveCloud(string json, Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.SaveCloud(json, completed); }
        public void OnApplicationPause(bool paused) => Bridge?.OnApplicationPause(paused);
    }

    internal sealed class GunArmyDouyinPlatform : IGunArmyPlatform
    {
        public string PlatformName => "Douyin Mini Game";
        private IGunArmySdkBridge Bridge => GunArmyPlatformBridgeRegistry.Get(GunArmyPlatformKind.Douyin);
        public bool SupportsRewardedVideo => Bridge != null && Bridge.SupportsRewardedVideo;
        public bool SupportsShare => Bridge != null && Bridge.SupportsShare;
        public bool SupportsPurchase => Bridge != null && Bridge.SupportsPurchase;
        public bool SupportsFriendLeaderboard => Bridge != null && Bridge.SupportsFriendLeaderboard;
        public void Initialize()
        {
            if (Bridge == null) Debug.LogWarning("GunArmy: Douyin SDK bridge is not registered.");
            else Bridge.Initialize();
        }
        public void Login(Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.Login(completed); }
        public void ShowRewardedVideo(Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.ShowRewardedVideo(completed); }
        public void Share(Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.Share(completed); }
        public void Purchase(string productId, Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.Purchase(productId, completed); }
        public void LoadFriendLeaderboard(Action<GunArmyLeaderboardEntry[]> completed) { if (Bridge == null) completed?.Invoke(null); else Bridge.LoadFriendLeaderboard(completed); }
        public void SubmitLeaderboardScore(long score, Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.SubmitLeaderboardScore(score, completed); }
        public void VibrateShort() => Bridge?.VibrateShort();
        public bool TryGetLocalString(string key, out string value)
        {
            if (Bridge != null) return Bridge.TryGetLocalString(key, out value);
            value = null;
            return false;
        }
        public bool SetLocalString(string key, string value) => Bridge != null && Bridge.SetLocalString(key, value);
        public void SaveCloud(string json, Action<bool> completed) { if (Bridge == null) completed?.Invoke(false); else Bridge.SaveCloud(json, completed); }
        public void OnApplicationPause(bool paused) => Bridge?.OnApplicationPause(paused);
    }
}
