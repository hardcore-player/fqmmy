#if (GUNARMY_DOUYIN || MINIGAME_SUBPLATFORM_DOUYIN) && !UNITY_EDITOR
using System;
using TTSDK;
using TTSDK.UNBridgeLib.LitJson;
using UnityEngine;

namespace GunArmy.Douyin
{
    // Lives in its own assembly: the gameplay assembly never references TTSDK types.
    internal sealed class GunArmyDouyinSdkBridge : IGunArmySidebarBridge
    {
        private const string RewardedVideoAdUnitId = "ctjagk2f1oj98j03mh";

        private bool initialized;
        private TTRewardedVideoAd rewardedVideoAd;
        private Action<bool> rewardedVideoCompleted;
        private bool rewardedVideoLoaded;
        private bool rewardedVideoLoading;
        private bool showRewardedVideoWhenLoaded;
        private Action<bool> shareCompleted;

        public GunArmyPlatformKind Kind => GunArmyPlatformKind.Douyin;
        public bool SupportsRewardedVideo => initialized &&
            !string.IsNullOrWhiteSpace(RewardedVideoAdUnitId) && rewardedVideoAd != null;
        public bool SupportsShare => initialized;
        public bool SupportsPurchase => false;
        public bool SupportsFriendLeaderboard => false;

#if (GUNARMY_DOUYIN || MINIGAME_SUBPLATFORM_DOUYIN) && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            GunArmyPlatformBridgeRegistry.Register(new GunArmyDouyinSdkBridge());
        }
#endif

        public void Initialize()
        {
            if (initialized) return;
            TT.InitSDK();
            initialized = true;
            CreateRewardedVideoAd();
        }

        public void OpenSidebar(Action<bool> completed)
        {
            TT.CheckScene(TTSideBar.SceneEnum.SideBar, supported =>
            {
                if (!supported)
                {
                    completed(false);
                    return;
                }
                var data = new JsonData();
                data["scene"] = "sidebar";
                TT.NavigateToScene(data, () => completed(true), () => { }, (_, __) => completed(false));
            }, () => { }, (_, __) => completed(false));
        }

        public void Login(Action<bool> completed)
        {
            if (!initialized) { completed?.Invoke(false); return; }
            TT.Login((code, anonymousCode, isLogin) => completed?.Invoke(isLogin),
                error => { Debug.LogWarning($"GunArmy Douyin login failed: {error}"); completed?.Invoke(false); }, false);
        }

        public void VibrateShort()
        {
            if (initialized) TT.VibrateShort(new VibrateShortParam());
        }

        public void ShowRewardedVideo(Action<bool> completed)
        {
            if (!SupportsRewardedVideo || rewardedVideoCompleted != null)
            {
                completed?.Invoke(false);
                return;
            }

            rewardedVideoCompleted = completed;
            if (rewardedVideoLoaded)
            {
                ShowLoadedRewardedVideo();
                return;
            }

            showRewardedVideoWhenLoaded = true;
            TryLoadRewardedVideo();
        }

        private void CreateRewardedVideoAd()
        {
            if (!initialized || rewardedVideoAd != null ||
                string.IsNullOrWhiteSpace(RewardedVideoAdUnitId))
            {
                return;
            }

            try
            {
                rewardedVideoAd = TT.CreateRewardedVideoAd(new CreateRewardedVideoAdParam
                {
                    AdUnitId = RewardedVideoAdUnitId,
                    Multiton = false,
                    ProgressTip = false
                });
                if (rewardedVideoAd == null)
                {
                    Debug.LogWarning("GunArmy Douyin rewarded video creation returned no ad instance.");
                    return;
                }

                rewardedVideoAd.OnLoad += OnRewardedVideoLoaded;
                rewardedVideoAd.OnError += OnRewardedVideoError;
                rewardedVideoAd.OnClose += OnRewardedVideoClosed;
                TryLoadRewardedVideo();
            }
            catch (Exception exception)
            {
                rewardedVideoAd = null;
                Debug.LogWarning($"GunArmy Douyin rewarded video creation failed: {exception.Message}");
            }
        }

