using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GunArmy
{
    public sealed class GunArmySafeArea : MonoBehaviour
    {
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private RectTransform rectTransform;

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
            {
                Apply();
            }
        }

        private void Apply()
        {
            var safeArea = Screen.safeArea;
            var anchorMin = safeArea.position;
            var anchorMax = safeArea.position + safeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }

    // Extend the existing background's edge pixels into the screen's unsafe margins.
    // The original artwork and gameplay controls remain aligned inside the safe area.
    public sealed class GunArmyBackgroundBleed : MonoBehaviour
    {
        private RawImage image;
        private Rect sourceUv;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        public void Initialize(Sprite sprite)
        {
            image = GetComponent<RawImage>();
            image.texture = sprite.texture;
            image.raycastTarget = false;
            var rect = sprite.textureRect;
            sourceUv = new Rect(rect.x / sprite.texture.width, rect.y / sprite.texture.height,
                rect.width / sprite.texture.width, rect.height / sprite.texture.height);
            Apply();
        }

        public static Rect CalculateUvRect(Rect source, Rect safeArea, Vector2 screenSize)
        {
            if (safeArea.width <= 0f || safeArea.height <= 0f || screenSize.x <= 0f || screenSize.y <= 0f)
                return source;
            float mapHeight = safeArea.width * 1600f / 720f;
            return new Rect(source.x - safeArea.x * source.width / safeArea.width,
                source.y - safeArea.y * source.height / mapHeight,
                screenSize.x * source.width / safeArea.width,
                screenSize.y * source.height / mapHeight);
        }

        private void Update()
        {
            if (image != null && (lastSafeArea != Screen.safeArea ||
                lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)) Apply();
        }

        private void Apply()
        {
            image.uvRect = CalculateUvRect(sourceUv, Screen.safeArea, new Vector2(Screen.width, Screen.height));
            lastSafeArea = Screen.safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }
    public sealed class GunArmyDesignArea : MonoBehaviour
    {
        private Vector2Int lastScreenSize;
        private Rect lastSafeArea;
        private RectTransform rectTransform;

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width ||
                lastScreenSize.y != Screen.height)
                Apply();
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            // The UI package uses normalized anchors on a 720x1400 reference canvas.
            // Letterboxing that reference aspect leaves visible black bands on common
            // 9:20 Douyin phones, so the design area must fill the already-safe parent.
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            lastSafeArea = Screen.safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }

    // Keep the movable information artwork and live values in one safe-area container.
    public sealed class GunArmyHudInformationLayout : MonoBehaviour
    {
        public const float RowHeightFraction = .109f;
        public const float FrameTop = .51f + 24.5f / (720f * RowHeightFraction);

        public static float CalculateTopPadding(Rect safeArea, Vector2 screenSize)
        {
            const float rowTop = 90f;
            if (screenSize.x <= 0f || safeArea.width <= 0f) return rowTop;
            var reportedInset = Mathf.Max(0f, screenSize.y - safeArea.yMax) * 720f / safeArea.width;
            return Mathf.Max(84f, rowTop - reportedInset);
        }

        private void LateUpdate() { Apply(Screen.safeArea, new Vector2(Screen.width, Screen.height)); }

        public void Apply(Rect safeArea, Vector2 screenSize)
        {
            var rect = (RectTransform)transform;
            var parent = (RectTransform)rect.parent;
            var widthScale = parent.rect.width / 720f;
            var padding = CalculateTopPadding(safeArea, screenSize) * widthScale;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, -padding);
            rect.sizeDelta = new Vector2(parent.rect.width, parent.rect.width * RowHeightFraction);
        }
    }

    public sealed class GunArmyUI : MonoBehaviour
    {
        private const float UpdatedDesignWidth = 720f;
        private const float UpdatedDesignHeight = 1400f;
        private const int ArtifactBaseTop = 952;
        private const int ArtifactBaseHeight = 185;
        private const float DeployedArtifactLift = 43f;
        private const float CoinFrameLeft = 8f;
        private const float CoinFrameWidth = 208f;
        private const float StageSpriteWidth = 384f;
        private const float StageSpriteHeight = 88f;
        private const float StageFrameLeft = (UpdatedDesignWidth - StageSpriteWidth) / 2f;
        private static readonly Color PanelColor = new Color(0.035f, 0.065f, 0.1f, 0.94f);
        private static readonly Color AccentColor = new Color(0.12f, 0.68f, 0.9f, 1f);
        private static readonly Color ButtonColor = new Color(0.08f, 0.35f, 0.52f, 1f);
        private static readonly Color HudGoldColor = new Color(1f, 0.84f, 0.2f, 1f);
        // 开袋界面（1111 交付）配色：面板羊皮纸上的深棕字、金色购买键字、未开启布袋压暗。
        private static readonly Color ChestInkColor = new Color32(72, 50, 36, 255);
        private static readonly Color ChestBuyInkColor = new Color32(88, 52, 14, 255);
        private static readonly Dictionary<string, Sprite> HudSprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> DeliverySprites = new Dictionary<string, Sprite>();
        private static readonly Color[] DeliveredQualityColors =
        {
            new Color32(154, 154, 154, 255), new Color32(255, 210, 78, 255),
            new Color32(57, 246, 255, 255), new Color32(122, 92, 255, 255),
            new Color32(192, 78, 255, 255), new Color32(255, 138, 43, 255),
            new Color32(57, 255, 138, 255)
        };
        private static readonly Color[] DeliveredRarityColors =
        {
            Color.white, new Color32(78, 255, 78, 255), new Color32(78, 168, 255, 255),
            new Color32(177, 78, 255, 255), new Color32(255, 210, 78, 255),
            new Color32(255, 78, 78, 255), new Color32(57, 255, 138, 255)
        };

        private GunArmyGame game;
        private bool initialized;
        private Font font;
        private RectTransform deferredUiRoot;
        public bool IsRebirthPreviewOpen => IsModalVisible(rebirthPanel);
        public bool HasBlockingInterface => IsModalVisible(mainPanel) ||
            IsModalVisible(characterPanel) ||
            IsModalVisible(collectionPanel) ||
            IsModalVisible(weaponDetailPanel) ||
            IsModalVisible(chestPanel) ||
            IsModalVisible(settingsPanel) ||
            IsModalVisible(rebirthPanel) ||
            IsModalVisible(onlineRewardPanel) ||
            IsModalVisible(subscriptionRewardPanel) ||
            IsModalVisible(entryRewardPanel) ||
            IsModalVisible(offlineRewardPanel) ||
            IsModalVisible(backpackDetailPanel) ||
            IsModalVisible(visitorProfilePanel) ||
            IsModalVisible(socialPanel) ||
            IsModalVisible(roomInvitePanel) ||
            IsModalVisible(friendRequestPanel) ||
            IsModalVisible(friendRemovalPanel) ||
            IsModalVisible(visitorDirectoryPanel);

        private static bool IsModalVisible(GameObject panel) => panel != null && panel.activeInHierarchy;

        private void SetModalActive(GameObject panel, bool active)
        {
            if (panel == null) return;
            panel.SetActive(active);
            game?.RefreshPauseState();
        }
        private GameObject mainPanel;
        private GameObject characterPanel;
        private GameObject collectionPanel;
        private GameObject weaponDetailPanel;
        private Image heroShowcase;
        private Image hudHeroPortrait;
        private Button hudCatalogButton;
        private GameObject hudPanel;
        private CanvasGroup hudInputGroup;
        private GameObject chestPanel;
        private GameObject settingsPanel;
        private GameObject rebirthPanel;
        private GameObject offlineRewardPanel;
        private GameObject onlineRewardPanel;
        private GameObject subscriptionRewardPanel;
        private GameObject entryRewardPanel;
        private Text rebirthCurrentWaveText;
        private Text rebirthResetWaveText;
        private Text rebirthRewardText;
        private Text rebirthMultiplierBeforeText;
        private Text rebirthMultiplierText;
        private Text mainCoinsText;
        private Text recordText;
        private Text profileNameText;
        private Text profileIdText;
        private Text profileCollectionPercentText;
        private Text profileWavePercentText;
        private Text profileMaxWaveText;
        private readonly Text[] profileQualityCountTexts = new Text[3];
        private readonly Image[] profileShowcaseIcons = new Image[6];
        private readonly Image[] profileShowcaseFrames = new Image[6];
        private readonly Image[] backpackCatalogFrames = new Image[9];
        private readonly Text[] profileShowcaseNames = new Text[6];
        private readonly Image[] profileShowcaseTierIcons = new Image[6];
        private readonly Outline[] profileShowcaseOutlines = new Outline[6];
        private readonly Text[] profileShowcaseCounts = new Text[6];
        private readonly Text[] backpackCatalogNames = new Text[9];
        private RectTransform stageHintFrame;
        private Text stageHintText;
        private float stageHintUntil;
        private readonly Image[] backpackCatalogIcons = new Image[9];
        private readonly int[] backpackPageWeaponIndices = new int[9];
        private int backpackPage;
        private Button backpackPreviousPageButton;
        private Button backpackNextPageButton;
        private Text backpackPageText;
        private readonly Button[] backpackCatalogHits = new Button[9];
        private GameObject backpackFilterMenu;
        private GameObject backpackDetailPanel;
        private GameObject backpackDetailDismissArea;
        private Button backpackDetailActionButton;
        private Image backpackEquipDisabledShade;
        private Image backpackDetailFrame;
        private const string BackpackArtPath = "GunArmyArt/背包素材改/背包素材改/PNG素材/";
        private int backpackDetailWeaponIndex = -1;
        private int backpackRarityFilter = -1;
        private Image profileCollectionFill;
        private Image profileWaveFill;
        private Text weaponDetailTitle;
        private Text weaponDetailLeft;
        private Text weaponDetailRight;
        private Image weaponDetailReferenceIcon;
        private Image weaponDetailExperienceFill;
        private Text weaponDetailTrait;
        private Text weaponDetailQuality;
        private Text weaponDetailLevel;
        private Text weaponDetailDamage;
        private Text weaponDetailExperienceText;
        private bool weaponDetailHudWasEnabled;
        private readonly Image[] weaponDetailStars = new Image[7];
        private Text coinText;
#if UNITY_EDITOR
        private const string LocalAdMenu = "Tools/GunArmy/本机模拟金币广告";
        private static string LocalAdKey => "GunArmy.LocalCoinAd." + Application.dataPath;
        internal static bool LocalAdEnabled => UnityEditor.EditorPrefs.GetBool(LocalAdKey,false);

        [UnityEditor.MenuItem(LocalAdMenu)]
        private static void ToggleLocalAd()
        {
            UnityEditor.EditorPrefs.SetBool(LocalAdKey,!LocalAdEnabled);
            var ui = UnityEngine.Object.FindFirstObjectByType<GunArmyUI>();
            if (ui && ui.localAdButton) ui.localAdButton.gameObject.SetActive(LocalAdEnabled);
        }

        [UnityEditor.MenuItem(LocalAdMenu,true)]
        private static bool ValidateLocalAd()
        {
            UnityEditor.Menu.SetChecked(LocalAdMenu,LocalAdEnabled);
            return true;
        }

        private Button localAdButton;
        private void ClaimLocalAd()
        {
            var platform = GunArmyPlatformService.Current;
            if (!LocalAdEnabled || !game || game.SaveData == null ||
                platform == null || !platform.SupportsRewardedVideo || !localAdButton.interactable) return;
            localAdButton.interactable = false;
            var reward = GunArmyProgression.ApplyCoinMultipliers(
                GunArmyProgression.StandardWaveBaseCoins(game.CurrentWave),game.SaveData);
            platform.ShowRewardedVideo(success =>
            {
                if (!this || !localAdButton || localAdButton.interactable) return;
                localAdButton.interactable = true;
                if (!success || !LocalAdEnabled || !game || game.SaveData == null) return;
                game.AddCoins(reward);
                game.Feedback?.Play(GunArmySound.Coin);
                RefreshState();
            });
        }
#endif
        private Text multiplierText;
        private Text shareRewardText;
        private Text killText;
        private RectTransform coinBalanceArtwork;

        internal bool TryGetCoinIconScreenPoint(out Vector2 point)
        {
            point = default;
            if (coinBalanceArtwork == null) return false;
            // Center of the painted coin on the 208 x 49 balance plaque.
            var local = Rect.NormalizedToPoint(coinBalanceArtwork.rect, new Vector2(25f / 208f, 25f / 49f));
            point = RectTransformUtility.WorldToScreenPoint(null, coinBalanceArtwork.TransformPoint(local));
            return true;
        }
        private Text backpackDpsText;
        private Image hudWeaponIcon;
        private readonly Image[] artifactSlotImages = new Image[GunArmyGame.DefenseSegmentCount];
        private Text timerText;
        private GameObject bottomWaveCard;
        private GameObject bottomDpsCard;
        private Text regionText;
        private Text chestAccessText;
        private Button baseChestButton;
        private RectTransform joystickBase;
        private RectTransform joystickKnob;
        private Button visitorPromptButton;
        private Text visitorPromptText;
        private GameObject visitorProfilePanel;
        private Text visitorProfileText;
        private Image visitorProfilePortrait;
        private Button visitorAddFriendButton;
        private Text visitorAddFriendText;
        private GunArmyVisitorBaseData selectedVisitorBase;
        private RectTransform miniMapPlayerMarker;
        private GameObject miniMapRoot;
        private Button visitorDirectoryButton;
        private Button returnHomeButton;
        private Button socialButton;
        private GameObject socialPanel;
        private Text socialStatusText;
        private Text socialPlayersText;
        private Text socialFriendsText;
        private Text socialTargetText;
        private Button socialAddFriendButton;
        private Text socialAddFriendText;
        private Button socialRemoveFriendButton;
        private string selectedSocialPlayerId;
        private GameObject roomInvitePanel;
        private Text roomInviteText;
        private GameObject friendRequestPanel;
        private Text friendRequestText;
        private Button friendRequestAcceptButton;
        private Button friendRequestRejectButton;
        private string respondingFriendRequestPlayerId;
        private GameObject friendRemovalPanel;
        private Text friendRemovalText;
        private Button friendRemovalConfirmButton;
        private Button friendRemovalCancelButton;
        private string friendRemovalPlayerId;
        private string friendRemovalDisplayName;
        private readonly HashSet<string> sentFriendRequestPlayerIds = new HashSet<string>();
        private readonly Image[] miniMapBaseMarkers = new Image[8];
        private GameObject visitorDirectoryPanel;
        private readonly GameObject[] visitorDirectoryRows = new GameObject[7];
        private readonly Text[] visitorDirectoryTexts = new Text[7];
        private readonly Button[] visitorDirectoryButtons = new Button[7];
        private Text navigationText;
        private GunArmyVisitorBaseData navigationTarget;
        private Button chestBuyButton;
        private Button chestMakeupButton;
        private Text chestMakeupLabel;
        private Button chestSkipButton;
        private Text chestOfferText;
        private Image chestOfferIcon;
        private Image chestSilhouetteIcon;
        private Image chestCardFrame;
        private const string BagGlowFramesPath = "GunArmyArt/宝袋特效/宝袋金粉辉光-完整淡出版-720适配/分帧PNG/";
        private readonly Sprite[] bagGlowFrames = new Sprite[6];
        private Image bagGlow;
        private Text chestNameText;
        private Text chestDpsText;
        private Text chestBenefitText, chestNoteText;
        private Text chestLevelText;
        private Text chestExperienceText;
        private Text chestQualityText;
        private RectTransform chestExperienceFill;
        private readonly Image[] chestStars = new Image[(int)WeaponRarity.Ultimate + 1];
        private RectTransform chestContent;
        private Material chestSilhouetteMaterial;
        private GunArmyUIReveal chestOfferReveal;
        private GunArmyUIReveal chestReveal;
        private bool chestRollActive;
        private float chestRollElapsed;
        private float chestRollNextTick;
        private int chestRollIndex;
        private int chestRollSlowTick;
        private bool chestRollRevealed;
        private RectTransform bossStrip;
        private int bossLevel;
        private readonly RectTransform[] bossSlots = new RectTransform[2];
        private readonly Image[] bossFaces = new Image[2];
        private readonly Image[] bossFills = new Image[2];
        private readonly Text[] bossTitles = new Text[2];
        private GameObject waveBanner;
        private Text waveBannerText;
        private GunArmyUIReveal waveBannerReveal;
        private const string November24Art = "GunArmyArt/1124新增/1124新增/";
        private int displayedWave;
        private Text settingsMusicButtonText;
        private Text settingsSoundButtonText;
        private Text settingsVibrationButtonText;
        private readonly RawImage[] settingsCheckboxes = new RawImage[3];
        private readonly Button[] deliveredSettingsButtons = new Button[4];
        private Button rebirthButton;
        private Image rebirthLockImage;
        private Text rebirthButtonText;
        private Text offlineCoinsText;
        private Button offlineClaimButton;
        private Button offlineDoubleClaimButton;

        public void Initialize(GunArmyGame owner)
        {
            game = owner;
            font = Resources.Load<Font>("GunArmyCjkSubset");
            if (font == null)
            {
                Debug.LogError("GunArmy CJK font missing: Resources/GunArmyCjkSubset.ttf");
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            EnsureEventSystem();
            BuildCanvas();
            RefreshState();
            initialized = true;
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.transform.SetParent(transform);
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();
        }

        private void BuildCanvas()
        {
            var canvasObject = new GameObject("GunArmy Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720f, 1400f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safeRoot = CreateRect("Safe Area", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeRoot.gameObject.AddComponent<GunArmySafeArea>();
            deferredUiRoot = safeRoot;
            BuildHud(safeRoot);

            if (game.NetworkClient != null)
            {
                game.NetworkClient.RoomChanged += RefreshSocialPanelIfOpen;
                game.NetworkClient.SocialChanged += OnSocialChanged;
            }
        }

        private void EnsureCollectionBuilt()
        {
            if (collectionPanel == null) BuildCollection(deferredUiRoot);
        }

        private void EnsureSocialBuilt()
        {
            if (socialPanel == null) BuildSocialPanel(deferredUiRoot);
        }

        private void EnsureFriendRemovalBuilt()
        {
            if (friendRemovalPanel == null) BuildFriendRemovalPanel(deferredUiRoot);
        }

        private void EnsureSettingsBuilt()
        {
            if (settingsPanel == null) BuildSettings(deferredUiRoot);
        }

        private void BuildMainMenu(RectTransform parent)
        {
            mainPanel = CreateImage("Main Menu", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, PanelColor).gameObject;
            var panel = (RectTransform)mainPanel.transform;

            var backdrop = CreateImage("Arena Backdrop", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            var backdropImage = backdrop.GetComponent<Image>();
            backdropImage.sprite = GunArmyArt.BattleDesert;
            backdropImage.color = new Color(0.34f, 0.48f, 0.58f, 0.42f);
            backdropImage.raycastTarget = false;
            CreateImage("Menu Shade", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.025f, 0.05f, 0.72f));

            heroShowcase = CreateImage("Hero Showcase", panel, new Vector2(0.025f, 0.57f), new Vector2(0.45f, 0.91f),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            heroShowcase.sprite = GunArmyArt.GetHero(game.SaveData.Character);
            heroShowcase.preserveAspect = true;
            heroShowcase.raycastTarget = true;
            heroShowcase.gameObject.AddComponent<GunArmyUIFloat>().Distance = 7f;
            var heroButton = heroShowcase.gameObject.AddComponent<Button>();
            heroButton.targetGraphic = heroShowcase;
            heroButton.onClick.AddListener(OpenCollection);

            var title = CreateText("Title", panel, new Vector2(0.39f, 0.82f), new Vector2(0.96f, 0.94f),
                Vector2.zero, Vector2.zero, "枪火军团", 72, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            var titleShadow = title.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0.75f, 1f, 0.75f);
            titleShadow.effectDistance = new Vector2(3f, -3f);
            CreateText("Subtitle", panel, new Vector2(0.42f, 0.76f), new Vector2(0.93f, 0.82f),
                Vector2.zero, Vector2.zero, "道路两侧40槽 · 自动火力防线", 27, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color(0.35f, 0.88f, 1f));

            var mainCoinIcon = CreateImage("Permanent Coin Icon", panel, new Vector2(0.48f, 0.695f), new Vector2(0.56f, 0.755f),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            mainCoinIcon.sprite = GunArmyArt.Coin;
            mainCoinIcon.preserveAspect = true;
            mainCoinIcon.raycastTarget = false;
            mainCoinsText = CreateText("Permanent Coins", panel, new Vector2(0.56f, 0.69f), new Vector2(0.94f, 0.755f),
                Vector2.zero, Vector2.zero, string.Empty, 33, TextAnchor.MiddleLeft, FontStyle.Bold, new Color(1f, 0.82f, 0.18f));
            recordText = CreateText("Record", panel, new Vector2(0.43f, 0.635f), new Vector2(0.95f, 0.695f),
                Vector2.zero, Vector2.zero, string.Empty, 24, TextAnchor.MiddleCenter, FontStyle.Normal, Color.white);

            var startButton = CreateButton("Start Button", panel, new Vector2(0.08f, 0.52f), new Vector2(0.59f, 0.61f),
                "开始战斗", 36, AccentColor);
            startButton.onClick.AddListener(game.StartRun);

            rebirthButton = CreateButton("Rebirth Button", panel, new Vector2(0.62f, 0.52f),
                new Vector2(0.92f, 0.61f), string.Empty, 25, new Color(0.84f, 0.42f, 0.08f, 1f));
            rebirthButtonText = rebirthButton.GetComponentInChildren<Text>();
            rebirthButton.onClick.AddListener(OpenRebirth);

            visitorPromptButton = CreateButton("Visit Nearby Base", panel, new Vector2(0.25f, 0.695f),
                new Vector2(0.75f, 0.735f), string.Empty, 25, new Color(0.16f, 0.45f, 0.54f, 0.96f));
            visitorPromptText = visitorPromptButton.GetComponentInChildren<Text>();
            visitorPromptButton.onClick.AddListener(OpenVisitorProfile);
            visitorPromptButton.gameObject.SetActive(false);

            var collectionButton = CreateButton("Collection Button", panel, new Vector2(0.04f, 0.91f),
                new Vector2(0.25f, 0.97f), "军械库", 25, new Color(0.28f, 0.18f, 0.46f, 1f));
            collectionButton.onClick.AddListener(OpenCollection);

            CreateText("Platform", panel, new Vector2(0.08f, 0.025f), new Vector2(0.92f, 0.075f),
                Vector2.zero, Vector2.zero, $"运行环境：{GunArmyPlatformService.Current.PlatformName}", 21,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Color(0.65f, 0.72f, 0.78f));
        }

        private void BuildCollection(RectTransform parent)
        {
            collectionPanel = CreateImage("Weapon Collection", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.012f, 0.018f, 0.018f, 0.55f)).gameObject;
            var collectionBackdropClose = CreateButton("Close Collection Blank", (RectTransform)collectionPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            collectionBackdropClose.transition = Selectable.Transition.None;
            collectionBackdropClose.onClick.AddListener(CloseCollection);
            var panel = CreateDesignArea("Profile Design Area", collectionPanel.transform);
            CreateBackpackPartImage("Backpack Header", panel, 0, 0f, 0f, 720f, 218f)
                .GetComponent<Image>().raycastTarget = true;
            CreateBackpackPartImage("Equipped Area Panel", panel, 1, 24f, 184f, 672f, 402f)
                .GetComponent<Image>().raycastTarget = true;
            CreateBackpackPartImage("Catalog Area Panel", panel, 2, 24f, 580f, 672f, 735f)
                .GetComponent<Image>().raycastTarget = true;
            var capacity = CreateBackpackPartImage("Backpack Capacity Frame", panel, 4, 528f, 82f, 160f, 48f);
            capacity.GetComponent<Image>().preserveAspect = true;
            // The delivered plaques include transparent margins. Allow room for their
            // visible inner border as well as the text, rather than sizing to the canvas.
            CreateBackpackPartImage("Equipped Slot Label Frame", panel, 10, 65f, 204f, 180f, 54f)
                .GetComponent<Image>().preserveAspect = true;
            var dps = CreateBackpackPartImage("Backpack DPS Artwork", panel, 10, 266f, 204f, 180f, 54f);
            dps.GetComponent<Image>().preserveAspect = true;
            backpackDpsText = CreateText("Backpack DPS Value", dps, new Vector2(.18f, .25f), new Vector2(.88f, .75f),
                Vector2.zero, Vector2.zero, string.Empty, 18, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color32(255, 232, 199, 255));
            backpackDpsText.resizeTextMinSize = 14;
            var strongest = CreateBackpackButton("Equip Strongest", panel, 266f, 628f, 180f, 54f, 10);
            strongest.transform.Find("Equip Strongest Artwork").GetComponent<Image>().preserveAspect = true;
            CreateText("Equip Strongest Label", strongest.transform, new Vector2(.18f, .25f),
                new Vector2(.88f, .75f), Vector2.zero, Vector2.zero, "一键最强", 18,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color32(255, 232, 199, 255));
            strongest.onClick.AddListener(() =>
            {
                CloseBackpackDetail();
                game.EquipStrongestWeapons();
            });
            CreateBackpackPartImage("Equipped Count Frame", panel, 10, 468f, 204f, 180f, 54f)
                .GetComponent<Image>().preserveAspect = true;
            CreateBackpackPartImage("Catalog Section Label Frame", panel, 10, 65f, 628f, 180f, 54f)
                .GetComponent<Image>().preserveAspect = true;
            CreateBackpackPartImage("Catalog Label Icon", panel, 7, 98f, 642f, 26f, 26f)
                .GetComponent<Image>().preserveAspect = true;
            CreateBackpackPartImage("Catalog Filter Button Artwork", panel, 11,
                466f, 625.26f, 181.82f, 59.48f).GetComponent<Image>().preserveAspect = true;
            CreateUpdatedText("Catalog Filter Button Label", panel,
                496f, 642f, 126f, 26f, "按星级筛选  ▼", 18, TextAnchor.MiddleCenter,
                new Color32(255, 238, 207, 255));
            CreateText("Backpack Title", panel, new Vector2(0.31f, 0.89f),
                new Vector2(0.69f, 0.965f), Vector2.zero, Vector2.zero, "背包", 48,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color32(72, 39, 51, 255));
            profileNameText = CreateText("Profile Player Name", capacity, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, "0/40", 23, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color32(72, 39, 51, 255));
            profileIdText = CreateUpdatedText("Profile Player Id", panel,
                500f, 218f, 126f, 26f, "0/6", 18, TextAnchor.MiddleCenter,
                new Color32(255, 232, 199, 255));
            CreateUpdatedText("Equipped Section Title", panel, 97f, 218f, 126f, 26f,
                "已装备法器", 18, TextAnchor.MiddleCenter, new Color32(255, 232, 199, 255));
            CreateUpdatedText("Catalog Section Title", panel, 121f, 642f, 102f, 26f,
                "已收集法器", 18, TextAnchor.MiddleCenter, new Color32(255, 232, 199, 255));
            profileCollectionPercentText = null;
            profileCollectionFill = null;
            profileWavePercentText = null;
            profileWaveFill = null;
            for (var index = 0; index < profileQualityCountTexts.Length; index++)
                profileQualityCountTexts[index] = null;
            profileMaxWaveText = null;
            for (var index = 0; index < profileShowcaseIcons.Length; index++)
            {
                var left = 76f + (index % 3) * (index % 3 == 2 ? 201f : 198f);
                var top = 263f + (index / 3) * 148f;
                profileShowcaseFrames[index] = CreateBackpackCellFrame("Backpack Slot Frame " + index,
                    panel, left, top, 140f);
                profileShowcaseIcons[index] = CreateImage("Profile Gun " + index, panel,
                    new Vector2((left + 20f) / 720f, 1f - (top + 100f) / 1400f),
                    new Vector2((left + 166f) / 720f, 1f - (top + 18f) / 1400f),
                    Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
                profileShowcaseIcons[index].preserveAspect = true;
                profileShowcaseIcons[index].raycastTarget = false;
                profileShowcaseNames[index] = CreateBackpackCellName("Equipped Weapon Name " + index,
                    profileShowcaseFrames[index]);
                profileShowcaseOutlines[index] = profileShowcaseIcons[index].gameObject.AddComponent<Outline>();
                profileShowcaseOutlines[index].effectDistance = new Vector2(2f, -2f);
                profileShowcaseTierIcons[index] = CreateUpdatedImage("Profile Gun Tier " + index, panel,
                    left + 12f, top + 110f, 20f, 20f, "UI_Profile", "tier_common").GetComponent<Image>();
                profileShowcaseCounts[index] = CreateUpdatedText("Profile Gun Count " + index, panel,
                    left + 128f, top + 110f, 34f, 20f, string.Empty, 16,
                    TextAnchor.MiddleRight, Color.white);
            }
            for (var index = 0; index < backpackCatalogIcons.Length; index++)
            {
                var cellX = 76f + (index % 3) * (index % 3 == 2 ? 201f : 198f);
                var cellY = 723f + (index / 3) * 166f;
                backpackCatalogFrames[index] = CreateBackpackCellFrame("Backpack Catalog Cell Frame " + index,
                    panel, cellX, cellY, 142f);
                backpackCatalogIcons[index] = CreateImage("Backpack Catalog Icon " + index, panel,
                    new Vector2((cellX + 22f) / 720f, 1f - (cellY + 101f) / 1400f),
                    new Vector2((cellX + 164f) / 720f, 1f - (cellY + 18f) / 1400f),
                    Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
                backpackCatalogIcons[index].preserveAspect = true;
                backpackCatalogIcons[index].raycastTarget = false;
                backpackCatalogNames[index] = CreateBackpackCellName("Backpack Catalog Name " + index,
                    backpackCatalogFrames[index]);
                backpackCatalogHits[index] = CreateButton("Backpack Catalog Hit " + index, panel,
                    new Vector2((cellX + 4f) / 720f, 1f - (cellY + 138f) / 1400f),
                    new Vector2((cellX + 182f) / 720f, 1f - (cellY + 4f) / 1400f),
                    string.Empty, 16, Color.clear);
                SetTransparentHitArea(backpackCatalogHits[index]);
                var capturedCatalogIndex = index;
                backpackCatalogHits[index].onClick.AddListener(() =>
                {
                    var weaponIndex = backpackPageWeaponIndices[capturedCatalogIndex];
                    if (weaponIndex >= 0) OpenBackpackWeaponDetail(weaponIndex, cellY, cellX);
                });
            }
            backpackPreviousPageButton = CreateBackpackButton("Backpack Previous Page", panel,
                220f, 1224f, 56f, 64f, 15);
            backpackNextPageButton = CreateBackpackButton("Backpack Next Page", panel,
                450f, 1224f, 56f, 64f, 16);
            CreateBackpackPartImage("Backpack Page Frame", panel, 17, 286f, 1230f, 154f, 50f);
            backpackPageText = CreateUpdatedText("Backpack Page Number", panel,
                296f, 1238f, 134f, 32f, "1 / 1", 22, TextAnchor.MiddleCenter,
                new Color32(247, 236, 224, 255));
            backpackPreviousPageButton.onClick.AddListener(() => ChangeBackpackPage(-1));
            backpackNextPageButton.onClick.AddListener(() => ChangeBackpackPage(1));
            BuildWeaponDetail(deferredUiRoot);
            var closeButton = CreateBackpackButton("Close Collection", panel, 45f, 78f, 72f, 72f, -1);
            closeButton.onClick.AddListener(CloseCollection);
            closeButton.transform.SetAsLastSibling();
            for (var index = 0; index < profileShowcaseIcons.Length; index++)
            {
                var cellX = 76f + (index % 3) * (index % 3 == 2 ? 201f : 198f);
                var cellY = 263f + (index / 3) * 148f;
                var slotHit = CreateButton("Backpack Equipped Slot Hit " + index, panel,
                    new Vector2((cellX + 4f) / 720f, 1f - (cellY + 136f) / 1400f),
                    new Vector2((cellX + 182f) / 720f, 1f - (cellY + 4f) / 1400f),
                    string.Empty, 16, Color.clear);
                SetTransparentHitArea(slotHit);
                var capturedSlot = index;
                slotHit.onClick.AddListener(() =>
                {
                    if (capturedSlot < game.SaveData.Turrets.Count)
                    {
                        var weaponIndex = System.Array.FindIndex(WeaponCatalog.All,
                            item => item.Type == game.SaveData.Turrets[capturedSlot].Type);
                        if (weaponIndex >= 0) OpenBackpackWeaponDetail(weaponIndex, cellY, cellX);
                    }
                });
            }
            var collected = CreateBackpackButton("Show All Collected", panel, 65f, 628f, 180f, 54f, -1);
            collected.onClick.AddListener(() =>
            {
                CloseBackpackDetail();
                backpackFilterMenu.SetActive(false);
                backpackRarityFilter = -1;
                backpackPage = 0;
                ApplyBackpackRarityFilter();
                game.Feedback.Play(GunArmySound.Click);
            });
            var filterHit = CreateBackpackButton("Catalog Star Filter", panel, 466f, 628f, 182f, 54f, -1);
            filterHit.onClick.AddListener(() =>
            {
                backpackFilterMenu.SetActive(!backpackFilterMenu.activeSelf);
            });
            BuildBackpackFilterMenu(panel);
            BuildBackpackDetail(panel);
            SetModalActive(collectionPanel, false);
        }

        private Image CreateBackpackCellFrame(string name, RectTransform parent, float x, float y, float height)
        {
            var bounds = CreateRect(name + " Bounds", parent,
                new Vector2(x / UpdatedDesignWidth, 1f - (y + height) / UpdatedDesignHeight),
                new Vector2((x + 186f) / UpdatedDesignWidth, 1f - y / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero);
            var frame = CreateImage(name, bounds, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            frame.sprite = Resources.Load<Sprite>(BackpackArtPath + "框1");
            frame.preserveAspect = true;
            frame.raycastTarget = false;
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 180f / 145f;
            return frame;
        }

        private Text CreateBackpackCellName(string name, Image frame)
        {
            // The name plaque occupies x 24–156 and y 106–132 on the 180 × 145 artwork.
            var label = CreateText(name, frame.transform, new Vector2(25f / 180f, 13f / 145f),
                new Vector2(155f / 180f, 39f / 145f), Vector2.zero, Vector2.zero, string.Empty,
                18, TextAnchor.MiddleCenter, FontStyle.Bold, new Color32(52, 29, 37, 255));
            label.resizeTextMinSize = 12;
            return label;
        }

        private void BuildBackpackDetail(RectTransform parent)
        {
            var dismissArea = CreateButton("Close Backpack Detail Blank", parent,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            dismissArea.transition = Selectable.Transition.None;
            dismissArea.onClick.AddListener(CloseBackpackDetail);
            backpackDetailDismissArea = dismissArea.gameObject;
            backpackDetailDismissArea.SetActive(false);
            backpackDetailPanel = CreateImage("Backpack Expanded Detail", parent,
                new Vector2(76f / UpdatedDesignWidth, 1f - 865f / UpdatedDesignHeight),
                new Vector2(262f / UpdatedDesignWidth, 1f - 723f / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.01f)).gameObject;
            var detailRect = (RectTransform)backpackDetailPanel.transform;
            var detailBackground = backpackDetailPanel.GetComponent<Image>();
            detailBackground.raycastTarget = true;

            var artwork = CreateRect("Backpack Action Artwork Bounds", detailRect,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fit = artwork.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 180f / 145f;
            backpackDetailFrame = artwork.gameObject.AddComponent<Image>();
            backpackDetailFrame.raycastTarget = false;

            var infoButton = CreateButton("Backpack Expanded Detail Info Button", artwork,
                new Vector2(.10f, .50f), new Vector2(.90f, .80f), string.Empty, 20, Color.clear);
            SetTransparentHitArea(infoButton);
            infoButton.onClick.AddListener(() =>
            {
                var selectedIndex = backpackDetailWeaponIndex;
                if (selectedIndex < 0 || selectedIndex >= WeaponCatalog.All.Length) return;
                CloseBackpackDetail();
                OpenWeaponDetail(selectedIndex);
            });

            backpackDetailActionButton = CreateButton("Backpack Expanded Detail Action", artwork,
                new Vector2(.10f, .19f), new Vector2(.90f, .50f), string.Empty, 18, Color.clear);
            SetTransparentHitArea(backpackDetailActionButton);
            backpackEquipDisabledShade = CreateImage("Backpack Equip Disabled Shade", artwork,
                new Vector2(21f / 180f, 35f / 145f), new Vector2(155f / 180f, 68f / 145f),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .65f)).GetComponent<Image>();
            backpackEquipDisabledShade.raycastTarget = false;
            backpackEquipDisabledShade.enabled = false;
            backpackDetailActionButton.onClick.AddListener(ApplyBackpackDetailAction);

            SetModalActive(backpackDetailPanel, false);
        }


        private void SetBackpackDetailPosition(float anchorTop, float anchorLeft)
        {
            if (backpackDetailPanel == null) return;
            const float detailWidth = 186f;
            const float detailHeight = 142f;
            // Place the action card over the selected cell.
            var top = Mathf.Clamp(anchorTop + (140f - detailHeight) * 0.5f,
                180f, UpdatedDesignHeight - detailHeight);
            var left = Mathf.Clamp(anchorLeft + (186f - detailWidth) * 0.5f,
                8f, UpdatedDesignWidth - detailWidth - 8f);
            var rect = (RectTransform)backpackDetailPanel.transform;
            rect.anchorMin = new Vector2(left / UpdatedDesignWidth,
                1f - (top + detailHeight) / UpdatedDesignHeight);
            rect.anchorMax = new Vector2((left + detailWidth) / UpdatedDesignWidth,
                1f - top / UpdatedDesignHeight);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void ApplyBackpackDetailAction()
        {
            if (backpackDetailWeaponIndex < 0 || backpackDetailWeaponIndex >= WeaponCatalog.All.Length)
                return;
            var weaponType = WeaponCatalog.All[backpackDetailWeaponIndex].Type;
            var changed = game.IsWeaponEquipped(weaponType)
                ? game.TryUnequipWeapon(weaponType)
                : game.TryEquipWeapon(weaponType);
            if (changed)
            {
                CloseBackpackDetail();
            }
        }

        private void CloseBackpackDetail()
        {
            backpackDetailWeaponIndex = -1;
            if (backpackDetailDismissArea != null) backpackDetailDismissArea.SetActive(false);
            if (backpackDetailPanel != null) SetModalActive(backpackDetailPanel, false);
        }

        private void BuildBackpackFilterMenu(RectTransform parent)
        {
            backpackFilterMenu = CreateImage("Backpack Star Filter Menu", parent,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0f, 0f, 0f, 0.01f)).gameObject;
            var filterRoot = (RectTransform)backpackFilterMenu.transform;
            backpackFilterMenu.GetComponent<Image>().raycastTarget = false;
            var menuImage = CreateBackpackPartImage("Backpack Star Filter Menu Artwork", filterRoot, 5,
                420f, 722f, 250f, 260f).GetComponent<Image>();
            menuImage.raycastTarget = false;
            var allButton = CreateBackpackButton("Filter All Rarities", filterRoot,
                428f, 684f, 236f, 38f, 13);
            CreateText("Filter All Rarities Label", allButton.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, "全部星级", 20, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color32(247, 236, 224, 255));
            allButton.onClick.AddListener(() =>
            {
                backpackRarityFilter = -1;
                backpackPage = 0;
                backpackFilterMenu.SetActive(false);
                ApplyBackpackRarityFilter();
            });
            for (var row = 0; row < 7; row++)
            {
                var rarity = 6 - row;
                var capturedRarity = rarity;
                var rowTop = 730f + row * 34f;
                var rowButton = CreateButton("Filter Rarity " + (rarity + 1), filterRoot,
                    new Vector2(428f / 720f, 1f - (rowTop + 32f) / 1400f),
                    new Vector2(664f / 720f, 1f - rowTop / 1400f), string.Empty, 16, Color.clear);
                SetTransparentHitArea(rowButton);
                // The bundled font has no U+2605 glyph; use the delivered star art on every device.
                for (var star = 0; star <= rarity; star++)
                {
                    var left = 30f + star * 24f;
                    var image = CreateImage("Filter Star " + (rarity + 1) + " " + star,
                        rowButton.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2(left, -10f), new Vector2(left + 20f, 10f), Color.white)
                        .GetComponent<Image>();
                    image.sprite = GunArmyArt.GetUpdate20261105BackpackPart(8);
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                }
                rowButton.onClick.AddListener(() =>
                {
                    backpackRarityFilter = capturedRarity;
                    backpackPage = 0;
                    backpackFilterMenu.SetActive(false);
                    ApplyBackpackRarityFilter();
                });
            }
            backpackFilterMenu.SetActive(false);
        }

        private void ApplyBackpackRarityFilter()
        {
            var matches = new List<int>();
            for (var index = 0; index < WeaponCatalog.All.Length; index++)
            {
                var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection,
                    WeaponCatalog.All[index].Type);
                if (progress.Unlocked && (backpackRarityFilter < 0 ||
                    (int)WeaponCatalog.All[index].Rarity == backpackRarityFilter)) matches.Add(index);
            }
            var weaponFrame = Resources.Load<Sprite>(BackpackArtPath + "武器框");
            var emptyFrame = Resources.Load<Sprite>(BackpackArtPath + "框1");
            var pageCount = Mathf.Max(1, Mathf.CeilToInt(matches.Count / (float)backpackCatalogIcons.Length));
            backpackPage = Mathf.Clamp(backpackPage, 0, pageCount - 1);
            for (var slot = 0; slot < backpackCatalogIcons.Length; slot++)
            {
                var offset = backpackPage * backpackCatalogIcons.Length + slot;
                var visible = offset < matches.Count;
                backpackPageWeaponIndices[slot] = visible ? matches[offset] : -1;
                backpackCatalogFrames[slot].sprite = visible ? weaponFrame : emptyFrame;
                backpackCatalogIcons[slot].gameObject.SetActive(visible);
                backpackCatalogHits[slot].gameObject.SetActive(visible);
                backpackCatalogNames[slot].gameObject.SetActive(visible);
                if (!visible) continue;
                var weapon = WeaponCatalog.All[matches[offset]];
                backpackCatalogNames[slot].text = weapon.DisplayName;
                var image = backpackCatalogIcons[slot];
                image.sprite = GunArmyArt.GetWeaponReference(weapon.Type);
                image.enabled = image.sprite != null;
                image.color = Color.white;
                NormalizeWeaponImageVisual(image, weapon.Type, false);
                GunArmyQualityFx.Bind(image, weapon.Type,
                    GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, weapon.Type).Quality);
            }
            backpackPageText.text = (backpackPage + 1) + " / " + pageCount;
            backpackPreviousPageButton.interactable = backpackPage > 0;
            backpackNextPageButton.interactable = backpackPage < pageCount - 1;
        }

        private void ChangeBackpackPage(int direction)
        {
            CloseBackpackDetail();
            backpackPage += direction;
            ApplyBackpackRarityFilter();
        }

        private RectTransform CreateBackpackPartImage(string name, Transform parent, int part,
            float left, float top, float width, float height)
        {
            var rect = CreateImage(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, Color.white);
            var image = rect.GetComponent<Image>();
            image.sprite = GunArmyArt.GetUpdate20261105BackpackPart(part);
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.color = image.sprite == null ? Color.clear : Color.white;
            return rect;
        }

        private Button CreateBackpackButton(string name, RectTransform parent,
            float left, float top, float width, float height, int artworkPart)
        {
            var button = CreateButton(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                string.Empty, 20, Color.clear);
            SetTransparentHitArea(button);
            if (artworkPart >= 0)
            {
                var artwork = CreateImage(name + " Artwork", button.transform,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
                var image = artwork.GetComponent<Image>();
                image.sprite = GunArmyArt.GetUpdate20261105BackpackPart(artworkPart);
                image.type = Image.Type.Simple;
                image.raycastTarget = false;
                image.color = image.sprite == null ? Color.clear : Color.white;
            }
            return button;
        }

        private static void SetTransparentHitArea(Button button)
        {
            var image = button.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0f);
            colors.pressedColor = new Color(1f, 1f, 1f, 0f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0f);
            button.colors = colors;
        }

        private void BuildWeaponDetail(RectTransform parent)
        {
            weaponDetailPanel = CreateImage("Weapon Detail Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color32(55,25,44,255)).gameObject;
            var dismiss = CreateButton("Close Weapon Detail Blank", (RectTransform)weaponDetailPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            SetTransparentHitArea(dismiss);
            dismiss.onClick.AddListener(CloseWeaponDetail);
            var panel = CreateImage("Weapon Detail Window", weaponDetailPanel.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            var art = panel.GetComponent<Image>();
            art.sprite = Resources.Load<Sprite>("GunArmyArt/DetailScroll");
            art.raycastTarget = true;
            var fit = panel.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = art.sprite.rect.width / art.sprite.rect.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            // Positions on the 1086 x 1448 scroll, measured from the top left.
            Vector2 At(float x, float y) => new Vector2(x / 1086f, 1f - y / 1448f);
            var ink = new Color32(50, 26, 42, 255);
            var ivory = new Color32(255, 240, 204, 255);
            Text Label(string key, string value, float x, float y, float width, float height,
                int size, Color tint)
            {
                var text = CreateText("Weapon Detail " + key, panel,
                    At(x-width/2,y+height/2), At(x+width/2,y-height/2),
                    Vector2.zero, Vector2.zero, value, size, TextAnchor.MiddleCenter, FontStyle.Bold, tint);
                text.resizeTextMinSize = 9;
                return text;
            }
            var close = CreateButton("Close Weapon Detail", panel, At(851,244), At(972,122),
                string.Empty, 1, Color.clear);
            SetTransparentHitArea(close);
            close.onClick.AddListener(CloseWeaponDetail);
            Label("Heading", "法器详情", 543,209,204,57,28,ink);
            weaponDetailTitle = Label("Title","",543,286,570,80,39,ink);
            for (int i=0; i<weaponDetailStars.Length; i++)
            {
                var star = CreateImage("Weapon Detail Star " + i, panel, At(521,369), At(565,325),
                    Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
                star.sprite = GunArmyArt.OpenBagStar;
                star.preserveAspect = true;
                star.raycastTarget = false;
                weaponDetailStars[i] = star;
            }
            weaponDetailReferenceIcon = CreateImage("Weapon Reference", panel, At(356,713), At(730,363),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            weaponDetailReferenceIcon.preserveAspect = true;
            weaponDetailReferenceIcon.raycastTarget = false;
            weaponDetailQuality = Label("Quality","",446,740,122,52,25,ivory);
            weaponDetailLevel = Label("Level","",623,740,156,52,25,ivory);
            Text Stat(string key, string title, float x, float y)
            {
                Label(key+" Label",title,x,y,270,46,23,ink);
                return Label(key+" Value","",x,y+48,284,59,30,ink);
            }
            weaponDetailDamage = Stat("Damage","伤害",380,858);
            weaponDetailLeft = Stat("Rate","射速",706,858);
            weaponDetailRight = Stat("Dps","秒伤",380,980);
            weaponDetailTrait = Stat("Trait","特性",706,980);
            weaponDetailExperienceText = Label("Experience Label","",543,1104,520,54,25,ink);
            weaponDetailExperienceFill = CreateImage("Weapon Detail Experience Fill", panel,
                At(273,1170), At(811,1146), Vector2.zero, Vector2.zero,
                new Color32(255,180,44,255)).GetComponent<Image>();
            weaponDetailExperienceFill.sprite = GunArmyVisuals.GetRoundedRectSprite();
            weaponDetailExperienceFill.type = Image.Type.Filled;
            weaponDetailExperienceFill.fillMethod = Image.FillMethod.Horizontal;
            weaponDetailExperienceFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            weaponDetailExperienceFill.raycastTarget = false;
            SetModalActive(weaponDetailPanel, false);
        }

        private void OpenWeaponDetail(int weaponIndex)
        {
            if (!weaponDetailPanel.activeSelf)
            {
                weaponDetailHudWasEnabled = hudInputGroup == null || hudInputGroup.interactable;
            }
            game.RefreshPauseState();
            SetGameplayHudInputEnabled(false);
            var weapon = WeaponCatalog.All[weaponIndex];
            var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, weapon.Type);
            var level = progress.Unlocked ? Mathf.Max(1, progress.Level) : 1;
            var equipped = game.SaveData.Turrets.Find(item => item.Type == weapon.Type);
            var quality = equipped != null ? equipped.Quality : progress.Quality;
            var multiplier = GunArmyProgression.DamageFactor(level, quality);
            weaponDetailTitle.text = weapon.DisplayName;
            weaponDetailQuality.text = GunArmyProgression.QualityName(quality);
            weaponDetailLevel.text = "等级 " + level;
            for (var index = 0; index < weaponDetailStars.Length; index++)
            {
                weaponDetailStars[index].gameObject.SetActive(index <= (int)weapon.Rarity);
                weaponDetailStars[index].color = new Color32(255, 205, 35, 255);
                float center = .5f + (index - (int)weapon.Rarity * .5f) * .048f;
                weaponDetailStars[index].rectTransform.anchorMin = new Vector2(center-.021f,.744f);
                weaponDetailStars[index].rectTransform.anchorMax = new Vector2(center+.021f,.776f);
            }
            weaponDetailReferenceIcon.sprite = GunArmyArt.GetWeaponReference(weapon.Type);
            weaponDetailReferenceIcon.enabled = weaponDetailReferenceIcon.sprite != null;
            SetModalActive(weaponDetailPanel, true);
            Canvas.ForceUpdateCanvases();
            NormalizeWeaponImageVisual(weaponDetailReferenceIcon, weapon.Type, false);
            GunArmyQualityFx.Bind(weaponDetailReferenceIcon, weapon.Type, quality);
            weaponDetailDamage.text = (weapon.Damage * multiplier).ToString("0.##");
            weaponDetailLeft.text = (1f / Mathf.Max(.01f, weapon.FireInterval)).ToString("0.##") + "/秒";
            weaponDetailRight.text = GunArmyProgression.FormatDps(weapon.BaseDps * multiplier);
            weaponDetailTrait.text = GunArmyProgression.TraitName(weapon.Trait);
            var experience = progress.Unlocked ? progress.Experience : 0;
            var required = GunArmyProgression.ExperienceForNextLevel(level);
            weaponDetailExperienceText.text = $"经验 {experience} / {required}";
            weaponDetailExperienceFill.fillAmount = Mathf.Clamp01((float)experience / required);
            weaponDetailPanel.transform.SetAsLastSibling();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void CloseWeaponDetail()
        {
            if (weaponDetailPanel == null || !weaponDetailPanel.activeSelf) return;
            SetModalActive(weaponDetailPanel, false);
            game.RefreshPauseState();
            SetGameplayHudInputEnabled(weaponDetailHudWasEnabled);
        }

        private void OpenDeployedWeaponInfo(int segmentIndex)
        {
            if (game.IsChestOpen ||
                !game.TryGetDeployedWeapon(segmentIndex, out var weapon)) return;
            EnsureCollectionBuilt();
            var index = System.Array.FindIndex(WeaponCatalog.All, item => item.Type == weapon.Type);
            if (index >= 0) OpenWeaponDetail(index);
        }
        private void OpenBackpackWeaponDetail(int weaponIndex, float anchorTop, float anchorLeft)
        {
            if (backpackDetailPanel == null || weaponIndex < 0 || weaponIndex >= WeaponCatalog.All.Length)
                return;
            if (backpackFilterMenu != null) backpackFilterMenu.SetActive(false);
            backpackDetailWeaponIndex = weaponIndex;
            SetBackpackDetailPosition(anchorTop, anchorLeft);
            if (backpackDetailDismissArea != null) backpackDetailDismissArea.SetActive(true);
            SetModalActive(backpackDetailPanel, true);
            backpackDetailPanel.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            RefreshBackpackDetail();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void OpenCollection()
        {
            EnsureCollectionBuilt();
            CloseBackpackDetail();
            backpackFilterMenu.SetActive(false);
            backpackRarityFilter = -1;
            backpackPage = 0;
            game.RefreshPauseState();
            SetGameplayHudInputEnabled(false);
            collectionPanel.transform.SetAsLastSibling();
            SetModalActive(collectionPanel, true);
            Canvas.ForceUpdateCanvases();
            RefreshCollection();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void CloseCollection()
        {
            CloseCollection(true);
        }

        private void CloseCollection(bool playFeedback)
        {
            CloseWeaponDetail();
            CloseBackpackDetail();
            SetModalActive(collectionPanel, false);
            SetGameplayHudInputEnabled(true);
            game.RefreshPauseState();
            if (playFeedback) game.Feedback.Play(GunArmySound.Click);
        }

        private void OpenSettingsFromCollection()
        {
            CloseCollection(false);
            OpenSettings();
        }

        private void SetGameplayHudInputEnabled(bool enabled)
        {
            if (hudInputGroup == null)
            {
                return;
            }

            hudInputGroup.interactable = enabled;
            hudInputGroup.blocksRaycasts = enabled;
        }

        private void BuildCharacterSelection(RectTransform parent)
        {
            characterPanel = CreateImage("Character Selection", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.015f, 0.03f, 0.05f, 0.98f)).gameObject;
            var panel = (RectTransform)characterPanel.transform;
            CreateText("Character Title", panel, new Vector2(0.12f, 0.82f), new Vector2(0.88f, 0.91f),
                Vector2.zero, Vector2.zero, "选择主角", 52, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            CreateText("Character Hint", panel, new Vector2(0.12f, 0.75f), new Vector2(0.88f, 0.82f),
                Vector2.zero, Vector2.zero, "选择结果会自动保存", 26, TextAnchor.MiddleCenter,
                FontStyle.Normal, new Color(0.55f, 0.85f, 1f));

            CreateCharacterChoice(panel, GunArmyCharacter.Male, new Vector2(0.08f, 0.28f),
                new Vector2(0.48f, 0.72f), "男主角");
            CreateCharacterChoice(panel, GunArmyCharacter.Female, new Vector2(0.52f, 0.28f),
                new Vector2(0.92f, 0.72f), "女主角");
        }

        private void CreateCharacterChoice(RectTransform parent, GunArmyCharacter character,
            Vector2 anchorMin, Vector2 anchorMax, string label)
        {
            var button = CreateButton(character + " Character", parent, anchorMin, anchorMax, label, 30, ButtonColor);
            var labelRect = (RectTransform)button.GetComponentInChildren<Text>().transform;
            labelRect.anchorMin = new Vector2(0f, 0.02f);
            labelRect.anchorMax = new Vector2(1f, 0.2f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var image = CreateImage("Portrait", button.transform, new Vector2(0.12f, 0.22f), new Vector2(0.88f, 0.94f),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            image.sprite = GunArmyArt.GetHero(character);
            image.preserveAspect = true;
            image.raycastTarget = false;
            button.onClick.AddListener(() => game.SelectCharacter(character));
        }

        private void BuildHud(RectTransform parent)
        {
            hudPanel = CreateRect("HUD", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            hudInputGroup = hudPanel.AddComponent<CanvasGroup>();
            var panel = (RectTransform)hudPanel.transform;

            var battlefield = BuildBattlefieldBackground();
            var controls = CreateBottomLayout("Battlefield Controls", panel);
            AddBattleArt("Defense Line", battlefield, "defense_line", 0, 742, 720, 225);
            for (var i = 0; i < GunArmyGame.DefenseSegmentCount; i++)
                AddBattleArt("Artifact Base " + i, battlefield, "artifact_base", 6 + i * 119,
                    ArtifactBaseTop, 114, ArtifactBaseHeight,
                    preserveAspect: true);
            AddBattleArt("Bag Shadow", battlefield, "bag_shadow", 303, 1133, 114, 139,
                preserveAspect: true).color = Color.black;
            var informationRoot = CreateRect("HUD Top Information", panel,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var informationLayout = informationRoot.gameObject.AddComponent<GunArmyHudInformationLayout>();
            const float rowHeight = UpdatedDesignWidth * GunArmyHudInformationLayout.RowHeightFraction;
            const float frameTop = GunArmyHudInformationLayout.FrameTop;
            const float stageBottom = frameTop - StageSpriteHeight / rowHeight;
            const float sidebarOffset = stageBottom - frameTop;
            var coinsAndSidebar = CreateRect("Coins And Sidebar", informationRoot,
                new Vector2(0f, sidebarOffset), new Vector2(1f, 1f + sidebarOffset), Vector2.zero, Vector2.zero);
            CreateArtifactSlotImages(controls);
            informationLayout.Apply(Screen.safeArea, new Vector2(Screen.width, Screen.height));
            BuildRewardSidebar(coinsAndSidebar);

            hudHeroPortrait = CreateImage("HUD Profile", panel, new Vector2(0.026f, 0.884f), new Vector2(0.220444f, 0.984f),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            SetHudSprite(hudHeroPortrait, "icon_avatar");
            var profileButton = hudHeroPortrait.gameObject.AddComponent<Button>();
            profileButton.targetGraphic = hudHeroPortrait;
            profileButton.onClick.AddListener(OpenCollection);
            hudHeroPortrait.gameObject.SetActive(false);
            coinBalanceArtwork = CreateImage("Coin Balance Artwork", coinsAndSidebar,
                new Vector2(CoinFrameLeft / UpdatedDesignWidth, frameTop - 49f / rowHeight),
                new Vector2((CoinFrameLeft + CoinFrameWidth) / UpdatedDesignWidth, frameTop),
                Vector2.zero, Vector2.zero, Color.white);
            var balanceImage = coinBalanceArtwork.GetComponent<Image>();
            balanceImage.sprite = Resources.Load<Sprite>(November24Art + "左上标1124");
            balanceImage.preserveAspect = true;
            balanceImage.raycastTarget = false;
            coinText = CreateText("Coins", coinBalanceArtwork, new Vector2(.21f, .12f), new Vector2(.62f, .91f),
                Vector2.zero, Vector2.zero, string.Empty, 27, TextAnchor.MiddleCenter, FontStyle.Bold, Color.black);
            coinText.resizeTextForBestFit = true;
            coinText.resizeTextMinSize = 12;
            coinText.resizeTextMaxSize = 27;
#if UNITY_EDITOR
            localAdButton = CreateButton("Local Coin Ad",coinBalanceArtwork,
                new Vector2(1.04f,0f),new Vector2(1.72f,1f),"模拟广告",24,new Color32(67,42,81,245));
            localAdButton.onClick.AddListener(ClaimLocalAd);
            localAdButton.gameObject.SetActive(LocalAdEnabled);
#endif
            multiplierText = CreateText("Multiplier", coinBalanceArtwork, new Vector2(.64f, .12f), new Vector2(.95f, .91f),
                Vector2.zero, Vector2.zero, string.Empty, 24, TextAnchor.MiddleCenter, FontStyle.Bold, Color.black);
            multiplierText.resizeTextMinSize = 10;

            // Keep legacy diagnostics for the in-editor audit, but do not paint a
            // second bar over the delivered battlefield composition.
            var hiddenDiagnostics = CreateRect("Hidden HUD Diagnostics", panel, Vector2.zero,
                Vector2.one, Vector2.zero, Vector2.zero);
            regionText = CreateText("Current World Region", hiddenDiagnostics, new Vector2(0.025f, 0.845f),
                new Vector2(0.57f, 0.869f), Vector2.zero, Vector2.zero, string.Empty, 20,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Color(0.52f, 0.88f, 1f));
            killText = CreateText("Kills", hiddenDiagnostics, new Vector2(0.025f, 0.824f), new Vector2(0.54f, 0.847f),
                Vector2.zero, Vector2.zero, string.Empty, 19, TextAnchor.MiddleLeft, FontStyle.Normal,
                new Color(0.55f, 0.86f, 1f));
            timerText = CreateText("Timer", hiddenDiagnostics, new Vector2(0.56f, 0.845f), new Vector2(0.75f, 0.869f),
                Vector2.zero, Vector2.zero, string.Empty, 20, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color(1f, 0.84f, 0.2f));
            chestAccessText = CreateText("Chest Access Status", hiddenDiagnostics, new Vector2(0.76f, 0.845f),
                new Vector2(0.98f, 0.869f), Vector2.zero, Vector2.zero, string.Empty, 19,
                TextAnchor.MiddleRight, FontStyle.Bold, new Color(1f, 0.64f, 0.9f));
            hiddenDiagnostics.gameObject.SetActive(false);

            var shareButton = CreateButton("HUD Share Benefits", panel, new Vector2(0.153f, 0.027f),
                new Vector2(0.286f, 0.093f), string.Empty, 20, Color.white);
            SetHudButtonSprite(shareButton, "btn_share");
             shareButton.onClick.AddListener(() => game.ShareForOfflineReward(ShowShareResult));
            shareRewardText = CreateText("Share Reward Amount", shareButton.transform,
                new Vector2(0.25f, 0.12f), new Vector2(1.0f, 0.42f), Vector2.zero, Vector2.zero,
                string.Empty, 19, TextAnchor.MiddleCenter, FontStyle.Bold, HudGoldColor);
            shareRewardText.resizeTextForBestFit = false;
            shareButton.gameObject.SetActive(false);

            const float actionBottom = 24f / 1280f;
            const float actionTop = actionBottom + .08f;
            hudCatalogButton = CreateButton("HUD Catalog", controls, new Vector2(0.067f, actionBottom),
                new Vector2(0.250f, actionTop), "背包", 25, Color.white);
            SetMainInterfaceButtonSprite(hudCatalogButton, Resources.Load<Sprite>("GunArmyArt/UI/NewVersion/MainInterface/button_backpack"));
            hudCatalogButton.image.preserveAspect = true;
            hudCatalogButton.GetComponentInChildren<Text>().gameObject.SetActive(false);
            hudCatalogButton.onClick.AddListener(OpenCollection);

            const float glowSize = 186f;
            const float bagCenter = 77.5f;
            bagGlow = CreateImage("HUD Bag Glow", controls,
                new Vector2((360f - glowSize / 2f) / 720f, (bagCenter - glowSize / 2f) / 1280f),
                new Vector2((360f + glowSize / 2f) / 720f, (bagCenter + glowSize / 2f) / 1280f),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            bagGlow.preserveAspect = true;
            bagGlow.raycastTarget = false;
            for (var i = 0; i < bagGlowFrames.Length; i++)
                bagGlowFrames[i] = Resources.Load<Sprite>(BagGlowFramesPath + $"frame_{i + 1:00}");
            bagGlow.sprite = bagGlowFrames[0];
            bagGlow.enabled = bagGlow.sprite != null;
            var bagArtwork = CreateImage("Open Home Chest", controls, new Vector2(303f / 720f, 8f / 1280f),
                new Vector2(417f / 720f, 147f / 1280f), Vector2.zero, Vector2.zero, Color.white);
            baseChestButton = bagArtwork.gameObject.AddComponent<Button>();
            baseChestButton.targetGraphic = bagArtwork.GetComponent<Image>();
            SetMainInterfaceButtonSprite(baseChestButton, Resources.Load<Sprite>("GunArmyArt/UI/NewVersion/MainInterface/bag"));
            var baseChestHotspot = baseChestButton.GetComponent<Image>();
            baseChestHotspot.preserveAspect = true;
            baseChestHotspot.raycastTarget = true;
            baseChestButton.onClick.AddListener(OpenHomeChest);

            rebirthButton = CreateButton("HUD Rebirth", controls, new Vector2(0.750f, actionBottom),
                new Vector2(0.940f, actionTop), string.Empty, 20, Color.white);
            SetMainInterfaceButtonSprite(rebirthButton, Resources.Load<Sprite>("GunArmyArt/UI/NewVersion/MainInterface/button_rebirth"));
            rebirthButton.image.preserveAspect = true;
            rebirthLockImage = CreateImage("Rebirth Lock", rebirthButton.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            rebirthLockImage.sprite = Resources.Load<Sprite>("GunArmyArt/UI/NewVersion/MainInterface/rebirth_lock");
            rebirthLockImage.preserveAspect = true;
            rebirthLockImage.raycastTarget = false;
            rebirthLockImage.gameObject.SetActive(!game.CanRebirth);
            rebirthButtonText = rebirthButton.GetComponentInChildren<Text>();
            rebirthButtonText.gameObject.SetActive(false);
            rebirthButton.onClick.AddListener(OpenRebirth);
            waveBanner = CreateImage("Wave Banner", informationRoot,
                new Vector2(StageFrameLeft / UpdatedDesignWidth, stageBottom),
                new Vector2((StageFrameLeft + StageSpriteWidth) / UpdatedDesignWidth, frameTop),
                Vector2.zero, Vector2.zero, Color.white).gameObject;
            var waveBannerImage = waveBanner.GetComponent<Image>();
            waveBannerImage.sprite = LoadWaveBannerSprite();
            // The source includes 第 and 关; only the number is drawn in its middle gap.
            waveBannerImage.type = Image.Type.Simple;
            waveBannerImage.preserveAspect = true;
            waveBannerImage.color = waveBannerImage.sprite == null ? Color.black : Color.white;
            waveBannerImage.raycastTarget = false;
            // Keep the digits slightly shorter than the characters in the artwork.
            waveBannerText = CreateText("Wave Banner Text", waveBanner.transform,
                new Vector2(167f / StageSpriteWidth, 0f), new Vector2(268f / StageSpriteWidth, 1f),
                Vector2.zero, Vector2.zero, string.Empty, 48,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color32(72, 39, 51, 255));
            waveBannerText.resizeTextForBestFit = false;
            SetWaveBannerNumber(game.CurrentWave);
            waveBannerText.raycastTarget = false;
            waveBannerReveal = waveBanner.AddComponent<GunArmyUIReveal>();
            BuildBossStrip(informationRoot);
            // The battle HUD uses one consistent gold treatment. This also covers
            // runtime-only labels such as the selected turret detail.
            foreach (var hudText in hudPanel.GetComponentsInChildren<Text>(true))
            {
                hudText.color = HudGoldColor;
            }
            waveBannerText.color = new Color32(72, 39, 51, 255);
            coinText.color = multiplierText.color = Color.black;

            var hintAnchor = new Vector2(.5f, stageBottom);
            stageHintFrame = CreateImage("Stage Hint", informationRoot, hintAnchor, hintAnchor,
                Vector2.zero, Vector2.zero, Color.white);
            stageHintFrame.pivot = new Vector2(.5f, 1f);
            stageHintFrame.anchoredPosition = new Vector2(0f, -8f);
            var hintImage = stageHintFrame.GetComponent<Image>();
            hintImage.sprite = Resources.Load<Sprite>("GunArmyArt/UI/StageHint/提示底框");
            hintImage.type = Image.Type.Sliced;
            hintImage.raycastTarget = false;
            stageHintText = CreateText("Stage Hint Text", stageHintFrame, Vector2.zero, Vector2.one,
                new Vector2(64f, 8f), new Vector2(-65f, -8f), string.Empty,
                23, TextAnchor.MiddleCenter, FontStyle.Bold, new Color32(255, 232, 199, 255));
            stageHintText.resizeTextForBestFit = false;
            stageHintText.gameObject.AddComponent<Outline>().effectColor = new Color32(0, 0, 0, 190);
            stageHintFrame.gameObject.SetActive(false);
        }

        private void BuildRewardSidebar(RectTransform parent)
        {
            const string path = "GunArmyArt/UI/NewVersion/RewardSidebar/";
            // Four 96-unit buttons on the approved 720 x 1280 layout, with 12-unit gaps.
            var column = CreateRect("Sidebar Width Layout", parent, Vector2.up, Vector2.one, Vector2.zero, Vector2.zero);
            column.pivot = Vector2.up;
            var fit = column.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fit.aspectRatio = 720f / 1280f;
            const float buttonSize = 96f, step = 108f, height = 3f * step + buttonSize;
            const float left = 4f / UpdatedDesignWidth;
            const float right = (4f + buttonSize) / UpdatedDesignWidth;
            var toggle = CreateButton("Reward Sidebar Toggle", column, new Vector2(left, 1f - 154f / 1280f),
                new Vector2(right, 1f - 74f / 1280f), string.Empty, 1, Color.white);
            var sidebar = CreateRect("Reward Sidebar", column, new Vector2(left, 1f - (166f + height) / 1280f),
                new Vector2(right, 1f - 166f / 1280f), Vector2.zero, Vector2.zero);
            var collapse = Resources.Load<Sprite>(path + "arrow_collapse");
            var expand = Resources.Load<Sprite>(path + "arrow_expand");
            SetMainInterfaceButtonSprite(toggle, collapse);
            toggle.image.preserveAspect = true;
            toggle.onClick.AddListener(() =>
            {
                sidebar.gameObject.SetActive(!sidebar.gameObject.activeSelf);
                SetMainInterfaceButtonSprite(toggle, sidebar.gameObject.activeSelf ? collapse : expand);
                toggle.image.preserveAspect = true;
            });
            AddBadge("HUD Settings", "settings", 0, OpenSettings);
            AddBadge("Subscription Reward", "subscription", 1, () => OpenReward(true));
            AddBadge("Online Reward", "online", 2, () => OpenReward(false));
            AddBadge("Entry Reward", "entry_reward", 3, OpenEntryReward);

            void OpenReward(bool isSubscription)
            {
                // Retry construction if this UI started before the reward art was available.
                if (isSubscription && subscriptionRewardPanel == null) BuildSubscriptionReward(deferredUiRoot);
                if (!isSubscription && onlineRewardPanel == null) BuildOnlineReward(deferredUiRoot);
                var rewardPanel = isSubscription ? subscriptionRewardPanel : onlineRewardPanel;
                if (rewardPanel == null)
                {
                    ShowRewardArtUnavailable(isSubscription ? "订阅奖励" : "在线奖励");
                    return;
                }
                if (!isSubscription) refreshOnlineRewardValues?.Invoke();
                rewardPanel.transform.SetAsLastSibling();
                SetModalActive(rewardPanel, true);
            }

            void AddBadge(string name, string asset, int row, UnityEngine.Events.UnityAction open)
            {
                float top = 1f - row * step / height;
                var button = CreateButton(name, sidebar, new Vector2(0, top - buttonSize / height), new Vector2(1, top),
                    string.Empty, 1, Color.white);
                SetMainInterfaceButtonSprite(button, Resources.Load<Sprite>(path + asset));
                button.GetComponent<Image>().preserveAspect = true;
                button.onClick.AddListener(open);
            }
        }

        private Image AddBattleArt(string name, RectTransform parent, string asset, int x, int y, int width, int height,
            bool preserveAspect = false)
        {
            var rect = CreateImage(name, parent, new Vector2(x / 720f, 1f - (y + height) / 1280f),
                new Vector2((x + width) / 720f, 1f - y / 1280f), Vector2.zero, Vector2.zero, Color.white);
            var image = rect.GetComponent<Image>();
            image.sprite = Resources.Load<Sprite>("GunArmyArt/UI/NewVersion/MainInterface/" + asset);
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            return image;
        }

        private void CreateArtifactSlotImages(RectTransform panel)
        {
            const float centerY = 1f - (ArtifactBaseTop + ArtifactBaseHeight / 2f - DeployedArtifactLift) / 1280f;
            for (var index = 0; index < artifactSlotImages.Length; index++)
            {
                var centerX = (63f + index * 119f) / 720f;
                var slot = CreateImage("Artifact Slot " + (index + 1), panel,
                    new Vector2(centerX - 0.055f, centerY - .05f),
                    new Vector2(centerX + 0.055f, centerY + .05f),
                    Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
                slot.sprite = null;
                slot.preserveAspect = true;
                slot.raycastTarget = false;
                slot.enabled = false;
                artifactSlotImages[index] = slot;
                var hit = CreateButton("HUD Weapon Slot " + (index + 1), panel,
                    new Vector2(centerX - .078f, centerY - .062f),
                    new Vector2(centerX + .078f, centerY + .062f), string.Empty, 1, Color.clear);
                SetTransparentHitArea(hit);
                var segmentIndex = index;
                hit.onClick.AddListener(() => OpenDeployedWeaponInfo(segmentIndex));
            }
        }

        private void LateUpdate()
        {
            if (game != null)
            {
                RefreshArtifactSlots();
                RefreshBossBars();
            }
        }

        private Image BossArt(string key, Transform parent, float x, float y, float right, float top,
            Color32 color, bool circle = false)
        {
            var image = CreateImage(key, parent, new Vector2(x,y), new Vector2(right,top),
                Vector2.zero, Vector2.zero, color).GetComponent<Image>();
            image.raycastTarget = false;
            image.sprite = circle ? GunArmyVisuals.GetCircleSprite() : GunArmyVisuals.GetRoundedRectSprite();
            image.type = circle ? Image.Type.Simple : Image.Type.Sliced;
            if (!circle) image.pixelsPerUnitMultiplier = key == "Violet backing" || key == "Boss Strip" ? 1.75f : 5f;
            image.preserveAspect = circle;
            return image;
        }

        // Square face crops in 199px walk_00 coordinates, retaining identifying headwear.
        // Lantern and umbrella use their full silhouettes.
        private static readonly Rect[] BossPortraitBounds =
        {
            new Rect(68,50,64,64), new Rect(73,17,56,56), new Rect(45,5,109,169),
            new Rect(65,15,70,70), new Rect(71,58,58,58), new Rect(42,57,115,119),
            new Rect(72,58,56,56), new Rect(67,12,66,66), new Rect(68,31,64,64),
            new Rect(68,18,62,62)
        };

        private static void SetBossPortrait(Image image, int kind)
        {
            image.sprite = GunArmyArtifactArt.EnemyFrame(kind,0);
            Rect bounds = (uint)kind < BossPortraitBounds.Length
                ? BossPortraitBounds[kind] : new Rect(0,0,199,199);
            float scale = .88f / Mathf.Max(bounds.width,bounds.height);
            Vector2 center = new Vector2(bounds.center.x,199f - bounds.center.y);
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.one * .5f - center * scale;
            rect.anchorMax = rect.anchorMin + Vector2.one * (199f * scale);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void BuildBossStrip(RectTransform parent)
        {
            var gold = new Color32(240,175,78,255);
            var dark = new Color32(34,20,46,255);
            bossStrip = BossArt("Boss Strip",parent,.05f,1.03f,.95f,2.02f,gold).rectTransform;
            var inside = BossArt("Violet backing",bossStrip,.005f,.035f,.995f,.965f,dark).rectTransform;
            foreach (float x in new[]{.018f,.982f})
            {
                var stud = BossArt("Gold stud",inside,x,.46f,x,.54f,gold,true);
                stud.rectTransform.sizeDelta = new Vector2(6f,0f);
            }
            for (int i=0;i<2;i++)
            {
                var slot = bossSlots[i] = CreateRect("Boss " + i,inside,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
                var ring = BossArt("Portrait ring",slot,.029f,.06f,.245f,.94f,gold,true).rectTransform;
                var face = BossArt("Portrait ground",ring,.045f,.045f,.955f,.955f,new Color32(75,44,83,255),true);
                face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var square = new GameObject("Portrait square",typeof(RectTransform),typeof(AspectRatioFitter));
                square.transform.SetParent(face.transform,false);
                var fit = square.GetComponent<AspectRatioFitter>();
                fit.aspectRatio = 1f;
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                var portrait = bossFaces[i] = CreateImage("Portrait",square.transform,Vector2.zero,
                    Vector2.one,Vector2.zero,Vector2.zero,Color.white).GetComponent<Image>();
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
                bossTitles[i] = CreateText("Boss Name",slot,new Vector2(.27f,.49f),new Vector2(.95f,.98f),
                    Vector2.zero,Vector2.zero,"",25,TextAnchor.MiddleLeft,FontStyle.Bold,HudGoldColor);
                var rim = BossArt("Health rim",slot,.27f,.14f,.95f,.455f,gold).rectTransform;
                var track = BossArt("Health track",rim,.008f,.07f,.992f,.93f,new Color32(46,14,32,255)).rectTransform;
                bossFills[i] = BossArt("Health",track,.01f,.12f,.99f,.88f,new Color32(199,23,57,255));
                BossArt("Gloss",bossFills[i].rectTransform,.04f,.62f,.96f,.88f,new Color32(255,130,120,220));
            }
            bossStrip.gameObject.SetActive(false);
        }

        private void RefreshBossBars()
        {
            var plan = game.CurrentLevelPlan;
            if (!bossStrip || plan.Level <= 0) return;
            bool pair = plan.BossCount == 2 && plan.BossKindAt(1) != plan.BossKindAt(0);
            int groups = pair ? 2 : 1;
            if (bossLevel != plan.Level)
            {
                bossLevel = plan.Level;
                bossStrip.anchorMin = new Vector2(pair ? .05f : .27f,1.03f);
                bossStrip.anchorMax = new Vector2(pair ? .95f : .73f,2.02f);
                for (int i=0;i<groups;i++)
                {
                    bossSlots[i].anchorMin = new Vector2(i*.5f,0);
                    bossSlots[i].anchorMax = new Vector2(pair ? (i+1)*.5f : 1,1);
                    int kind = plan.BossKindAt(i);
                    SetBossPortrait(bossFaces[i],kind);
                    bossTitles[i].text = GunArmyLevelDesign.BossTitle(kind) +
                        (!pair && plan.BossCount > 1 ? " ×" + plan.BossCount : "");
                }
            }
            float left = game.BossEntered ? 0 : 1;
            float right = left;
            foreach (var enemy in GunArmyEnemy.Active)
            {
                if (!enemy || !enemy.IsBoss || !enemy.isActiveAndEnabled || enemy.Health <= 0) continue;
                float fraction = Mathf.Clamp01((float)(enemy.Health / enemy.MaxHealth));
                if (!game.BossEntered) continue;
                if (pair && enemy.SpiritKind == plan.BossKindAt(1)) right += fraction;
                else if (enemy.SpiritKind == plan.BossKindAt(0))
                    left += fraction / (pair ? 1 : plan.BossCount);
            }
            // Keep the roster until the wave changes, even if only escorts remain.
            bossStrip.gameObject.SetActive(true);
            for (int i=0;i<2;i++)
            {
                float health = i == 0 ? left : right;
                bossSlots[i].gameObject.SetActive(i < groups);
                bossFills[i].gameObject.SetActive(health > 0);
                bossFaces[i].color = health > 0 ? Color.white : new Color32(135,135,135,255);
                bossFills[i].rectTransform.anchorMax = new Vector2(.01f + .98f * health,.88f);
            }
        }

        private void RefreshArtifactSlots()
        {
            if (game == null) return;
            for (var index = 0; index < artifactSlotImages.Length; index++)
            {
                var slot = artifactSlotImages[index];
                if (slot == null) continue;
                slot.enabled = false;
                var camera = Camera.main;
                if (camera == null || slot.rectTransform.rect.width <= 0f) continue;
                var screenPoint = RectTransformUtility.WorldToScreenPoint(null,
                    slot.rectTransform.TransformPoint(slot.rectTransform.rect.center));
                var worldPoint = camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y,
                    -camera.transform.position.z));
                game.AlignDeployedWeapon(index, worldPoint);
            }
        }

        private static RectTransform CreateBottomLayout(string name, RectTransform parent)
        {
            var rect = CreateRect(name, parent, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero);
            rect.pivot = new Vector2(.5f, 0f);
            var fit = rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fit.aspectRatio = 720f / 1280f;
            return rect;
        }

        private RectTransform BuildBattlefieldBackground()
        {
            var root = new GameObject("Battlefield Background Canvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 20f;
            canvas.sortingOrder = -100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720f, 1400f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            // Align the map bottom to the safe-area bottom. The viewport samples only the visible rows.
            var map = CreateRect("Battlefield Map", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            map.gameObject.AddComponent<RawImage>().color = Color.white;
            map.gameObject.AddComponent<GunArmyBackgroundBleed>().Initialize(GunArmyArt.Update20261105MainInterface);
            var safe = CreateRect("Background Safe Area", root.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<GunArmySafeArea>();
            game.SetLegacyFloorVisible(false);
            return CreateBottomLayout("Battlefield Artwork", safe);
        }

        private void BuildMiniMap(RectTransform panel)
        {
            var miniMap = CreateImage("Mini Map", panel, new Vector2(0.785f, 0.59f), new Vector2(0.975f, 0.735f),
                Vector2.zero, Vector2.zero, new Color(0.02f, 0.07f, 0.1f, 0.9f));
            miniMapRoot = miniMap.gameObject;
            CreateText("Mini Map Title", miniMap, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.98f),
                Vector2.zero, Vector2.zero, "8人基地地图", 20, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color(0.65f, 0.9f, 1f));
            var mapArea = CreateImage("Mini Map Area", miniMap, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.83f),
                Vector2.zero, Vector2.zero, new Color(0.015f, 0.035f, 0.055f, 0.96f));

            miniMapBaseMarkers[0] = CreateMiniMapMarker("Mini Map Home Base", mapArea,
                BaseMapAnchor(GunArmyGame.BasePositionValue),
                new Color(1f, 0.72f, 0.12f), 14f);
            var visitorCount = Mathf.Min(game.VisitorBases.Count, miniMapBaseMarkers.Length - 1);
            for (var index = 0; index < visitorCount; index++)
            {
                var visitor = game.VisitorBases[index].Data;
                miniMapBaseMarkers[index + 1] = CreateMiniMapMarker($"Mini Map Visitor {index + 1}", mapArea,
                    BaseMapAnchor(visitor.Position), new Color(0.2f, 0.76f, 0.95f), 11f);
            }

            miniMapPlayerMarker = CreateImage("Mini Map Player", mapArea, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-7f, -7f), new Vector2(7f, 7f),
                new Color(1f, 0.25f, 0.55f, 1f));

            visitorDirectoryButton = CreateButton("Open Visitor Directory", panel, new Vector2(0.785f, 0.535f),
                new Vector2(0.975f, 0.58f), "基地列表", 22, new Color(0.12f, 0.38f, 0.52f, 0.96f));
            visitorDirectoryButton.onClick.AddListener(OpenVisitorDirectory);
            returnHomeButton = CreateButton("Return Home Base", panel, new Vector2(0.785f, 0.485f),
                new Vector2(0.975f, 0.53f), "返回自己基地", 20, new Color(0.48f, 0.31f, 0.1f, 0.96f));
            returnHomeButton.onClick.AddListener(ReturnHomeBase);
            socialButton = CreateButton("Open Social Panel", panel, new Vector2(0.785f, 0.435f),
                new Vector2(0.975f, 0.48f), "好友列表", 20, new Color(0.15f, 0.46f, 0.36f, 0.96f));
            socialButton.onClick.AddListener(OpenSocialPanel);
            navigationText = CreateText("Navigation Direction", panel, new Vector2(0.25f, 0.555f),
                new Vector2(0.75f, 0.605f), Vector2.zero, Vector2.zero, string.Empty, 27,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color(0.38f, 0.92f, 1f));
            navigationText.gameObject.SetActive(false);
        }

        private Image CreateMiniMapMarker(string name, RectTransform parent, Vector2 anchor, Color color, float size)
        {
            return CreateImage(name, parent, anchor, anchor, new Vector2(-size, -size), new Vector2(size, size), color)
                .GetComponent<Image>();
        }

        private static Vector2 BaseMapAnchor(Vector2 worldPosition)
        {
            return new Vector2(
                Mathf.InverseLerp(-GunArmyGame.WorldHalfWidth, GunArmyGame.WorldHalfWidth, worldPosition.x),
                Mathf.InverseLerp(-GunArmyGame.WorldHalfHeight, GunArmyGame.WorldHalfHeight, worldPosition.y));
        }

        private void BuildVisitorDirectory(RectTransform parent)
        {
            visitorDirectoryPanel = CreateImage("Visitor Directory Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.01f, 0.025f, 0.045f, 0.975f)).gameObject;
            var panel = (RectTransform)visitorDirectoryPanel.transform;
            var backdropClose = CreateButton("Close Visitor Directory Blank", panel,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(CloseVisitorDirectory);
            var card = CreateImage("Visitor Directory Card", panel, new Vector2(0.07f, 0.12f), new Vector2(0.93f, 0.88f),
                Vector2.zero, Vector2.zero, new Color(0.055f, 0.09f, 0.13f, 1f));
            CreateText("Visitor Directory Title", card, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.97f),
                Vector2.zero, Vector2.zero, "访客基地列表", 44, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            CreateText("Visitor Directory Hint", card, new Vector2(0.06f, 0.81f), new Vector2(0.94f, 0.87f),
                Vector2.zero, Vector2.zero, "选择导航后需要步行前往，不能传送或协助战斗", 23,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Color(0.55f, 0.82f, 1f));

            var visitorCount = Mathf.Min(game.VisitorBases.Count, visitorDirectoryButtons.Length);
            for (var index = 0; index < visitorCount; index++)
            {
                var top = 0.79f - index * 0.095f;
                var row = CreateImage($"Visitor Directory Row {index + 1}", card, new Vector2(0.05f, top - 0.075f),
                    new Vector2(0.95f, top), Vector2.zero, Vector2.zero, new Color(0.085f, 0.14f, 0.19f, 0.98f));
                visitorDirectoryRows[index] = row.gameObject;
                visitorDirectoryTexts[index] = CreateText($"Visitor Directory Text {index + 1}", row,
                    new Vector2(0.03f, 0.08f), new Vector2(0.71f, 0.92f), Vector2.zero, Vector2.zero,
                    string.Empty, 24, TextAnchor.MiddleLeft, FontStyle.Bold, Color.white);
                var capturedIndex = index;
                visitorDirectoryButtons[index] = CreateButton($"Navigate Visitor {index + 1}", row,
                    new Vector2(0.73f, 0.14f), new Vector2(0.97f, 0.86f), "导航", 23,
                    new Color(0.12f, 0.48f, 0.6f, 1f));
                visitorDirectoryButtons[index].onClick.AddListener(() => SelectVisitorNavigation(capturedIndex));
            }

            var returnButton = CreateButton("Directory Return Home", card, new Vector2(0.08f, 0.035f),
                new Vector2(0.47f, 0.105f), "返回自己基地", 25, new Color(0.5f, 0.31f, 0.09f, 1f));
            returnButton.onClick.AddListener(ReturnHomeBase);
            var closeButton = CreateButton("Close Visitor Directory", card, new Vector2(0.53f, 0.035f),
                new Vector2(0.92f, 0.105f), "关闭列表", 25, AccentColor);
            closeButton.onClick.AddListener(CloseVisitorDirectory);
            SetModalActive(visitorDirectoryPanel, false);
        }

        private void OpenVisitorDirectory()
        {
            game.RefreshPauseState();
            RefreshVisitorDirectory();
            SetModalActive(visitorDirectoryPanel, true);
            game.Feedback.Play(GunArmySound.Click);
        }

        private void CloseVisitorDirectory()
        {
            SetModalActive(visitorDirectoryPanel, false);
            game.RefreshPauseState();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void RefreshVisitorDirectory()
        {
            var visitorCount = Mathf.Min(game.VisitorBases.Count, visitorDirectoryTexts.Length);
            for (var index = 0; index < visitorDirectoryRows.Length; index++)
            {
                var visible = index < visitorCount;
                visitorDirectoryRows[index].SetActive(visible);
                if (!visible) continue;
                var visitor = game.VisitorBases[index].Data;
                visitorDirectoryTexts[index].text =
                    $"{visitor.PlayerName}  ·  第{visitor.Wave}波  ·  秒伤 {GunArmyProgression.FormatDps(visitor.TotalDps)}" +
                    (game.IsFriend(visitor.PlayerId) ? "  ·  好友" : string.Empty);
                visitorDirectoryButtons[index].GetComponentInChildren<Text>().text =
                    ReferenceEquals(navigationTarget, visitor) ? "导航中" : "导航";
            }
        }

        public void RefreshNetworkWorld()
        {
            if (navigationTarget != null)
            {
                GunArmyVisitorBaseData replacement = null;
                for (var index = 0; index < game.VisitorBases.Count; index++)
                {
                    if (game.VisitorBases[index].Data.PlayerId == navigationTarget.PlayerId)
                    {
                        replacement = game.VisitorBases[index].Data;
                        break;
                    }
                }
                navigationTarget = replacement;
            }
            RefreshMiniMapMarkers();
            if (visitorDirectoryPanel.activeSelf) RefreshVisitorDirectory();
            RefreshSocialPanelIfOpen();
        }

        private void RefreshMiniMapMarkers()
        {
            if (miniMapBaseMarkers[0] == null) return;
            var homeAnchor = BaseMapAnchor(game.BasePosition);
            miniMapBaseMarkers[0].rectTransform.anchorMin = homeAnchor;
            miniMapBaseMarkers[0].rectTransform.anchorMax = homeAnchor;
            miniMapBaseMarkers[0].gameObject.SetActive(true);
            var visitorCount = Mathf.Min(game.VisitorBases.Count, miniMapBaseMarkers.Length - 1);
            for (var markerIndex = 1; markerIndex < miniMapBaseMarkers.Length; markerIndex++)
            {
                var marker = miniMapBaseMarkers[markerIndex];
                if (marker == null) continue;
                var visible = markerIndex <= visitorCount;
                marker.gameObject.SetActive(visible);
                if (!visible) continue;
                var anchor = BaseMapAnchor(game.VisitorBases[markerIndex - 1].Data.Position);
                marker.rectTransform.anchorMin = anchor;
                marker.rectTransform.anchorMax = anchor;
            }
        }

        private void SelectVisitorNavigation(int visitorIndex)
        {
            if (visitorIndex < 0 || visitorIndex >= game.VisitorBases.Count)
            {
                return;
            }

            navigationTarget = game.VisitorBases[visitorIndex].Data;
            SetModalActive(visitorDirectoryPanel, false);
            game.RefreshPauseState();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void ReturnHomeBase()
        {
            if (game.ReturnPlayerToBase())
            {
                navigationTarget = null;
                SetModalActive(visitorDirectoryPanel, false);
                game.RefreshPauseState();
            }
        }

        private void OpenHomeChest()
        {
            if (game.TryOpenBaseChest())
            {
                game.Feedback.Play(GunArmySound.Click);
            }
        }

        private void BuildVisitorProfile(RectTransform parent)
        {
            visitorProfilePanel = CreateImage("Visitor Profile Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.01f, 0.025f, 0.045f, 0.975f)).gameObject;
            var panel = (RectTransform)visitorProfilePanel.transform;
            var backdropClose = CreateButton("Close Visitor Profile Blank", panel,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(CloseVisitorProfile);
            var card = CreateImage("Visitor Profile Card", panel, new Vector2(0.08f, 0.27f), new Vector2(0.92f, 0.77f),
                Vector2.zero, Vector2.zero, new Color(0.065f, 0.105f, 0.15f, 1f));
            CreateText("Visitor Profile Title", card, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.94f),
                Vector2.zero, Vector2.zero, "玩家基地资料", 48, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            visitorProfilePortrait = CreateImage("Visitor Profile Portrait", card, new Vector2(0.08f, 0.42f),
                new Vector2(0.34f, 0.76f), Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            visitorProfilePortrait.preserveAspect = true;
            visitorProfilePortrait.raycastTarget = false;
            visitorProfileText = CreateText("Visitor Profile Detail", card, new Vector2(0.34f, 0.31f),
                new Vector2(0.92f, 0.76f), Vector2.zero, Vector2.zero, string.Empty, 32,
                TextAnchor.MiddleLeft, FontStyle.Normal, Color.white);
            visitorAddFriendButton = CreateButton("Add Visitor Friend", card, new Vector2(0.34f, 0.08f),
                new Vector2(0.66f, 0.25f), string.Empty, 27, new Color(0.15f, 0.48f, 0.34f, 1f));
            visitorAddFriendText = visitorAddFriendButton.GetComponentInChildren<Text>();
            visitorAddFriendButton.onClick.AddListener(PerformSelectedVisitorFriendAction);
            var closeButton = CreateButton("Close Visitor Profile", card, new Vector2(0.8f, 0.82f),
                new Vector2(0.96f, 0.94f), "关闭", 23, AccentColor);
            closeButton.onClick.AddListener(CloseVisitorProfile);
            SetModalActive(visitorProfilePanel, false);
        }

        private void OpenVisitorProfile()
        {
            selectedVisitorBase = game.NearestVisitorBase;
            if (selectedVisitorBase == null)
            {
                return;
            }

            game.RefreshPauseState();
            RefreshVisitorProfile();
            SetModalActive(visitorProfilePanel, true);
            game.Feedback.Play(GunArmySound.Click);
        }

        private void RefreshVisitorProfile()
        {
            if (selectedVisitorBase == null)
            {
                return;
            }

            visitorProfileText.text =
                $"玩家：{selectedVisitorBase.PlayerName}\n" +
                $"最高波次：{selectedVisitorBase.Wave}\n" +
                $"总秒伤：{GunArmyProgression.FormatDps(selectedVisitorBase.TotalDps)}\n" +
                $"展示炮塔：{selectedVisitorBase.DisplayTurretCount}/{GunArmyGame.TurretSlotCount}\n\n" +
                "其他玩家基地仅供参观，不能协助战斗或操作炮塔。";
            visitorProfilePortrait.sprite = GunArmyArt.GetHero(selectedVisitorBase.Character);
            var isFriend = game.IsFriend(selectedVisitorBase.PlayerId);
            if (isFriend) sentFriendRequestPlayerIds.Remove(selectedVisitorBase.PlayerId);
            var requestSent = sentFriendRequestPlayerIds.Contains(selectedVisitorBase.PlayerId);
            var online = game.NetworkClient != null && game.NetworkClient.State == GunArmyNetworkState.Joined;
            visitorAddFriendButton.interactable = online && (isFriend || !requestSent);
            visitorAddFriendText.text = isFriend ? "删除好友" : requestSent ? "申请已发送" : online ? "申请好友" : "尚未连接";
        }

        private void PerformSelectedVisitorFriendAction()
        {
            if (selectedVisitorBase == null) return;
            if (game.IsFriend(selectedVisitorBase.PlayerId))
            {
                OpenFriendRemovalConfirmation(selectedVisitorBase.PlayerId, selectedVisitorBase.PlayerName);
            }
            else
            {
                if (game.AddFriend(selectedVisitorBase.PlayerId))
                    sentFriendRequestPlayerIds.Add(selectedVisitorBase.PlayerId);
                RefreshVisitorProfile();
            }
        }

        private void CloseVisitorProfile()
        {
            SetModalActive(visitorProfilePanel, false);
            selectedVisitorBase = null;
            game.RefreshPauseState();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void BuildSocialPanel(RectTransform parent)
        {
            socialPanel = CreateImage("Social Panel", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.025f, 0.045f, 0.985f)).gameObject;
            var backdropClose = CreateButton("Close Social Panel Blank", (RectTransform)socialPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(CloseSocialPanel);
            var panel = CreateDesignArea("Social Design Area", socialPanel.transform);
            var card = CreateImage("Social Card", panel, new Vector2(0.045f, 0.055f), new Vector2(0.955f, 0.945f),
                Vector2.zero, Vector2.zero, new Color(0.055f, 0.09f, 0.13f, 1f));

            CreateText("Social Title", card, new Vector2(0.22f, 0.91f), new Vector2(0.78f, 0.98f),
                Vector2.zero, Vector2.zero, "好友列表", 42, TextAnchor.MiddleLeft, FontStyle.Bold, Color.white);
            var closeButton = CreateButton("Close Social Panel", card, new Vector2(0.04f, 0.915f),
                new Vector2(0.2f, 0.975f), "关闭", 24, AccentColor);
            closeButton.onClick.AddListener(CloseSocialPanel);

            socialStatusText = CreateText("Social Connection Status", card, new Vector2(0.05f, 0.845f),
                new Vector2(0.95f, 0.91f), Vector2.zero, Vector2.zero, string.Empty, 23,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Color(0.45f, 0.9f, 1f));
            socialPlayersText = CreateText("Social Room Players", card, new Vector2(0.05f, 0.61f),
                new Vector2(0.48f, 0.84f), Vector2.zero, Vector2.zero, string.Empty, 23,
                TextAnchor.UpperLeft, FontStyle.Normal, Color.white);
            socialFriendsText = CreateText("Social Friends", card, new Vector2(0.52f, 0.61f),
                new Vector2(0.95f, 0.84f), Vector2.zero, Vector2.zero, string.Empty, 23,
                TextAnchor.UpperLeft, FontStyle.Normal, Color.white);

            socialTargetText = CreateText("Social Selected Player", card, new Vector2(0.05f, 0.54f),
                new Vector2(0.7f, 0.605f), Vector2.zero, Vector2.zero, string.Empty, 24,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Color(1f, 0.82f, 0.25f));
            var nextTargetButton = CreateButton("Social Next Player", card, new Vector2(0.72f, 0.545f),
                new Vector2(0.95f, 0.6f), "切换玩家", 22, ButtonColor);
            nextTargetButton.onClick.AddListener(SelectNextSocialPlayer);

            socialAddFriendButton = CreateButton("Social Add Friend", card, new Vector2(0.05f, 0.475f),
                new Vector2(0.34f, 0.53f), "申请好友", 19, new Color(0.15f, 0.48f, 0.34f, 1f));
            socialAddFriendText = socialAddFriendButton.GetComponentInChildren<Text>();
            socialAddFriendButton.gameObject.SetActive(false);
            socialRemoveFriendButton = CreateButton("Social Remove Friend", card, new Vector2(0.36f, 0.475f),
                new Vector2(0.65f, 0.53f), "删除好友", 19, new Color(0.5f, 0.16f, 0.17f, 1f));
            socialRemoveFriendButton.onClick.AddListener(RemoveSelectedSocialFriend);
            socialRemoveFriendButton.gameObject.SetActive(false);

            SetModalActive(socialPanel, false);
        }

        private void BuildFriendRequestPanel(RectTransform parent)
        {
            friendRequestPanel = CreateImage("Friend Request Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.005f, 0.015f, 0.025f, 0.985f)).gameObject;
            var backdropClose = CreateButton("Close Friend Request Blank", (RectTransform)friendRequestPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(DismissFriendRequest);
            var panel = CreateDesignArea("Friend Request Design Area", friendRequestPanel.transform);
            var card = CreateImage("Friend Request Card", panel, new Vector2(0.1f, 0.36f), new Vector2(0.9f, 0.64f),
                Vector2.zero, Vector2.zero, new Color(0.06f, 0.11f, 0.16f, 1f));
            CreateText("Friend Request Title", card, new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.91f),
                Vector2.zero, Vector2.zero, "好友申请", 45, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color(1f, 0.8f, 0.24f));
            friendRequestText = CreateText("Friend Request Text", card, new Vector2(0.08f, 0.36f),
                new Vector2(0.92f, 0.68f), Vector2.zero, Vector2.zero, string.Empty, 31,
                TextAnchor.MiddleCenter, FontStyle.Normal, Color.white);
            friendRequestAcceptButton = CreateButton("Accept Friend Request", card, new Vector2(0.08f, 0.08f),
                new Vector2(0.48f, 0.3f), "同意", 29, new Color(0.15f, 0.5f, 0.34f, 1f));
            friendRequestAcceptButton.onClick.AddListener(() => RespondToFirstFriendRequest(true));
            friendRequestRejectButton = CreateButton("Reject Friend Request", card, new Vector2(0.52f, 0.08f),
                new Vector2(0.92f, 0.3f), "拒绝", 29, new Color(0.48f, 0.19f, 0.19f, 1f));
            friendRequestRejectButton.onClick.AddListener(() => RespondToFirstFriendRequest(false));
            SetModalActive(friendRequestPanel, false);
        }

        private void BuildFriendRemovalPanel(RectTransform parent)
        {
            friendRemovalPanel = CreateImage("Friend Removal Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.005f, 0.015f, 0.025f, 0.985f)).gameObject;
            var backdropClose = CreateButton("Close Friend Removal Blank", (RectTransform)friendRemovalPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(CloseFriendRemovalConfirmation);
            var panel = CreateDesignArea("Friend Removal Design Area", friendRemovalPanel.transform);
            var card = CreateImage("Friend Removal Card", panel, new Vector2(0.1f, 0.36f), new Vector2(0.9f, 0.64f),
                Vector2.zero, Vector2.zero, new Color(0.06f, 0.11f, 0.16f, 1f));
            CreateText("Friend Removal Title", card, new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.91f),
                Vector2.zero, Vector2.zero, "删除好友", 45, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color(1f, 0.55f, 0.35f));
            friendRemovalText = CreateText("Friend Removal Text", card, new Vector2(0.08f, 0.36f),
                new Vector2(0.92f, 0.68f), Vector2.zero, Vector2.zero, string.Empty, 30,
                TextAnchor.MiddleCenter, FontStyle.Normal, Color.white);
            friendRemovalConfirmButton = CreateButton("Confirm Friend Removal", card, new Vector2(0.08f, 0.08f),
                new Vector2(0.48f, 0.3f), "确认删除", 29, new Color(0.5f, 0.16f, 0.17f, 1f));
            friendRemovalConfirmButton.onClick.AddListener(ConfirmFriendRemoval);
            friendRemovalCancelButton = CreateButton("Cancel Friend Removal", card, new Vector2(0.52f, 0.08f),
                new Vector2(0.92f, 0.3f), "取消", 29, ButtonColor);
            friendRemovalCancelButton.onClick.AddListener(CloseFriendRemovalConfirmation);
            SetModalActive(friendRemovalPanel, false);
        }

        private void BuildRoomInvitePanel(RectTransform parent)
        {
            roomInvitePanel = CreateImage("Room Invite Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.005f, 0.015f, 0.025f, 0.985f)).gameObject;
            var backdropClose = CreateButton("Close Room Invite Blank", (RectTransform)roomInvitePanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(DismissRoomInvite);
            var panel = CreateDesignArea("Room Invite Design Area", roomInvitePanel.transform);
            var card = CreateImage("Room Invite Card", panel, new Vector2(0.1f, 0.34f), new Vector2(0.9f, 0.66f),
                Vector2.zero, Vector2.zero, new Color(0.06f, 0.11f, 0.16f, 1f));
            CreateText("Room Invite Title", card, new Vector2(0.08f, 0.69f), new Vector2(0.92f, 0.92f),
                Vector2.zero, Vector2.zero, "好友房间邀请", 45, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color(1f, 0.8f, 0.24f));
            roomInviteText = CreateText("Room Invite Text", card, new Vector2(0.08f, 0.36f),
                new Vector2(0.92f, 0.69f), Vector2.zero, Vector2.zero, string.Empty, 30,
                TextAnchor.MiddleCenter, FontStyle.Normal, Color.white);
            var acceptButton = CreateButton("Accept Room Invite", card, new Vector2(0.08f, 0.08f),
                new Vector2(0.48f, 0.3f), "接受并加入", 29, new Color(0.15f, 0.5f, 0.34f, 1f));
            acceptButton.onClick.AddListener(() => RespondToRoomInvite(true));
            var rejectButton = CreateButton("Reject Room Invite", card, new Vector2(0.52f, 0.08f),
                new Vector2(0.92f, 0.3f), "拒绝", 29, new Color(0.48f, 0.19f, 0.19f, 1f));
            rejectButton.onClick.AddListener(() => RespondToRoomInvite(false));
            SetModalActive(roomInvitePanel, false);
        }

        private void OpenSocialPanel()
        {
            EnsureSocialBuilt();
            game.RefreshPauseState();
            SetModalActive(socialPanel, true);
            socialPanel.transform.SetAsLastSibling();
            RefreshSocialPanel();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void CloseSocialPanel()
        {
            SetModalActive(socialPanel, false);
            game.RefreshPauseState();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void RefreshSocialPanelIfOpen()
        {
            if (socialPanel != null && socialPanel.activeSelf) RefreshSocialPanel();
        }

        private void OnSocialChanged()
        {
            RefreshSocialPanelIfOpen();
            if (visitorProfilePanel != null && visitorProfilePanel.activeSelf) RefreshVisitorProfile();
            RefreshFriendRequestPanel();
        }

        private void RefreshFriendRequestPanel()
        {
            var requests = game.NetworkClient?.FriendRequests;
            if (requests == null || requests.Count == 0)
            {
                respondingFriendRequestPlayerId = string.Empty;
                if (friendRequestPanel != null && friendRequestPanel.activeSelf)
                {
                    SetModalActive(friendRequestPanel, false);
                    game.RefreshPauseState();
                }
                return;
            }

            if (friendRequestPanel == null) BuildFriendRequestPanel(deferredUiRoot);

            var request = requests[0];
            if (!string.IsNullOrEmpty(respondingFriendRequestPlayerId) &&
                respondingFriendRequestPlayerId != request.playerId)
                respondingFriendRequestPlayerId = string.Empty;
            var responding = respondingFriendRequestPlayerId == request.playerId;
            friendRequestText.text = responding
                ? $"正在处理 {request.displayName} 的好友申请……"
                : $"{request.displayName} 请求添加你为好友";
            friendRequestAcceptButton.interactable = !responding;
            friendRequestRejectButton.interactable = !responding;
            game.RefreshPauseState();
            SetModalActive(friendRequestPanel, true);
            friendRequestPanel.transform.SetAsLastSibling();
        }

        private void RefreshSocialPanel()
        {
            var network = game.NetworkClient;
            if (network == null)
            {
                socialStatusText.text = "联网客户端不可用";
                SetSocialControls(false);
                return;
            }

            var connectionIdentity = $"{network.ServerHost}:{network.ServerPort} · {network.DisplayName} ({network.PlayerId})";
            socialStatusText.text = network.State == GunArmyNetworkState.Joined
                ? $"已连接 · 个人战场在线\n{connectionIdentity}"
                : $"连接状态：{network.State} · 正在自动重连\n{connectionIdentity}";
            socialPlayersText.text = "个人战场\n每位玩家独立战斗";

            var friendLines = "好友\n";
            for (var index = 0; index < network.Friends.Count; index++)
            {
                var friend = network.Friends[index];
                friendLines += $"{friend.displayName} · {(friend.online ? "在线" : "离线")}\n";
            }
            if (network.Friends.Count == 0) friendLines += "暂无好友\n";
            if (network.FriendRequests.Count > 0)
            {
                friendLines += $"\n待处理申请：{network.FriendRequests.Count}\n";
                for (var index = 0; index < network.FriendRequests.Count; index++)
                    friendLines += network.FriendRequests[index].displayName + "\n";
            }
            socialFriendsText.text = friendLines;

            var targets = BuildSocialTargets();
            if (targets.Count > 0 && FindSocialTarget(targets, selectedSocialPlayerId) == null)
                selectedSocialPlayerId = targets[0].playerId;
            var selected = FindSocialTarget(targets, selectedSocialPlayerId);
            socialTargetText.text = selected == null ? "当前没有可选择的玩家" : $"当前玩家：{selected.displayName}";
            var joined = network.State == GunArmyNetworkState.Joined;
            SetSocialControls(joined);
            var selectedIsFriend = selected != null && network.IsFriend(selected.playerId);
            socialRemoveFriendButton.gameObject.SetActive(selectedIsFriend);
            socialRemoveFriendButton.interactable = joined && selectedIsFriend;
            if (selectedIsFriend) sentFriendRequestPlayerIds.Remove(selected.playerId);
            if (!joined || selected == null)
            {
                socialAddFriendButton.interactable = false;
                socialAddFriendText.text = "申请好友";
            }
            else
            {
                socialAddFriendButton.interactable = false;
                socialAddFriendText.text = "申请好友";
            }
        }

        private void SetSocialControls(bool enabled)
        {
            socialAddFriendButton.interactable = enabled;
            socialRemoveFriendButton.interactable = enabled;
        }

        private List<GunArmySocialPlayer> BuildSocialTargets()
        {
            var targets = new List<GunArmySocialPlayer>();
            var network = game.NetworkClient;
            if (network == null) return targets;
            for (var index = 0; index < network.Friends.Count; index++)
            {
                var friend = network.Friends[index];
                if (FindSocialTarget(targets, friend.playerId) == null) targets.Add(friend);
            }
            return targets;
        }

        private static GunArmySocialPlayer FindSocialTarget(List<GunArmySocialPlayer> targets, string playerId)
        {
            for (var index = 0; index < targets.Count; index++)
                if (targets[index].playerId == playerId) return targets[index];
            return null;
        }

        private void SelectNextSocialPlayer()
        {
            var targets = BuildSocialTargets();
            if (targets.Count == 0) return;
            var currentIndex = -1;
            for (var index = 0; index < targets.Count; index++)
                if (targets[index].playerId == selectedSocialPlayerId) currentIndex = index;
            selectedSocialPlayerId = targets[(currentIndex + 1) % targets.Count].playerId;
            RefreshSocialPanel();
        }

        private void RemoveSelectedSocialFriend()
        {
            if (string.IsNullOrEmpty(selectedSocialPlayerId) || game.NetworkClient == null ||
                !game.NetworkClient.IsFriend(selectedSocialPlayerId)) return;
            var selected = FindSocialTarget(BuildSocialTargets(), selectedSocialPlayerId);
            OpenFriendRemovalConfirmation(selectedSocialPlayerId,
                selected == null ? selectedSocialPlayerId : selected.displayName);
        }

        private void OpenFriendRemovalConfirmation(string playerId, string displayName)
        {
            if (string.IsNullOrEmpty(playerId) || game.NetworkClient == null ||
                !game.NetworkClient.IsFriend(playerId)) return;
            EnsureFriendRemovalBuilt();
            friendRemovalPlayerId = playerId;
            friendRemovalDisplayName = string.IsNullOrEmpty(displayName) ? playerId : displayName;
            friendRemovalText.text = $"确定删除好友 {friendRemovalDisplayName} 吗？";
            friendRemovalConfirmButton.interactable = true;
            friendRemovalCancelButton.interactable = true;
            game.RefreshPauseState();
            SetModalActive(friendRemovalPanel, true);
            friendRemovalPanel.transform.SetAsLastSibling();
        }

        private void ConfirmFriendRemoval()
        {
            if (string.IsNullOrEmpty(friendRemovalPlayerId) || game.NetworkClient == null) return;
            if (!game.NetworkClient.RemoveFriend(friendRemovalPlayerId)) return;
            sentFriendRequestPlayerIds.Remove(friendRemovalPlayerId);
            CloseFriendRemovalConfirmation();
        }

        private void CloseFriendRemovalConfirmation()
        {
            if (friendRemovalPanel == null || !friendRemovalPanel.activeSelf) return;
            SetModalActive(friendRemovalPanel, false);
            friendRemovalPlayerId = string.Empty;
            friendRemovalDisplayName = string.Empty;
            game.RefreshPauseState();
            RefreshSocialPanelIfOpen();
            if (visitorProfilePanel != null && visitorProfilePanel.activeSelf) RefreshVisitorProfile();
        }

        private void DismissFriendRequest()
        {
            if (friendRequestPanel == null || !friendRequestPanel.activeSelf) return;
            SetModalActive(friendRequestPanel, false);
            game.RefreshPauseState();
        }

        private bool IsCurrentRoomPlayer(string playerId)
        {
            var players = game.NetworkClient?.RoomPlayers;
            if (players == null) return false;
            for (var index = 0; index < players.Count; index++)
                if (players[index].playerId == playerId) return true;
            return false;
        }

        private void OnRoomInviteChanged()
        {
            var invite = game.NetworkClient?.PendingRoomInvite;
            if (invite != null)
            {
                roomInviteText.text = $"{invite.inviterDisplayName} 邀请你加入\n{invite.roomId}\n\n" +
                    "加入后自动分配空闲基地，个人进度保持不变。";
                game.RefreshPauseState();
                SetModalActive(roomInvitePanel, true);
                roomInvitePanel.transform.SetAsLastSibling();
            }
            else if (roomInvitePanel.activeSelf)
            {
                SetModalActive(roomInvitePanel, false);
                game.RefreshPauseState();
            }
            RefreshSocialPanelIfOpen();
        }

        private void DismissRoomInvite()
        {
            if (roomInvitePanel == null || !roomInvitePanel.activeSelf) return;
            SetModalActive(roomInvitePanel, false);
            game.RefreshPauseState();
            RefreshSocialPanelIfOpen();
        }

        private void RespondToRoomInvite(bool accepted)
        {
            game.NetworkClient?.RespondToRoomInvite(accepted);
        }

        private void RespondToFirstFriendRequest(bool accepted)
        {
            var requests = game.NetworkClient?.FriendRequests;
            if (requests == null || requests.Count == 0) return;
            var request = requests[0];
            if (game.NetworkClient.RespondToFriendRequest(request.playerId, accepted))
            {
                respondingFriendRequestPlayerId = request.playerId;
                friendRequestText.text = accepted
                    ? $"正在同意 {request.displayName} 的好友申请……"
                    : $"正在拒绝 {request.displayName} 的好友申请……";
                friendRequestAcceptButton.interactable = false;
                friendRequestRejectButton.interactable = false;
            }
        }

        private void BuildChest(RectTransform parent)
        {
            chestPanel = CreateImage("Chest Panel", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.015f, 0.018f, 0.015f, 0.78f)).gameObject;
            var backdropCloseButton = CreateButton("Chest Backdrop Close", (RectTransform)chestPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropCloseButton.onClick.AddListener(game.CloseChest);
            var design = CreateDesignArea("Chest Design Area", chestPanel.transform);
            var frame = CreateRect("Chest Reference Frame", design, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = UpdatedDesignWidth / UpdatedDesignHeight;
            chestContent = CreateRect("Chest Centered Content", frame, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            var panel = chestContent;
            SetChestContentPosition();
            chestReveal = chestPanel.AddComponent<GunArmyUIReveal>();

            const string art = "GunArmyArt/开袋1130/";

            Sprite LoadChestSprite(string name)
            {
                string path = art + name;
                var sprite = Resources.Load<Sprite>(path);

#if UNITY_EDITOR
                if (sprite == null)
                {
                    sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                        "Assets/GunArmy/Resources/" + path + ".png");
                }
#endif

                if (sprite == null)
                {
                    Debug.LogError("Chest sprite missing: " + path);
                }

                return sprite;
            }
            var cardArt = CreateOpenBagImage("Chest Card Panel", panel, 30f, 100f, 660f, 745f,
                LoadChestSprite("底框"));
            chestCardFrame = cardArt.GetComponent<Image>();
            chestCardFrame.preserveAspect = true;
            chestCardFrame.raycastTarget = true;
            chestNameText = CreateUpdatedText("Chest Weapon Name", panel, 263f, 329f, 172f, 32f,
                string.Empty, 26, TextAnchor.MiddleCenter, Color.white);
            var chestNameOutline = chestNameText.gameObject.AddComponent<Outline>();
            chestNameOutline.effectColor = new Color32(52, 34, 22, 220);
            chestNameOutline.effectDistance = new Vector2(1.2f, -1.2f);
            chestLevelText = CreateUpdatedText("Chest Level", panel, 117f, 277f, 34f, 25f,
                string.Empty, 20, TextAnchor.MiddleCenter, ChestInkColor);
            chestQualityText = CreateUpdatedText("Chest Quality", panel, 168f, 333f, 84f, 24f,
                string.Empty, 18, TextAnchor.MiddleCenter, Color.white);
            var experienceTrack = CreateOpenBagImage("Chest Experience Track", panel, 162f, 279f, 425f, 17f, null);
            experienceTrack.GetComponent<Image>().enabled = false;
            chestExperienceFill = CreateImage("Chest Experience Fill", experienceTrack, Vector2.zero, Vector2.up,
                Vector2.zero, Vector2.zero, new Color32(170, 111, 50, 255));
            chestExperienceFill.GetComponent<Image>().raycastTarget = false;
            chestExperienceText = CreateText("Chest Experience", experienceTrack, Vector2.zero, Vector2.one,
                new Vector2(0f, -5f), new Vector2(0f, 5f), string.Empty, 20,
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            var experienceOutline = chestExperienceText.gameObject.AddComponent<Outline>();
            experienceOutline.effectColor = ChestInkColor;

            // Chest text clarity
            chestNameText.fontStyle = FontStyle.Normal;
            chestNameText.fontSize = 28;
            chestNameText.resizeTextMinSize = 20;
            chestNameText.resizeTextMaxSize = 28;

            chestNameOutline.effectColor = new Color32(45, 25, 12, 255);
            chestNameOutline.effectDistance = new Vector2(0.7f, -0.7f);

            chestQualityText.fontStyle = FontStyle.Normal;
            chestQualityText.fontSize = 20;
            chestQualityText.resizeTextMinSize = 16;
            chestQualityText.resizeTextMaxSize = 20;

            chestExperienceText.fontStyle = FontStyle.Normal;
            chestExperienceText.fontSize = 22;
            chestExperienceText.resizeTextMinSize = 18;
            chestExperienceText.resizeTextMaxSize = 22;

            experienceOutline.effectDistance = new Vector2(0.6f, -0.6f);
            var star = LoadChestSprite("星-50x50");
            for (var i = 0; i < chestStars.Length; i++)
            {
                chestStars[i] = CreateOpenBagImage("Chest Rarity Star", panel, 335f,
                    190f, 28f, 28f, star).GetComponent<Image>();
                chestStars[i].enabled = false;
            }
            const float previewScale = 1.5f;
            var previewCenter = new Vector2(360f / UpdatedDesignWidth, 1f - 511f / UpdatedDesignHeight);
            var previewHalfSize = new Vector2(210f / UpdatedDesignWidth, 97f / UpdatedDesignHeight) * previewScale;
            var previewMin = previewCenter - previewHalfSize;
            var previewMax = previewCenter + previewHalfSize;
            chestOfferIcon = CreateImage("Chest Weapon Color", panel, previewMin, previewMax,
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            chestOfferIcon.preserveAspect = true;
            chestOfferIcon.raycastTarget = false;
            chestSilhouetteIcon = CreateImage("Chest Weapon Silhouette", panel, previewMin, previewMax,
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            chestSilhouetteIcon.preserveAspect = true;
            chestSilhouetteIcon.raycastTarget = false;
            var glowShader = Resources.Load<Shader>("GunArmyArt/UI/Delivery20260918/UI_OuterGlow");
            if (glowShader != null)
            {
                chestSilhouetteMaterial = new Material(glowShader) { hideFlags = HideFlags.DontSave };
                chestSilhouetteIcon.material = chestSilhouetteMaterial;
            }

            EnsureChestHints();
            chestDpsText = CreateUpdatedText("Chest DPS", panel, 284f, 705f, 192f, 34f,
                string.Empty, 24, TextAnchor.MiddleCenter, ChestInkColor);
            var closeChestButton = CreateButton("Close Chest", panel,
                new Vector2(604f / UpdatedDesignWidth, 1f - 178f / UpdatedDesignHeight),
                new Vector2(681f / UpdatedDesignWidth, 1f - 100f / UpdatedDesignHeight),
                string.Empty, 22, Color.clear);
            closeChestButton.onClick.AddListener(game.CloseChest);

            chestBuyButton = CreateOpenBagButton("Chest Offer", panel, 58f, 848f, 299f, 110f,
                string.Empty, 33, LoadChestSprite("开袋按钮2-高110"));
            chestOfferText = chestBuyButton.GetComponentInChildren<Text>();
            SetChestPriceLabel(chestOfferText, .32f, .91f);
            chestOfferReveal = chestBuyButton.gameObject.AddComponent<GunArmyUIReveal>();
            chestBuyButton.onClick.AddListener(game.BuyChestOffer);

            chestMakeupButton = CreateOpenBagButton("Chest Makeup Difference", panel, 58f, 848f,
                299f, 110f, string.Empty, 27, LoadChestSprite("开袋按钮-高110"));
            chestMakeupButton.onClick.AddListener(game.WatchAdToMakeUpChestDifference);
            chestMakeupLabel = chestMakeupButton.GetComponentInChildren<Text>();
            SetChestPriceLabel(chestMakeupLabel, .22f, .50f);
            chestMakeupButton.gameObject.SetActive(false);

            chestSkipButton = CreateOpenBagButton("Skip Chest", panel, 385f, 848f, 253f, 110f,
                "跳过", 38, LoadChestSprite("紫色按键-高110"));
            chestSkipButton.onClick.AddListener(game.SkipChestOffer);
            SetModalActive(chestPanel, false);
        }

        private static void SetChestPriceLabel(Text label, float left, float right)
        {
            label.color = ChestBuyInkColor;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = label.fontSize;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = new Vector2(left, .15f);
            label.rectTransform.anchorMax = new Vector2(right, .85f);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        }

        private void SetChestContentPosition()
        {
            // Center the card and its two fixed action slots.
            const float closeTop = 100f;
            const float contentBottom = 848f + 110f;
            var offset = .5f - (closeTop + contentBottom) / (2f * UpdatedDesignHeight);
            chestContent.anchorMin = new Vector2(0f, -offset);
            chestContent.anchorMax = new Vector2(1f, 1f - offset);
        }

        private RectTransform CreateOpenBagImage(string name, Transform parent,
            float left, float top, float width, float height, Sprite sprite)
        {
            var rect = CreateImage(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, Color.white);
            var image = rect.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.color = sprite == null ? Color.clear : Color.white;
            return rect;
        }

        private Button CreateOpenBagButton(string name, RectTransform parent,
            float left, float top, float width, float height, string label, int fontSize, Sprite sprite)
        {
            var button = CreateButton(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                label, fontSize, Color.white);
            var image = button.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = true;
            image.color = sprite == null ? new Color(0.35f, 0.28f, 0.16f, 0.92f) : Color.white;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.disabledColor = new Color(0.76f, 0.76f, 0.76f, 1f);
            button.colors = colors;
            return button;
        }

        private void ShowRewardArtUnavailable(string title)
        {
            Debug.LogError(title + "界面资源加载失败，请检查奖励面板的 Sprite 导入设置。", this);
            var panel = CreateImage("Reward Art Unavailable", deferredUiRoot, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .9f)).gameObject;
            var close = CreateButton("Close Reward Art Unavailable", (RectTransform)panel.transform,
                Vector2.zero, Vector2.one, title + "界面暂时无法加载\n请重新进入游戏\n\n点击关闭", 28, Color.clear);
            close.onClick.AddListener(() =>
            {
                SetModalActive(panel, false);
                Destroy(panel);
            });
            // Use a tracked reward field so the fallback follows the same modal pause rules.
            if (title == "订阅奖励") subscriptionRewardPanel = panel;
            else onlineRewardPanel = panel;
            SetModalActive(panel, true);
        }

        private System.Action refreshOnlineRewardValues;

        private const string PopupArtRoot = "GunArmyArt/1127改/四类弹窗-适配拆分素材/";
        private const string PopupBackground = "GunArmyArt/1127改/统一弹窗底板-美术交付/panel_bg_vertical_768x1024";

        // Coordinates are measured from the top left of the shared 768 x 1024 artwork.
        private RectTransform PopupSlot(RectTransform card, string name, float x, float y, float w, float h)
        {
            return CreateRect(name, card, new Vector2(x / 768f, 1f - (y + h) / 1024f),
                new Vector2((x + w) / 768f, 1f - y / 1024f), Vector2.zero, Vector2.zero);
        }

        private Image PopupSprite(RectTransform card, string group, string asset, float x, float y, float w, float h)
        {
            var slot = PopupSlot(card, asset, x, y, w, h);
            var image = slot.gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(PopupArtRoot + group + "/素材PNG/" + asset);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private Text PopupText(RectTransform card, string name, string value, float x, float y,
            float w, float h, int size, bool light = false)
        {
            var slot = PopupSlot(card, name, x, y, w, h);
            return CreateText("Label", slot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                value, size, TextAnchor.MiddleCenter, FontStyle.Bold, light ? Color.white : new Color32(72, 39, 51, 255));
        }

        private Button PopupButton(RectTransform card, string group, string asset, float x, float y, float w, float h)
        {
            var image = PopupSprite(card, group, asset, x, y, w, h);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        private RectTransform CreatePopupCard(RectTransform parent, string title, out GameObject modal,
            bool closeOnBackdrop = false)
        {
            modal = CreateImage(title, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0f, 0f, 0f, .76f)).gameObject;
            var target = modal;
            if (closeOnBackdrop)
                CreateButton("Close Rebirth Blank", (RectTransform)modal.transform, Vector2.zero, Vector2.one,
                    string.Empty, 1, Color.clear).onClick.AddListener(CloseRebirth);
            var design = CreateDesignArea(title + " Design Area", modal.transform);
            var bounds = CreateRect("Bounds", design, new Vector2(.035f, .035f), new Vector2(.965f, .965f),
                Vector2.zero, Vector2.zero);
            var card = CreateImage(title + "底板", bounds, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.white);
            card.GetComponent<Image>().sprite = Resources.Load<Sprite>(PopupBackground);
            var fit = card.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 768f / 1024f;
            PopupText(card, "Title", title, 200, 47, 368, 72, 37);
            var close = title == "入口奖励"
                ? PopupButton(card, "重生", "关闭按钮_65x93", 636, 48, 89, 127)
                : PopupButton(card, "重生", "关闭按钮_65x93", 661, 61, 65, 93);
            close.onClick.AddListener(() =>
            {
                if (closeOnBackdrop) CloseRebirth();
                else SetModalActive(target, false);
            });
            return card;
        }

        private void BuildOnlineReward(RectTransform parent)
        {
            const string group = "在线奖励";
            var card = CreatePopupCard(parent, group, out onlineRewardPanel);
            PopupSprite(card, group, "奖励展示框_448x600", 160, 207, 448, 600);
            PopupSprite(card, group, "金币堆_232x224", 268, 405, 232, 224);
            PopupSprite(card, group, "分隔线_290x31", 239, 350, 290, 31);
            var total = PopupText(card, "Online Time", "", 114, 142, 540, 54, 27);
            var tierLabel = PopupText(card, "Reward Tier", "", 220, 249, 328, 51, 32);
            var minutes = PopupText(card, "Required Minutes", "", 200, 301, 368, 47, 24);
            var coins = PopupText(card, "Reward Coins", "", 194, 653, 380, 64, 30);
            var prev = PopupButton(card, group, "左翻页按钮_48x62", 82, 466, 48, 62);
            var next = PopupButton(card, group, "右翻页按钮_48x62", 638, 466, 48, 62);
            var claim = PopupButton(card, group, "领取按钮_298x81", 235, 847, 298, 81);
            var label = PopupText(card, "Claim Status", "", 235, 847, 298, 81, 28);
            var dots = new Image[GunArmyProgression.OnlineRewardTierCount];
            const string dotPath = PopupArtRoot + group + "/素材PNG/页码圆点_";
            var normal = Resources.Load<Sprite>(dotPath + "普通_11x11");
            var selected = Resources.Load<Sprite>(dotPath + "选中_11x11");
            for (int i = 0; i < dots.Length; i++)
                dots[i] = PopupSprite(card, group, "页码圆点_普通_11x11", 378 + (i - (dots.Length - 1) / 2f) * 24, 815, 11, 11);
            int page = 0;
            prev.onClick.AddListener(() => { page = Mathf.Max(0, page - 1); RefreshValues(); });
            next.onClick.AddListener(() => { page = Mathf.Min(dots.Length - 1, page + 1); RefreshValues(); });
            claim.onClick.AddListener(() => { game.ClaimOnlineReward(page); RefreshValues(); });
            refreshOnlineRewardValues = RefreshValues;
            RefreshValues();
            SetModalActive(onlineRewardPanel, false);

            void RefreshValues()
            {
                var tier = GunArmyProgression.OnlineRewardTier(page, game.SaveData.OnlineRewardBasis);
                int seconds = (int)game.SaveData.OnlineRewardSeconds;
                total.text = string.Format("今日在线 {0:00}:{1:00}", seconds / 60, seconds % 60);
                tierLabel.text = $"第 {page + 1} 档奖励";
                minutes.text = $"累计在线 {tier.Minutes} 分钟";
                coins.text = GunArmyProgression.FormatCoins(tier.Coins) + " 金币";
                bool claimed = game.IsOnlineRewardClaimed(page);
                claim.interactable = !claimed && seconds >= tier.Minutes * 60;
                label.text = claimed ? "已领取" : claim.interactable ? "领取" : "未达成";
                prev.interactable = page > 0;
                next.interactable = page + 1 < dots.Length;
                for (int i = 0; i < dots.Length; i++) dots[i].sprite = i == page ? selected : normal;
            }
        }

        private void OpenEntryReward()
        {
            if (entryRewardPanel == null)
            {
                const string group = "入口奖励";
                var card = CreatePopupCard(deferredUiRoot, group, out entryRewardPanel);
                AddStep(1, 155, "打开抖音侧边栏");
                PopupSprite(card, group, "步骤一教程截图_552x111", 108, 206, 552, 111);
                AddStep(2, 332, "在小游戏中找到游戏");
                PopupSprite(card, group, "步骤二教程截图_552x312", 163, 382, 442, 250);
                PopupSprite(card, group, "分隔线_560x59", 104, 631, 560, 59);
                AddStep(3, 684, "领取奖励");
                PopupSprite(card, group, "奖励展示框_552x230", 188, 731, 392, 163);
                PopupSprite(card, "在线奖励", "金币堆_232x224", 258, 756, 116, 112);
                var amount = (GunArmyProgression.EntryRewardCoins / 1000m).ToString("0.###");
                PopupText(card, "Entry Reward Amount", $"{amount}K金币", 382, 756, 138, 112, 28);
                var entryButton = PopupButton(card, group, "进入侧边栏按钮_440x120", 252, 899, 264, 72);
                var status = PopupText(card, "Entry Status", string.Empty, 100, 972, 568, 28, 20);
                entryButton.onClick.AddListener(() =>
                {
                    var sidebar = GunArmyPlatformBridgeRegistry.Current as IGunArmySidebarBridge;
                    if (sidebar == null)
                    {
                        status.text = "请在抖音客户端打开侧边栏";
                        return;
                    }
                    entryButton.interactable = false;
                    sidebar.OpenSidebar(opened =>
                    {
                        if (entryButton == null) return;
                        entryButton.interactable = true;
                        status.text = opened ? string.Empty : "暂时无法打开侧边栏";
                    });
                });
                CreateText("Entry Action", entryButton.transform, Vector2.zero, Vector2.one,
                    Vector2.zero, Vector2.zero, "进入侧边栏", 24, TextAnchor.MiddleCenter,
                    FontStyle.Bold, new Color32(72, 39, 51, 255));

                void AddStep(int number, float y, string text)
                {
                    PopupSprite(card, group, "步骤序号底_47x47", 109, y, 47, 47);
                    PopupText(card, "Step Number", number.ToString(), 109, y, 47, 47, 23, true);
                    PopupText(card, "Step", text, 164, y, 440, 47, 24);
                }

            }
            entryRewardPanel.transform.SetAsLastSibling();
            SetModalActive(entryRewardPanel, true);
        }

        private void BuildSubscriptionReward(RectTransform parent)
        {
            const string group = "订阅奖励";
            var card = CreatePopupCard(parent, group, out subscriptionRewardPanel);
            PopupSprite(card, group, "铃铛图标_61x61", 174, 180, 61, 61);
            PopupText(card, "Subscribe Hint", "订阅游戏，领取金币奖励", 240, 180, 365, 61, 26);
            PopupSprite(card, group, "奖励框_242x440", 263, 289, 242, 440);
            PopupSprite(card, group, "金币堆_162x157", 303, 388, 162, 157);
            PopupSprite(card, group, "金币图标_30x30", 304, 649, 30, 30);
            PopupText(card, "Subscription Coins", GunArmyProgression.FormatCoins(GunArmyProgression.SubscriptionRewardCoins),
                339, 637, 120, 54, 25);
            PopupButton(card, group, "订阅领取按钮_540x147", 139, 792, 490, 133).interactable = false;
            PopupText(card, "Subscribe Action", "订阅领取 · 未完成", 139, 792, 490, 133, 27);
            SetModalActive(subscriptionRewardPanel, false);
        }

        private void BuildSettings(RectTransform parent)
        {
            settingsPanel = CreateImage("Settings Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.005f, 0.015f, 0.025f, 0.76f)).gameObject;
            var backdropClose = CreateButton("Close Settings Blank", (RectTransform)settingsPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(CloseSettings);
            var panel = CreateDesignArea("Settings Design Area", settingsPanel.transform);
            var settingsBackground = CreateUpdateArtworkImage("Settings Background", panel,
                20f, 438.15f, 680f, 523.7f,
                GunArmyArt.Update20261105Settings, "Settings", "panel");
            var settingsImage = settingsBackground.GetComponent<Image>();
            if (settingsImage.sprite != null)
            {
                var fit = settingsBackground.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
                fit.aspectRatio = settingsImage.sprite.rect.width / settingsImage.sprite.rect.height;
            }
            settingsBackground.SetAsFirstSibling();
            // The gold close symbol is painted into the settings artwork.
            var closeButton = CreateButton("Close Settings", settingsBackground,
                new Vector2(.852f, .818f), new Vector2(.958f, .946f), string.Empty, 1, Color.clear);
            SetTransparentHitArea(closeButton);
            closeButton.onClick.AddListener(CloseSettings);
            var rowEdges = new[] { 560f, 665f, 751f, 855f };
            var buttonNames = new[] { "Music Toggle", "Settings Sound Toggle",
                "Settings Vibration Toggle" };
            for (var index = 0; index < buttonNames.Length; index++)
            {
                deliveredSettingsButtons[index] = CreateButton(
                    buttonNames[index], panel,
                    new Vector2((index == 2 ? 103f : 500f) / UpdatedDesignWidth,
                        1f - rowEdges[index + 1] / UpdatedDesignHeight),
                    new Vector2(675f / UpdatedDesignWidth,
                        1f - rowEdges[index] / UpdatedDesignHeight),
                    string.Empty, 20, Color.clear);
                var settingsButtonImage = deliveredSettingsButtons[index].GetComponent<Image>();
                settingsButtonImage.color = Color.clear;
                settingsButtonImage.raycastTarget = true;
                deliveredSettingsButtons[index].interactable = true;
                deliveredSettingsButtons[index].navigation = new Navigation { mode = Navigation.Mode.None };
                deliveredSettingsButtons[index].transform.SetAsLastSibling();
            }
            deliveredSettingsButtons[0].onClick.AddListener(game.ToggleMusic);
            deliveredSettingsButtons[1].onClick.AddListener(game.ToggleSound);
            deliveredSettingsButtons[2].onClick.AddListener(game.ToggleVibration);
            // Sample the matching checked and empty boxes directly from the delivered panel.
            var settingsSprite = settingsBackground.GetComponent<Image>().sprite;
            if (settingsSprite != null)
            {
                for (var index = 0; index < settingsCheckboxes.Length; index++)
                {
                    const float width = 64f, height = 56f;
                    var top = 145f + 87f * index;
                    var patch = CreateRect("Settings Checkbox " + index, settingsBackground,
                        new Vector2(530f / 680f, 1f - (top + height) / 524f),
                        new Vector2((530f + width) / 680f, 1f - top / 524f), Vector2.zero, Vector2.zero);
                    var image = patch.gameObject.AddComponent<RawImage>();
                    image.texture = settingsSprite.texture;
                    image.raycastTarget = false;
                    settingsCheckboxes[index] = image;
                }
            }
            RefreshSettingsLabels();
            var settingsControls = CreateRect("Settings Controls", settingsBackground,
                new Vector2(-20f / 680f, -(1400f - 438.15f - 523.7f) / 523.7f),
                new Vector2(1f + 20f / 680f, 1f + 438.15f / 523.7f), Vector2.zero, Vector2.zero);
            while (panel.childCount > 1)
                panel.GetChild(1).SetParent(settingsControls, false);
            SetModalActive(settingsPanel, false);
        }

        private void OpenSettings()
        {
            EnsureSettingsBuilt();
            if (settingsPanel == null || settingsPanel.activeSelf) return;
            SetModalActive(settingsPanel, true);
            settingsPanel.transform.SetAsLastSibling();
            RefreshSettingsLabels();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void CloseSettings()
        {
            if (settingsPanel == null || !settingsPanel.activeSelf) return;
            game.SaveAudioVolumes();
            SetModalActive(settingsPanel, false);
            game.Feedback.Play(GunArmySound.Click);
        }

        internal void RefreshSettingsLabels()
        {
            if (game == null || game.SaveData == null) return;
            var values = new[] { game.SaveData.MusicEnabled, game.SaveData.SoundEnabled,
                game.SaveData.VibrationEnabled, game.SaveData.DamageNumbersEnabled };
            for (var index = 0; index < deliveredSettingsButtons.Length; index++)
                if (deliveredSettingsButtons[index] != null)
                {
                    var image = deliveredSettingsButtons[index].GetComponent<Image>();
                    image.sprite = null;
                    image.color = Color.clear;
                    image.raycastTarget = true;
                }
            for (var index = 0; index < settingsCheckboxes.Length; index++)
            {
                if (settingsCheckboxes[index] == null) continue;
                var sourceTop = values[index] ? 145f : 319f;
                settingsCheckboxes[index].uvRect = new Rect(530f / 680f, 1f - (sourceTop + 56f) / 524f,
                    64f / 680f, 56f / 524f);
            }
        }

        private static string SettingsToggleSpriteName(bool enabled)
        {
            return enabled ? "toggle_on" : "toggle_off";
        }

        private void BuildRebirth(RectTransform parent)
        {
            const string group = "重生";
            var card = CreatePopupCard(parent, group, out rebirthPanel, true);
            PopupSprite(card, group, "重生主插图_286x276", 241, 170, 286, 276);
            AddInfo(73, "当前进度", "当前进度图标_47x47");
            AddInfo(291, "重生奖励", "重生奖励图标_47x47");
            AddInfo(509, "倍率成长", "倍率成长图标_47x47");
            rebirthCurrentWaveText = PopupText(card, "Current Wave", "", 78, 584, 85, 55, 23);
            PopupText(card, "Reset Arrow", "→", 160, 584, 32, 55, 20);
            rebirthResetWaveText = PopupText(card, "Reset Wave", "", 192, 584, 60, 55, 23);
            rebirthRewardText = PopupText(card, "Reward Coins", "", 300, 584, 168, 55, 24);
            rebirthMultiplierBeforeText = PopupText(card, "Before", "", 512, 584, 77, 55, 19);
            PopupText(card, "Multiplier Arrow", "→", 589, 584, 24, 55, 18);
            rebirthMultiplierText = PopupText(card, "After", "", 613, 584, 80, 55, 19);
            PopupText(card, "Reset Hint", "从第 1 关重新开始，保留金币和法器成长", 104, 681, 560, 66, 23);
            PopupButton(card, group, "确认重生按钮_250x68", 109, 817, 250, 68).onClick.AddListener(ConfirmRebirth);
            PopupText(card, "Confirm", "确认重生", 109, 817, 250, 68, 25);
            PopupButton(card, group, "返回按钮_240x77", 420, 812, 240, 77).onClick.AddListener(CloseRebirth);
            PopupText(card, "Return", "返回", 420, 812, 240, 77, 25, true);

            void AddInfo(float x, string title, string icon)
            {
                PopupSprite(card, group, "信息卡底板_186x145", x, 513, 186, 145);
                PopupSprite(card, group, icon, x + 10, 520, 42, 42);
                PopupText(card, title, title, x + 51, 516, 129, 48, 20, true);
            }
            SetModalActive(rebirthPanel, false);
        }

        private void BuildOfflineReward(RectTransform parent)
        {
            offlineRewardPanel = CreateImage("Offline Reward Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.035f, 0.94f)).gameObject;
            var panel = CreateDesignArea("Offline Reward Design Area", offlineRewardPanel.transform);
            // The final delivered artwork is 3558 x 2371. Keep its native aspect ratio.
            const float artworkTop = 463.4f;
            const float artworkHeight = 680f * 2371f / 3558f;
            var artwork = CreateImage("Offline Reward Artwork", panel,
                new Vector2(20f / UpdatedDesignWidth, 1f - (artworkTop + artworkHeight) / UpdatedDesignHeight),
                new Vector2(700f / UpdatedDesignWidth, 1f - artworkTop / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            artwork.sprite = GunArmyArt.OfflineReward1110;
            artwork.type = Image.Type.Simple;
            artwork.preserveAspect = true;
            artwork.raycastTarget = false;
            artwork.color = artwork.sprite == null ? Color.clear : Color.white;
            offlineCoinsText = CreateText("Offline Coins Value", panel,
                new Vector2(400f / UpdatedDesignWidth, 1f - 717f / UpdatedDesignHeight),
                new Vector2(608f / UpdatedDesignWidth, 1f - 679f / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, string.Empty, 28, TextAnchor.MiddleLeft,
                FontStyle.Bold, new Color32(225, 136, 18, 255));
            offlineCoinsText.raycastTarget = false;
            offlineCoinsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            offlineCoinsText.resizeTextForBestFit = true;
            offlineCoinsText.resizeTextMinSize = 18;
            offlineCoinsText.resizeTextMaxSize = 28;
            offlineCoinsText.verticalOverflow = VerticalWrapMode.Truncate;
            offlineClaimButton = CreateButton("Claim Offline Reward", panel,
                new Vector2(112f / UpdatedDesignWidth, 1f - 844f / UpdatedDesignHeight),
                new Vector2(333f / UpdatedDesignWidth, 1f - 750f / UpdatedDesignHeight),
                string.Empty, 28, Color.white);
            SetTransparentButton(offlineClaimButton);
            offlineClaimButton.onClick.AddListener(game.ClaimOfflineReward);
            offlineDoubleClaimButton = CreateButton("Claim Double Offline Reward", panel,
                new Vector2(348f / UpdatedDesignWidth, 1f - 844f / UpdatedDesignHeight),
                new Vector2(609f / UpdatedDesignWidth, 1f - 750f / UpdatedDesignHeight),
                string.Empty, 28, Color.white);
            SetTransparentButton(offlineDoubleClaimButton);
            offlineDoubleClaimButton.onClick.AddListener(game.WatchAdForDoubleOfflineReward);
            SetModalActive(offlineRewardPanel, false);
        }

        private static void SetTransparentButton(Button button)
        {
            var image = button.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0f);
            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0f);
            colors.pressedColor = new Color(1f, 1f, 1f, 0f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0f);
            button.colors = colors;
        }

        private void ShowStageHint(string message)
        {
            if (stageHintFrame == null) return;
            stageHintText.text = message;
            stageHintFrame.gameObject.SetActive(true);
            var maxWidth = ((RectTransform)stageHintFrame.parent).rect.width * .64f;
            var padding = stageHintText.rectTransform.offsetMin.x - stageHintText.rectTransform.offsetMax.x;
            var width = Mathf.Min(stageHintText.preferredWidth + padding, maxWidth);
            stageHintFrame.sizeDelta = new Vector2(width, 48f);
            stageHintFrame.sizeDelta = new Vector2(width, Mathf.Max(48f, stageHintText.preferredHeight + 16f));
            stageHintUntil = Time.unscaledTime + 2f;
        }

        public void ShowArtifactReceipt(WeaponData weapon, WeaponQuality quality, bool duplicate)
        {
            var name = GunArmyProgression.QualityName(quality) + weapon.DisplayName;
            EnsureChestHints();
            chestNoteText.text = duplicate
                ? $"获得{name}，经验 +{GunArmyProgression.QualityExperience(quality)}"
                : $"已获得{name}，已放入背包";
        }

        public void ShowMakeupCancelled()
        {
            if (!game.IsChestOpen || !chestContent) return;
            EnsureChestHints();
            chestNoteText.text = "未完成购买，报价已保留";
        }

        public void ShowRebirthUnlocked() =>
            ShowStageHint("重生已解锁，可继续挑战本关");

        private void OpenRebirth()
        {
            if (!game.CanRebirth)
            {
                ShowStageHint("挑战失败后可重生");
                return;
            }

            if (rebirthPanel == null) BuildRebirth(deferredUiRoot);
            rebirthPanel.transform.SetAsLastSibling();
            rebirthCurrentWaveText.text = game.CurrentWave.ToString();
            rebirthResetWaveText.text = "1";
            rebirthRewardText.text = GunArmyProgression.FormatCoins(game.RebirthCoinReward);
            rebirthMultiplierBeforeText.text = $"x{game.SaveData.CoinMultiplier:0.0#}";
            rebirthMultiplierText.text = $"x{game.RebirthMultiplierAfter:0.0#}";
            SetModalActive(rebirthPanel, true);
            game.Feedback.Play(GunArmySound.Click);
        }

        private void CloseRebirth()
        {
            SetModalActive(rebirthPanel, false);
            game.RefreshPauseState();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void ConfirmRebirth()
        {
            SetModalActive(rebirthPanel, false);
            if (!game.PerformRebirth()) game.RefreshPauseState();
        }

        private void Update()
        {
            if (!initialized || game == null)
            {
                return;
            }

            if (stageHintFrame != null && stageHintFrame.gameObject.activeSelf && Time.unscaledTime >= stageHintUntil)
                stageHintFrame.gameObject.SetActive(false);
            if (chestRollActive) UpdateChestRoll();
            else if (chestPanel != null && chestPanel.activeSelf && game.IsChestOpen)
                RefreshChestActions(game.ChestOfferPrice);
            if (onlineRewardPanel != null && onlineRewardPanel.activeSelf)
                refreshOnlineRewardValues?.Invoke();

            coinText.text = GunArmyProgression.FormatCoins(game.Coins);
            multiplierText.text = $"×{game.SaveData.CoinMultiplier:0.0#}";
             shareRewardText.text = GunArmyPlatformService.Current.SupportsShare
                 ? "+" + GunArmyProgression.FormatCoins(GunArmyProgression.ShareReward(
                     game.SaveData.HighestWave, game.SaveData))
                 : "未接入";
            chestAccessText.text = "宝箱：无限开启";
            chestAccessText.color = HudGoldColor;
            killText.text = $"批次 {game.CurrentBatch}/{game.TotalBatches} · 击杀 {game.Kills}";
            timerText.text = $"{game.CurrentWaveElapsedTime:0}秒";
            RefreshHudRebirth();
            UpdatePlacementHudVisibility();
            if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
            regionText.text = $"自动部署 {game.DeployedTurretCount}/{GunArmyGame.DefenseSegmentCount} · 已解锁 {game.OccupiedTurretSlots}/{WeaponCatalog.All.Length}";
            var showHomeChest = !game.IsPaused && !game.IsPlacingTurret && !game.IsChestOpen;
            baseChestButton.gameObject.SetActive(showHomeChest);
            if (bagGlow.gameObject.activeSelf != showHomeChest)
                bagGlow.gameObject.SetActive(showHomeChest);
            if (showHomeChest)
            {
                const float frameSeconds = .3f;
                var frame = Mathf.FloorToInt(Time.unscaledTime / frameSeconds) % bagGlowFrames.Length;
                bagGlow.sprite = bagGlowFrames[frame];
                bagGlow.enabled = bagGlow.sprite != null;
            }
            if (showHomeChest)
            {
                baseChestButton.interactable = true;
            }
            UpdateHomeChestButtonFeedback(showHomeChest);
            if (visitorPromptButton != null) visitorPromptButton.gameObject.SetActive(false);

            if (displayedWave != game.CurrentWave)
            {
                displayedWave = game.CurrentWave;
                ShowWaveBanner(displayedWave);
            }
        }

        private void UpdateNavigationHud()
        {
            if (game.IsPlacingTurret)
            {
                navigationText.gameObject.SetActive(false);
                return;
            }

            if (game.Player == null || miniMapPlayerMarker == null)
            {
                return;
            }

            var playerPosition = (Vector2)game.Player.transform.position;
            RefreshMiniMapMarkers();
            var playerAnchor = BaseMapAnchor(playerPosition);
            miniMapPlayerMarker.anchorMin = playerAnchor;
            miniMapPlayerMarker.anchorMax = playerAnchor;

            var visitorCount = Mathf.Min(game.VisitorBases.Count, miniMapBaseMarkers.Length - 1);
            for (var index = 0; index < visitorCount; index++)
            {
                var marker = miniMapBaseMarkers[index + 1];
                var visitor = game.VisitorBases[index].Data;
                if (marker == null) continue;
                marker.color = ReferenceEquals(navigationTarget, visitor)
                    ? new Color(1f, 0.72f, 0.12f)
                    : game.IsFriend(visitor.PlayerId)
                        ? new Color(0.25f, 0.92f, 0.48f)
                        : new Color(0.2f, 0.76f, 0.95f);
            }

            if (navigationTarget == null)
            {
                navigationText.gameObject.SetActive(false);
                return;
            }

            var direction = navigationTarget.Position - playerPosition;
            var distance = direction.magnitude;
            navigationText.gameObject.SetActive(true);
            navigationText.text = distance <= 3.8f
                ? $"已到达 {navigationTarget.PlayerName} · 可查看基地"
                : $"{DirectionArrow(direction)}  {navigationTarget.PlayerName}  {distance:0.0}米";
        }

        private void UpdateHomeChestButtonFeedback(bool visible)
        {
            if (baseChestButton == null)
            {
                return;
            }

            var image = baseChestButton.targetGraphic as Image;
            if (image != null) image.color = image.sprite == null || !visible ? Color.clear : Color.white;
            baseChestButton.transform.localScale = Vector3.one;
        }

        private static string DirectionArrow(Vector2 direction)
        {
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            if (angle < 22.5f || angle >= 337.5f) return "→";
            if (angle < 67.5f) return "↗";
            if (angle < 112.5f) return "↑";
            if (angle < 157.5f) return "↖";
            if (angle < 202.5f) return "←";
            if (angle < 247.5f) return "↙";
            if (angle < 292.5f) return "↓";
            return "↘";
        }

        public void RefreshState()
        {
            if (game.IsChestOpen && chestPanel == null) BuildChest(deferredUiRoot);
            var showOfflineReward = game.PendingOfflineReward > 0L;
            if (showOfflineReward && offlineRewardPanel == null) BuildOfflineReward(deferredUiRoot);
            var chestJustOpened = game.IsChestOpen && !chestPanel.activeSelf;
            if (chestJustOpened) chestPanel.transform.SetAsLastSibling();
            if (mainPanel != null) SetModalActive(mainPanel, false);
            if (characterPanel != null) SetModalActive(characterPanel, false);
            if (heroShowcase != null) heroShowcase.sprite = GunArmyArt.Chest;
            SetHudSprite(hudHeroPortrait, "icon_avatar");
            SetModalActive(chestPanel, game.IsChestOpen);
            UpdatePlacementHudVisibility();
            SetModalActive(offlineRewardPanel, showOfflineReward);
            if (showOfflineReward)
            {
                offlineRewardPanel.transform.SetAsLastSibling();
                // The plus sign is already painted into the delivered background.
                offlineCoinsText.text = GunArmyProgression.FormatCoins(game.PendingOfflineReward);
                var canDouble = GunArmyPlatformService.Current != null &&
                    GunArmyPlatformService.Current.SupportsRewardedVideo;
                offlineClaimButton.interactable = !game.OfflineRewardAdPending;
                offlineDoubleClaimButton.gameObject.SetActive(canDouble);
                offlineDoubleClaimButton.interactable = canDouble && !game.OfflineRewardAdPending;
            }
            else if (offlineDoubleClaimButton != null)
            {
                offlineDoubleClaimButton.gameObject.SetActive(false);
            }

            RefreshSettingsLabels();
            RefreshHudRebirth();
            if (collectionPanel != null && collectionPanel.activeSelf)
            {
                RefreshCollection();
            }
            if (game.IsChestOpen)
            {
                if (chestJustOpened)
                {
                    chestReveal.Play(0f, 0.28f);
                    if (game.ChestOfferRequiresReveal)
                    {
                        StartChestRoll();
                    }
                    else
                    {
                        chestRollActive = false;
                        chestSkipButton.interactable = true;
                        RefreshChest();
                    }
                }
                else if (!chestRollActive) RefreshChest();
            }
            else
            {
                chestRollActive = false;
            }
        }

        private void StartChestRoll()
        {
            chestRollActive = true;
            chestRollElapsed = 0f;
            chestRollNextTick = 0f;
            chestRollIndex = 0;
            chestRollSlowTick = 0;
            chestRollRevealed = false;
            chestBuyButton.interactable = false;
            chestBuyButton.gameObject.SetActive(false);
            chestMakeupButton.gameObject.SetActive(false);
            chestMakeupButton.interactable = false;
            chestSkipButton.interactable = false;
            chestSkipButton.gameObject.SetActive(false);
            chestOfferText.text = string.Empty;
            chestMakeupLabel.text = string.Empty;
            chestNameText.text = "???";
            chestNameText.color = Color.white;
            chestDpsText.text = string.Empty;
            EnsureChestHints();
            chestBenefitText.text = chestNoteText.text = string.Empty;
            chestLevelText.text = string.Empty;
            chestExperienceText.text = string.Empty;
            chestQualityText.text = string.Empty;
            chestExperienceFill.anchorMax = Vector2.up;
            foreach (var star in chestStars) star.enabled = false;
            ShowChestSilhouette();
        }

        public void PlayNextChestRoll()
        {
            if (chestPanel == null || !chestPanel.activeSelf) return;
            StartChestRoll();
        }

        private void UpdateChestRoll()
        {
            if (!game.IsChestOpen)
            {
                chestRollActive = false;
                return;
            }
            chestRollElapsed += Time.unscaledDeltaTime;
            if (chestRollElapsed < 1.7f)
            {
                if (chestRollElapsed >= chestRollNextTick)
                {
                    ShowChestSilhouette();
                    if (chestRollElapsed < 0.8f) chestRollNextTick = chestRollElapsed + 0.07f;
                    else
                    {
                        var intervals = new[] { 0.10f, 0.16f, 0.24f, 0.35f };
                        chestRollNextTick = chestRollElapsed + intervals[Mathf.Min(chestRollSlowTick++, 3)];
                    }
                }
                return;
            }
            if (!chestRollRevealed)
            {
                chestRollRevealed = true;
                RefreshChest();
                chestBuyButton.interactable = false;
            }
            if (chestRollElapsed < 2.2f) return;
            chestRollActive = false;
            game.CompleteChestOfferReveal();
            chestSkipButton.interactable = true;
            RefreshChest();
            if (chestBuyButton.gameObject.activeSelf) chestOfferReveal.Play(0f, 0.22f);
        }

        private void ShowChestSilhouette()
        {
            var weaponIndex = (chestRollIndex * 7 + 3) % WeaponCatalog.All.Length;
            var weapon = WeaponCatalog.All[weaponIndex];
            chestRollIndex++;
            ShowChestWeaponSilhouette(weapon);
            chestOfferIcon.enabled = false;
            GunArmyQualityFx.Bind(chestSilhouetteIcon, weapon.Type, WeaponQuality.Normal);
        }

        private void ShowChestWeaponSilhouette(WeaponData weapon)
        {
            chestSilhouetteIcon.sprite = GunArmyArt.GetWeaponReference(weapon.Type);
            chestSilhouetteIcon.enabled = chestSilhouetteIcon.sprite != null;
            chestSilhouetteIcon.color = Color.black;
            NormalizeWeaponImageVisual(chestSilhouetteIcon, weapon.Type, true);
            if (chestSilhouetteMaterial != null)
                chestSilhouetteMaterial.SetColor("_GlowColor", DeliveredRarityColors[(int)weapon.Rarity]);
        }

        private static void NormalizeWeaponImageVisual(Image image, WeaponType weaponType,
            bool normalizeFacingRight, float horizontalShiftFraction = 0f)
        {
            if (image == null || image.sprite == null)
            {
                return;
            }

            var rectTransform = image.rectTransform;
            rectTransform.localScale = Vector3.one;
            rectTransform.anchoredPosition = Vector2.zero;
            var container = rectTransform.rect.size;
            var spriteRect = image.sprite.rect.size;
            if (container.x <= 0.01f || container.y <= 0.01f ||
                spriteRect.x <= 0.01f || spriteRect.y <= 0.01f)
            {
                return;
            }

            var flipHorizontally = normalizeFacingRight && GunArmyArt.WeaponArtworkFacesLeft(weaponType);
            if (!GunArmyArt.TryGetWeaponVisibleBounds(weaponType, image.sprite,
                    out var minimum, out var maximum) &&
                !GunArmyVisuals.TryGetVisibleSpriteBounds(image.sprite, out minimum, out maximum))
            {
                rectTransform.localScale = new Vector3(flipHorizontally ? -0.85f : 0.85f, 0.85f, 1f);
                return;
            }

            var visiblePixels = (maximum - minimum) * image.sprite.pixelsPerUnit;
            var fit = Mathf.Min(container.x / spriteRect.x, container.y / spriteRect.y);
            var visibleWidth = Mathf.Max(1f, visiblePixels.x * fit);
            var visibleHeight = Mathf.Max(1f, visiblePixels.y * fit);
            // UI previews and mounted battle weapons both normalize the longest visible
            // side. Transparent source margins and weapon aspect ratio therefore cannot
            // make one weapon appear larger than another.
            var normalizedScale = GunArmyVisuals.CalculateWeaponScale(
                new Vector2(visibleWidth, visibleHeight), container);
            normalizedScale = Mathf.Clamp(normalizedScale, 0.05f, 12f);
            rectTransform.localScale = new Vector3(flipHorizontally ? -normalizedScale : normalizedScale,
                normalizedScale, 1f);

            // Sprite vertices are relative to the sprite pivot. Re-center the
            // actual visible mesh so uneven transparent margins cannot push a
            // weapon against an edge of the chest card.
            var visibleCenterFromPivot = (minimum + maximum) * 0.5f;
            var visibleCenterInPixels = visibleCenterFromPivot * image.sprite.pixelsPerUnit + image.sprite.pivot;
            var centerOffsetInPixels = visibleCenterInPixels - spriteRect * 0.5f;
            if (flipHorizontally) centerOffsetInPixels.x = -centerOffsetInPixels.x;
            rectTransform.anchoredPosition = -centerOffsetInPixels * fit * normalizedScale;
            if (Mathf.Abs(horizontalShiftFraction) > 0.0001f)
            {
                // Apply the requested shift to the visible weapon width after normalization,
                // so transparent source margins do not change the perceived distance.
                rectTransform.anchoredPosition += new Vector2(
                    visibleWidth * normalizedScale * horizontalShiftFraction, 0f);
            }
        }

        private void UpdatePlacementHudVisibility()
        {
            var showNavigationControls = !game.IsPlacingTurret;
            if (bottomWaveCard != null) bottomWaveCard.SetActive(showNavigationControls);
            if (bottomDpsCard != null) bottomDpsCard.SetActive(showNavigationControls);
            if (rebirthButton != null) rebirthButton.gameObject.SetActive(showNavigationControls);
            if (hudCatalogButton != null) hudCatalogButton.gameObject.SetActive(showNavigationControls);
            if (joystickBase != null) joystickBase.gameObject.SetActive(false);
            if (miniMapRoot != null) miniMapRoot.SetActive(showNavigationControls);
            if (visitorDirectoryButton != null) visitorDirectoryButton.gameObject.SetActive(showNavigationControls);
            if (returnHomeButton != null) returnHomeButton.gameObject.SetActive(showNavigationControls);
            if (socialButton != null) socialButton.gameObject.SetActive(showNavigationControls);
            if (!showNavigationControls)
            {
                if (baseChestButton != null) baseChestButton.gameObject.SetActive(false);
                if (visitorPromptButton != null) visitorPromptButton.gameObject.SetActive(false);
                if (navigationText != null) navigationText.gameObject.SetActive(false);
            }
        }

        private void ShowWaveBanner(int wave)
        {
            waveBanner.SetActive(true);
            SetWaveBannerNumber(wave);
            waveBannerText.color = new Color32(72, 39, 51, 255);
            waveBannerReveal.Play(0f, 0.22f);
        }

        private void ShowShareResult(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            Debug.Log(message);
        }

        private void RefreshMainMenu()
        {
            var data = game.SaveData;
            mainCoinsText.text = $"金币  {GunArmyProgression.FormatCoins(data.Coins)}";
            recordText.text =
                $"当前 {data.CurrentWave}波    最高 {data.HighestWave}波    幸运 {data.Luck}    金币倍率 x{data.CoinMultiplier:0.0#}";
            rebirthButton.interactable = true;
            if (!game.CanRebirth)
            {
                rebirthButtonText.text = "重生\n失败后解锁";
            }
            else
            {
                rebirthButtonText.text = $"重生\n+{GunArmyProgression.FormatCoins(game.RebirthCoinReward)}金币";
            }
        }

        private void RefreshHudRebirth()
        {
            if (rebirthButton == null || rebirthButtonText == null)
            {
                return;
            }

            var canRebirth = game.CanRebirth;
            rebirthButton.image.color = canRebirth ? Color.white : new Color(.55f, .55f, .55f, 1f);
            rebirthButton.interactable = true;
            if (rebirthLockImage != null)
                rebirthLockImage.gameObject.SetActive(!canRebirth);
            if (!canRebirth)
            {
                rebirthButtonText.text = "失败后解锁";
            }
            else
            {
                rebirthButtonText.text = $"+{GunArmyProgression.FormatCoins(game.RebirthCoinReward)}金币";
            }
        }

        private void RefreshCollection()
        {
            var unlockedCount = 0;
            var totalDps = game.TotalTurretDps;
            backpackDpsText.text = $"总秒伤  {GunArmyProgression.FormatDps(totalDps)}";
            var qualityCounts = new int[(int)WeaponQuality.Ultimate + 1];
            for (var index = 0; index < WeaponCatalog.All.Length; index++)
            {
                var weapon = WeaponCatalog.All[index];
                var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, weapon.Type);
                if (progress.Unlocked) unlockedCount++;
            }

            for (var index = 0; index < game.SaveData.Turrets.Count; index++)
            {
                qualityCounts[(int)game.SaveData.Turrets[index].Quality]++;
            }

            profileNameText.text = $"{unlockedCount}/{WeaponCatalog.All.Length}";
            profileIdText.text = $"{Mathf.Min(game.OccupiedTurretSlots, GunArmyGame.DefenseSegmentCount)}/6";
            var collectionProgress = unlockedCount / (float)WeaponCatalog.All.Length;
            var waveProgress = Mathf.Clamp01(game.SaveData.HighestWave /
                (float)GunArmyLevelDesign.MaximumLevel);
            if (profileCollectionPercentText != null) profileCollectionPercentText.text = $"{collectionProgress * 100f:0}%";
            if (profileWavePercentText != null) profileWavePercentText.text = $"{waveProgress * 100f:0}%";
            if (profileCollectionFill != null) SetProfileProgress(profileCollectionFill, collectionProgress);
            if (profileWaveFill != null) SetProfileProgress(profileWaveFill, waveProgress);
            if (profileCollectionFill != null)
                profileCollectionFill.color = Color.Lerp(new Color32(171, 77, 224, 255),
                    new Color32(255, 205, 72, 255), collectionProgress);
            if (profileMaxWaveText != null) profileMaxWaveText.text = game.SaveData.HighestWave.ToString();
            for (var index = 0; index < profileQualityCountTexts.Length; index++)
                if (profileQualityCountTexts[index] != null)
                    profileQualityCountTexts[index].text = qualityCounts[index].ToString();
            var turretCount = Mathf.Min(game.SaveData.Turrets.Count, profileShowcaseIcons.Length);
            var weaponFrame = Resources.Load<Sprite>(BackpackArtPath + "武器框");
            var emptyFrame = Resources.Load<Sprite>(BackpackArtPath + "框1");
            for (var slot = 0; slot < profileShowcaseIcons.Length; slot++)
            {
                var visible = slot < turretCount;
                profileShowcaseFrames[slot].sprite = visible ? weaponFrame : emptyFrame;
                profileShowcaseIcons[slot].gameObject.SetActive(visible);
                profileShowcaseNames[slot].gameObject.SetActive(visible);
                profileShowcaseTierIcons[slot].gameObject.SetActive(visible);
                profileShowcaseCounts[slot].gameObject.SetActive(false);
                if (!visible) continue;
                var turret = game.SaveData.Turrets[slot];
                var weaponIndex = System.Array.FindIndex(WeaponCatalog.All,
                    item => item.Type == turret.Type);
                if (weaponIndex < 0) continue;
                var weapon = WeaponCatalog.All[weaponIndex];
                profileShowcaseNames[slot].text = weapon.DisplayName;
                profileShowcaseIcons[slot].sprite = GunArmyArt.GetWeaponReference(turret.Type);
                profileShowcaseIcons[slot].color = Color.white;
                NormalizeWeaponImageVisual(profileShowcaseIcons[slot], turret.Type, false);
                GunArmyQualityFx.Bind(profileShowcaseIcons[slot], turret.Type, turret.Quality);
                profileShowcaseOutlines[slot].effectColor = DeliveredRarityColors[(int)weapon.Rarity];
                profileShowcaseTierIcons[slot].sprite = GunArmyArt.GetUpdate20261105BackpackPart(8);
            }
            ApplyBackpackRarityFilter();
            RefreshBackpackDetail();
        }

        private void RefreshBackpackDetail()
        {
            if (backpackDetailPanel == null || backpackDetailWeaponIndex < 0 ||
                backpackDetailWeaponIndex >= WeaponCatalog.All.Length)
                return;

            var weapon = WeaponCatalog.All[backpackDetailWeaponIndex];
            var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, weapon.Type);
            var equipped = game.IsWeaponEquipped(weapon.Type);
            var canEquip = progress.Unlocked && !equipped &&
                game.OccupiedTurretSlots < GunArmyGame.DefenseSegmentCount;
            backpackDetailFrame.sprite = Resources.Load<Sprite>(BackpackArtPath + (equipped ? "卸下框" : "装备框"));
            backpackDetailActionButton.gameObject.SetActive(progress.Unlocked);
            backpackDetailActionButton.interactable = equipped || canEquip;
            backpackEquipDisabledShade.enabled = progress.Unlocked && !equipped && !canEquip;
        }

        private static void ConfigureProfileProgressFill(Image image)
        {
            if (image == null) return;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            image.rectTransform.pivot = new Vector2(0f, 0.5f);
            SetProfileProgress(image, 0f);
        }

        private static void SetProfileProgress(Image image, float progress)
        {
            if (image == null) return;
            var scale = image.rectTransform.localScale;
            scale.x = Mathf.Clamp01(progress);
            scale.y = 1f;
            scale.z = 1f;
            image.rectTransform.localScale = scale;
        }

        private static string QualityTierSpriteName(WeaponQuality quality)
        {
            switch (quality)
            {
                case WeaponQuality.Shiny: return "tier_shiny";
                case WeaponQuality.Electric: return "tier_electric";
                case WeaponQuality.Mystic: return "tier_mystic";
                case WeaponQuality.Legendary: return "tier_legend";
                case WeaponQuality.Cosmic: return "tier_cosmic";
                case WeaponQuality.Ultimate: return "tier_ultimate";
                default: return "tier_common";
            }
        }

        private void EnsureChestHints()
        {
            if (chestBenefitText == null)
                chestBenefitText = CreateUpdatedText("Chest Quality Benefit", chestContent,
                    110f, 662f, 500f, 32f, string.Empty, 22, TextAnchor.MiddleCenter, ChestInkColor);
            if (chestNoteText == null)
                chestNoteText = CreateUpdatedText("Chest Purchase Note", chestContent,
                    110f, 750f, 500f, 34f, string.Empty, 22, TextAnchor.MiddleCenter, new Color32(125,53,22,255));
            chestBenefitText.raycastTarget = chestNoteText.raycastTarget = false;
        }

        private void RefreshChest()
        {
            var weapon = game.ChestOffer;
            var quality = game.ChestOfferQuality;
            var price = game.ChestOfferPrice;
            var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, weapon.Type);
            chestOfferIcon.sprite = GunArmyArt.GetWeaponReference(weapon.Type);
            chestOfferIcon.color = Color.white;
            NormalizeWeaponImageVisual(chestOfferIcon, weapon.Type, true);
            if (progress.Unlocked)
            {
                chestOfferIcon.enabled = chestOfferIcon.sprite != null;
                chestSilhouetteIcon.enabled = false;
            }
            else
            {
                chestOfferIcon.enabled = false;
                ShowChestWeaponSilhouette(weapon);
            }
            RefreshChestActions(price);
            GunArmyQualityFx.Bind(chestOfferIcon, weapon.Type, progress.Unlocked ? quality : WeaponQuality.Normal);
            GunArmyQualityFx.Bind(chestSilhouetteIcon, weapon.Type, progress.Unlocked ? WeaponQuality.Normal : quality);
            chestNameText.text = weapon.DisplayName;
            chestNameText.color = GunArmyProgression.RarityColor(weapon.Rarity);
            var level = progress.Unlocked ? progress.Level : 1;
            var requiredExperience = GunArmyProgression.ExperienceForNextLevel(level);
            var experience = progress.Unlocked ? progress.Experience : 0;
            chestLevelText.text = level.ToString();
            chestExperienceText.text = $"{experience}/{requiredExperience}";
            chestQualityText.text = GunArmyProgression.QualityName(quality);
            EnsureChestHints();
            chestBenefitText.text = GunArmyEconomy.OfferBenefit(quality);
            chestNoteText.text = GunArmyEconomy.OfferNote(weapon,quality,price,progress);
            chestExperienceFill.anchorMax = new Vector2(Mathf.Clamp01((float)experience / requiredExperience), 1f);
            var starCount = (int)weapon.Rarity + 1;
            for (var i = 0; i < chestStars.Length; i++)
            {
                var star = chestStars[i];
                star.enabled = i < starCount && star.sprite != null;
                var shift = (i - (starCount - 1) * .5f) * 32f / UpdatedDesignWidth;
                star.rectTransform.anchorMin = new Vector2(335f / UpdatedDesignWidth + shift,
                    star.rectTransform.anchorMin.y);
                star.rectTransform.anchorMax = new Vector2(363f / UpdatedDesignWidth + shift,
                    star.rectTransform.anchorMax.y);
            }
            var damageMultiplier = GunArmyProgression.DamageFactor(level, quality);
            // 只显示当前武器含等级和品质倍率的单座秒伤。
            var weaponDps = weapon.BaseDps * damageMultiplier;
            chestDpsText.text = GunArmyProgression.FormatDps(weaponDps);
        }

        private void RefreshChestActions(long price)
        {
            var canBuy = game.Coins >= price;
            var pending = game.IsChestMakeupAdPending;
            chestBuyButton.gameObject.SetActive(canBuy && !chestRollActive);
            chestSkipButton.gameObject.SetActive(!chestRollActive);
            chestSkipButton.interactable = !pending && !chestRollActive;
            chestMakeupButton.gameObject.SetActive(!canBuy && !chestRollActive);
            chestBuyButton.interactable = canBuy && !chestRollActive &&
                !game.ChestOfferRequiresReveal && !pending;
            var priceLabel = GunArmyProgression.FormatCoins(price);
            chestOfferText.text = priceLabel;

            var canMakeUp = game.CanMakeUpChestDifference &&
                GunArmyPlatformService.Current?.SupportsRewardedVideo == true;
            chestMakeupButton.interactable = !canBuy && canMakeUp && !pending && !chestRollActive;
            chestMakeupLabel.text = priceLabel;
        }

        private Button CreateButton(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string label,
            int fontSize,
            Color color)
        {
            var rect = CreateImage(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.highlightedColor = color * 1.18f;
            colors.pressedColor = color * 0.75f;
            colors.disabledColor = new Color(0.22f, 0.24f, 0.27f, 0.82f);
            button.colors = colors;
            CreateText("Label", rect, Vector2.zero, Vector2.one, new Vector2(14f, 8f), new Vector2(-14f, -8f),
                label, fontSize, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            return button;
        }

        private RectTransform CreateDesignArea(string name, Transform parent)
        {
            var rect = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rect.gameObject.AddComponent<GunArmyDesignArea>();
            return rect;
        }

        private Slider CreateDesignSlider(string name, RectTransform parent, float left, float top,
            float width, float height)
        {
            var rect = CreateRect(name, parent,
                new Vector2(left / 768f, 1f - (top + height) / 1360f),
                new Vector2((left + width) / 768f, 1f - top / 1360f),
                Vector2.zero, Vector2.zero);
            var background = CreateImage("Background", rect, new Vector2(0f, 0.34f),
                new Vector2(1f, 0.66f), Vector2.zero, Vector2.zero,
                new Color32(72, 70, 62, 255)).GetComponent<Image>();
            background.raycastTarget = false;
            var fillArea = CreateRect("Fill Area", rect, new Vector2(0.035f, 0.34f),
                new Vector2(0.965f, 0.66f), Vector2.zero, Vector2.zero);
            var fill = CreateImage("Fill", fillArea, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color32(255, 166, 42, 255));
            fill.GetComponent<Image>().raycastTarget = false;
            var handleArea = CreateRect("Handle Slide Area", rect, new Vector2(0.035f, 0f),
                new Vector2(0.965f, 1f), Vector2.zero, Vector2.zero);
            var handle = CreateImage("Handle", handleArea, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-13f, -13f), new Vector2(13f, 13f),
                new Color32(255, 210, 78, 255));
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        private InputField CreateInputField(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string placeholderValue,
            int fontSize)
        {
            var rect = CreateImage(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero,
                new Color(0.025f, 0.055f, 0.08f, 1f));
            var input = rect.gameObject.AddComponent<InputField>();
            var text = CreateText("Text", rect, Vector2.zero, Vector2.one, new Vector2(18f, 8f),
                new Vector2(-18f, -8f), string.Empty, fontSize, TextAnchor.MiddleLeft, FontStyle.Normal, Color.white);
            text.raycastTarget = true;
            var placeholder = CreateText("Placeholder", rect, Vector2.zero, Vector2.one, new Vector2(18f, 8f),
                new Vector2(-18f, -8f), placeholderValue, fontSize, TextAnchor.MiddleLeft, FontStyle.Italic,
                new Color(0.55f, 0.65f, 0.72f, 0.85f));
            input.textComponent = text;
            input.placeholder = placeholder;
            input.targetGraphic = rect.GetComponent<Image>();
            input.lineType = InputField.LineType.SingleLine;
            return input;
        }

        private void OnDestroy()
        {
            if (chestSilhouetteMaterial != null) Destroy(chestSilhouetteMaterial);
            if (game == null || game.NetworkClient == null) return;
            game.NetworkClient.RoomChanged -= RefreshSocialPanelIfOpen;
            game.NetworkClient.SocialChanged -= OnSocialChanged;
        }

        private static void SetHudSprite(Image image, string fileName)
        {
            if (!HudSprites.TryGetValue(fileName, out var sprite))
            {
                sprite = Resources.Load<Sprite>("GunArmyArt/UI/HUD/" + fileName);
                if (sprite != null) HudSprites[fileName] = sprite;
            }
            image.sprite = sprite;
            image.color = sprite == null ? new Color(0.09f, 0.1f, 0.1f, 0.94f) : Color.white;
        }

        private void SetWaveBannerNumber(int wave)
        {
            waveBannerText.text = wave.ToString();
            // Three digits need a narrower layout to fit between the baked characters.
            waveBannerText.rectTransform.localScale = new Vector3(wave >= 100 ? .8f : 1f, 1f, 1f);
        }

        private static Sprite LoadWaveBannerSprite()
        {
            const string resourcePath = "GunArmyArt/UI/Update20261117/WaveBanner/panel";
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;
            var sprites = Resources.LoadAll<Sprite>("GunArmyArt/UI/Update20261117/WaveBanner");
            if (sprites != null && sprites.Length > 0) return sprites[0];
            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture != null)
            {
                return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 32f);
            }
            Debug.LogError("Missing wave banner artwork: " + resourcePath);
            return null;
        }

        private static void SetHudButtonSprite(Button button, string fileName)
        {
            SetHudSprite(button.GetComponent<Image>(), fileName);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) label.text = string.Empty;
        }

        private static void SetMainInterfaceButtonSprite(Button button, Sprite sprite)
        {
            if (button == null) return;
            var image = button.GetComponent<Image>();
            image.sprite = sprite;
            image.color = sprite == null ? Color.clear : Color.white;
            image.preserveAspect = false;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.82f);
            button.colors = colors;
        }

        private static void AddMainInterfaceActionIcon(Button button, Sprite sprite, float horizontalShift = 0f)
        {
            if (button == null || sprite == null) return;

            const float iconAnchorWidth = 0.30f;
            var iconRect = CreateRect("Action Icon", button.transform,
                new Vector2(0.08f + horizontalShift, 0.18f),
                new Vector2(0.08f + iconAnchorWidth + horizontalShift, 0.82f),
                Vector2.zero, Vector2.zero);
            var icon = iconRect.gameObject.AddComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                var labelRect = label.rectTransform;
                labelRect.anchorMin = new Vector2(0.36f + horizontalShift, 0f);
                labelRect.anchorMax = new Vector2(0.98f, 1f);
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                label.alignment = TextAnchor.MiddleCenter;
            }
        }

        private static Sprite DeliveredSprite(string category, string fileName)
        {
            var key = category + "/" + fileName;
            if (!DeliverySprites.TryGetValue(key, out var sprite))
            {
                sprite = Resources.Load<Sprite>("GunArmyArt/UI/Delivery20260918/" + key);
                DeliverySprites[key] = sprite;
            }
            return sprite;
        }

        private static Sprite UpdatedSprite(string category, string fileName)
        {
            var key = "20260921/" + category + "/" + fileName;
            if (!DeliverySprites.TryGetValue(key, out var sprite))
            {
                sprite = Resources.Load<Sprite>("GunArmyArt/UI/Delivery20260921/" + category + "/" + fileName);
                DeliverySprites[key] = sprite;
            }
            return sprite;
        }

        private static Sprite FinalAdjustmentSprite(string category, string fileName)
        {
            var key = "Final20260927/" + category + "/" + fileName;
            if (!DeliverySprites.TryGetValue(key, out var sprite))
            {
                sprite = Resources.Load<Sprite>("GunArmyArt/UI/FinalAdjustments20260927/" +
                    category + "/" + fileName);
                DeliverySprites[key] = sprite;
            }
            return sprite;
        }

        private static void SetFinalImage(Image image, string category, string fileName)
        {
            if (image == null) return;
            image.sprite = FinalAdjustmentSprite(category, fileName);
            image.type = Image.Type.Simple;
            image.color = image.sprite == null ? Color.clear : Color.white;
        }

        private static void CropOfflineButtonSprite(Image image, Rect normalizedCrop)
        {
            if (image == null || image.sprite == null || image.sprite.texture == null) return;
            var texture = image.sprite.texture;
            var crop = new Rect(
                texture.width * normalizedCrop.x,
                texture.height * normalizedCrop.y,
                texture.width * normalizedCrop.width,
                texture.height * normalizedCrop.height);
            var croppedSprite = Sprite.Create(texture, crop, new Vector2(0.5f, 0.5f),
                image.sprite.pixelsPerUnit);
            croppedSprite.name = image.sprite.name + "_cropped";
            image.sprite = croppedSprite;
            image.preserveAspect = true;
        }

        private RectTransform CreateFinalImage(string name, Transform parent,
            float left, float top, float width, float height, string category, string fileName)
        {
            var rect = CreateImage(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, Color.white);
            SetFinalImage(rect.GetComponent<Image>(), category, fileName);
            return rect;
        }

        private RectTransform CreateUpdateArtworkImage(string name, Transform parent,
            float left, float top, float width, float height, Sprite updateSprite,
            string fallbackCategory, string fallbackFileName)
        {
            var rect = CreateImage(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, Color.white);
            var image = rect.GetComponent<Image>();
            image.sprite = updateSprite != null ? updateSprite : FinalAdjustmentSprite(fallbackCategory, fallbackFileName);
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.color = image.sprite == null ? Color.clear : Color.white;
            return rect;
        }

        private Button CreateFinalButton(string name, RectTransform parent,
            float left, float top, float width, float height, string label, int fontSize,
            string category, string fileName)
        {
            var button = CreateButton(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                label, fontSize, Color.white);
            SetFinalImage(button.GetComponent<Image>(), category, fileName);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.38f, 0.38f, 0.38f, 0.8f);
            button.colors = colors;
            return button;
        }

        private static void SetUpdatedImage(Image image, string category, string fileName, bool sliced = false)
        {
            if (image == null) return;
            image.sprite = UpdatedSprite(category, fileName);
            image.type = sliced && image.sprite != null && image.sprite.border != Vector4.zero
                ? Image.Type.Sliced : Image.Type.Simple;
            image.color = image.sprite == null ? Color.clear : Color.white;
        }

        private RectTransform CreateUpdatedImage(string name, Transform parent,
            float left, float top, float width, float height, string category, string fileName,
            bool sliced = false)
        {
            var rect = CreateImage(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, Color.white);
            SetUpdatedImage(rect.GetComponent<Image>(), category, fileName, sliced);
            return rect;
        }

        private Text CreateUpdatedText(string name, Transform parent, float left, float top,
            float width, float height, string value, int fontSize, TextAnchor alignment, Color color)
        {
            return CreateText(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, value, fontSize, alignment, FontStyle.Bold, color);
        }

        private Button CreateUpdatedButton(string name, RectTransform parent, float left, float top,
            float width, float height, string label, int fontSize, string category, string fileName,
            bool sliced = false)
        {
            var button = CreateButton(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                label, fontSize, Color.white);
            SetUpdatedImage(button.GetComponent<Image>(), category, fileName, sliced);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.38f, 0.38f, 0.38f, 0.8f);
            button.colors = colors;
            return button;
        }

        private static void SetDeliveredImage(Image image, string category, string fileName, bool sliced = false)
        {
            if (image == null) return;
            image.sprite = DeliveredSprite(category, fileName);
            image.type = sliced && image.sprite != null && image.sprite.border != Vector4.zero
                ? Image.Type.Sliced : Image.Type.Simple;
            image.color = image.sprite == null ? Color.clear : Color.white;
        }

        private RectTransform CreateDeliveredImage(string name, Transform parent,
            float left, float top, float width, float height, string category, string fileName,
            bool sliced = false)
        {
            var rect = CreateImage(name, parent,
                new Vector2(left / 768f, 1f - (top + height) / 1360f),
                new Vector2((left + width) / 768f, 1f - top / 1360f),
                Vector2.zero, Vector2.zero, Color.white);
            SetDeliveredImage(rect.GetComponent<Image>(), category, fileName, sliced);
            return rect;
        }

        private Text CreateDesignText(string name, Transform parent, float left, float top,
            float width, float height, string value, int fontSize, TextAnchor alignment, Color color)
        {
            return CreateText(name, parent,
                new Vector2(left / 768f, 1f - (top + height) / 1360f),
                new Vector2((left + width) / 768f, 1f - top / 1360f),
                Vector2.zero, Vector2.zero, value, fontSize, alignment, FontStyle.Bold, color);
        }

        private Button CreateDesignButton(string name, RectTransform parent, float left, float top,
            float width, float height, string label, int fontSize, string category, string fileName,
            bool sliced = false)
        {
            var button = CreateButton(name, parent,
                new Vector2(left / 768f, 1f - (top + height) / 1360f),
                new Vector2((left + width) / 768f, 1f - top / 1360f),
                label, fontSize, Color.white);
            StyleDeliveredButton(button, category, fileName, sliced);
            return button;
        }

        private static void StyleDeliveredButton(Button button, string category, string fileName, bool sliced = false)
        {
            var image = button.GetComponent<Image>();
            SetDeliveredImage(image, category, fileName, sliced);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.disabledColor = new Color(0.38f, 0.38f, 0.38f, 0.8f);
            button.colors = colors;
        }

        private RectTransform CreateImage(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            var rect = CreateRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return rect;
        }

        private Text CreateText(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            string value,
            int fontSize,
            TextAnchor alignment,
            FontStyle style,
            Color color)
        {
            var rect = CreateRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.fontStyle = style;
            text.color = color;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(16, fontSize - 10);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform CreateRect(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            var rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }
    }
}