        private void TryLoadRewardedVideo()
        {
            if (rewardedVideoAd == null || rewardedVideoLoading) return;
            try
            {
                rewardedVideoLoading = true;
                rewardedVideoAd.Load();
            }
            catch (Exception exception)
            {
                rewardedVideoLoading = false;
                Debug.LogWarning($"GunArmy Douyin rewarded video load failed: {exception.Message}");
                CompleteRewardedVideo(false);
            }
        }

        private void OnRewardedVideoLoaded()
        {
            rewardedVideoLoading = false;
            rewardedVideoLoaded = true;
            if (showRewardedVideoWhenLoaded && rewardedVideoCompleted != null)
            {
                ShowLoadedRewardedVideo();
            }
        }

        private void ShowLoadedRewardedVideo()
        {
            showRewardedVideoWhenLoaded = false;
            rewardedVideoLoaded = false;
            try
            {
                rewardedVideoAd.Show();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"GunArmy Douyin rewarded video show failed: {exception.Message}");
                CompleteRewardedVideo(false);
                TryLoadRewardedVideo();
            }
        }

        private void OnRewardedVideoError(int errorCode, string errorMessage)
        {
            rewardedVideoLoading = false;
            rewardedVideoLoaded = false;
            showRewardedVideoWhenLoaded = false;
            Debug.LogWarning($"GunArmy Douyin rewarded video error {errorCode}: {errorMessage}");
            CompleteRewardedVideo(false);
        }

        private void OnRewardedVideoClosed(bool isEnded, int count)
        {
            rewardedVideoLoading = false;
            rewardedVideoLoaded = false;
            showRewardedVideoWhenLoaded = false;
            CompleteRewardedVideo(isEnded && count > 0);
            TryLoadRewardedVideo();
        }

        private void CompleteRewardedVideo(bool success)
        {
            var completed = rewardedVideoCompleted;
            rewardedVideoCompleted = null;
            completed?.Invoke(success);
        }
        public void Share(Action<bool> completed)
        {
            if (!SupportsShare || shareCompleted != null)
            {
                completed?.Invoke(false);
                return;
            }

            shareCompleted = completed;
            var shareJson = new JsonData
            {
                ["title"] = "枪械军团",
                ["desc"] = "集结枪械，抵御怪物！",
                ["query"] = "source=share_reward"
            };
            try
            {
                TT.ShareAppMessage(shareJson,
                    _ => CompleteShare(true),
                    error =>
                    {
                        Debug.LogWarning($"GunArmy Douyin share failed: {error}");
                        CompleteShare(false);
                    },
                    () => CompleteShare(false));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"GunArmy Douyin share could not start: {exception.Message}");
                CompleteShare(false);
            }
        }

        private void CompleteShare(bool success)
        {
            var completed = shareCompleted;
            shareCompleted = null;
            completed?.Invoke(success);
        }

        public void Purchase(string productId, Action<bool> completed) => completed?.Invoke(false);
        public void LoadFriendLeaderboard(Action<GunArmyLeaderboardEntry[]> completed) => completed?.Invoke(null);
        public void SubmitLeaderboardScore(long score, Action<bool> completed) => completed?.Invoke(false);
        public bool TryGetLocalString(string key, out string value)
        {
            try
            {
                if (!TTStorage.HasKeySync(key))
                {
                    value = null;
                    return false;
                }
                value = TTStorage.GetStringSync(key, string.Empty);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"GunArmy Douyin local load failed for {key}: {exception.Message}");
                value = null;
                return false;
            }
        }

        public bool SetLocalString(string key, string value)
        {
            try
            {
                TTStorage.SetStringSync(key, value ?? string.Empty);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"GunArmy Douyin local save failed for {key}: {exception.Message}");
                return false;
            }
        }
        public void SaveCloud(string json, Action<bool> completed) => completed?.Invoke(false);
        public void OnApplicationPause(bool paused) { }
    }
}

#endif
