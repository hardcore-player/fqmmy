using System.Collections;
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

    public sealed class GunArmyUI : MonoBehaviour
    {
        private const float UpdatedDesignWidth = 720f;
        private const float UpdatedDesignHeight = 1400f;
        private static readonly Color PanelColor = new Color(0.035f, 0.065f, 0.1f, 0.94f);
        private static readonly Color AccentColor = new Color(0.12f, 0.68f, 0.9f, 1f);
        private static readonly Color ButtonColor = new Color(0.08f, 0.35f, 0.52f, 1f);
        private static readonly Color HudGoldColor = new Color(1f, 0.84f, 0.2f, 1f);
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
        private Font font;
        private RectTransform deferredUiRoot;
        private Coroutine deferredUiBuild;
        private GameObject mainPanel;
        private GameObject characterPanel;
        private GameObject collectionPanel;
        private GameObject collectionCatalogPanel;
        private GameObject weaponDetailPanel;
        private Image heroShowcase;
        private Image hudHeroPortrait;
        private Button hudCatalogButton;
        private GameObject hudPanel;
        private CanvasGroup hudInputGroup;
        private GameObject chestPanel;
        private GameObject tutorialPanel;
        private GameObject settingsPanel;
        private GameObject rebirthPanel;
        private GameObject rebirthGuidePanel;
        private float rebirthGuideTimer;
        private GameObject offlineRewardPanel;
        private GameObject campaignCompletePanel;
        private Text campaignCompleteText;
        private Text rebirthCurrentWaveText;
        private Text rebirthResetWaveText;
        private Text rebirthRewardText;
        private Text rebirthMultiplierBeforeText;
        private Text rebirthMultiplierText;
        private Text mainCoinsText;
        private Text recordText;
        private Text collectionSummaryText;
        private Text profileNameText;
        private Text profileIdText;
        private Text profileCollectionPercentText;
        private Text profileWavePercentText;
        private Text profileMaxWaveText;
        private readonly Text[] profileQualityCountTexts = new Text[3];
        private readonly Image[] profileShowcaseIcons = new Image[6];
        private readonly Image[] profileShowcaseTierIcons = new Image[6];
        private readonly Outline[] profileShowcaseOutlines = new Outline[6];
        private readonly Text[] profileShowcaseCounts = new Text[6];
        private readonly Image[] backpackCatalogIcons = new Image[9];
        private readonly Button[] backpackCatalogHits = new Button[9];
        private GameObject backpackFilterMenu;
        private GameObject backpackDetailPanel;
        private GameObject backpackDetailDismissArea;
        private Image backpackDetailIcon;
        private Text backpackDetailTitle;
        private Text backpackDetailStats;
        private Text backpackDetailStatus;
        private Button backpackDetailActionButton;
        private Image backpackDetailActionArtwork;
        private Text backpackDetailActionText;
        private int backpackDetailWeaponIndex = -1;
        private int backpackRarityFilter = -1;
        private Image profileCollectionFill;
        private Image profileWaveFill;
        private Text weaponDetailTitle;
        private Text weaponDetailLeft;
        private Text weaponDetailRight;
        private Image weaponDetailReferenceIcon;
        private bool collectionWasPaused;
        private readonly Text[] collectionWeaponTexts = new Text[WeaponCatalog.All.Length];
        private readonly Image[] collectionWeaponIcons = new Image[WeaponCatalog.All.Length];
        private readonly Image[] collectionWeaponCards = new Image[WeaponCatalog.All.Length];
        private Text coinText;
        private Text multiplierText;
        private Text shareRewardText;
        private Text killText;
        private Text waveText;
        private Text weaponText;
        private Image hudWeaponIcon;
        private bool useUpdatedMainInterface;
        private readonly Image[] artifactSlotImages = new Image[GunArmyGame.DefenseSegmentCount];
        private Text timerText;
        private GameObject bottomWaveCard;
        private GameObject bottomDpsCard;
        private Text regionText;
        private Text chestAccessText;
        private Button baseChestButton;
        private Text baseChestButtonText;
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
        private bool roomInvitePreviousInterfacePause;
        private GameObject friendRequestPanel;
        private Text friendRequestText;
        private Button friendRequestAcceptButton;
        private Button friendRequestRejectButton;
        private bool friendRequestPreviousInterfacePause;
        private string respondingFriendRequestPlayerId;
        private GameObject friendRemovalPanel;
        private Text friendRemovalText;
        private Button friendRemovalConfirmButton;
        private Button friendRemovalCancelButton;
        private bool friendRemovalPreviousInterfacePause;
        private string friendRemovalPlayerId;
        private string friendRemovalDisplayName;
        private readonly HashSet<string> sentFriendRequestPlayerIds = new HashSet<string>();
        private readonly Image[] miniMapBaseMarkers = new Image[8];
        private GameObject visitorDirectoryPanel;
        private readonly GameObject[] visitorDirectoryRows = new GameObject[7];
        private readonly Text[] visitorDirectoryTexts = new Text[7];
        private readonly Button[] visitorDirectoryButtons = new Button[7];
        private Text navigationText;
        private Text homeChestGuideText;
        private GunArmyVisitorBaseData navigationTarget;
        private Text chestCoinsText;
        private Button chestBuyButton;
        private Button chestMakeupButton;
        private Text chestMakeupLabel;
        private Button chestSkipButton;
        private Text chestOfferText;
        private Image chestOfferIcon;
        private Image chestSilhouetteIcon;
        private Image chestCardPanel;
        private Image chestCardFrame;
        private Image chestQualityRibbon;
        private Image chestClosedImage;
        private Image chestOpenImage;
        private Image chestGlowImage;
        private Text chestQualityText;
        private Text chestNameText;
        private Text chestFireRateText;
        private Text chestAttackText;
        private Text chestTraitText;
        private Text chestPriceText;
        private Material chestSilhouetteMaterial;
        private GunArmyUIReveal chestOfferReveal;
        private GunArmyUIReveal chestReveal;
        private bool chestRollActive;
        private float chestRollElapsed;
        private float chestRollNextTick;
        private int chestRollIndex;
        private int chestRollSlowTick;
        private bool chestRollRevealed;
        private GameObject waveBanner;
        private Text waveBannerText;
        private GunArmyUIReveal waveBannerReveal;
        private float waveBannerTimer;
        private int displayedWave;
        private Image tutorialArtwork;
        private Text settingsMusicButtonText;
        private Text settingsSoundButtonText;
        private Text settingsVibrationButtonText;
        private readonly Button[] deliveredSettingsButtons = new Button[4];
        private Button rebirthButton;
        private Text rebirthButtonText;
        private Text offlineCoinsText;
        private Button offlineClaimButton;
        private Button offlineDoubleClaimButton;
        private int tutorialPage;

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
            BuildChest(safeRoot);
            BuildTutorial(safeRoot);
            BuildRebirth(safeRoot);
            BuildRebirthGuide(safeRoot);
            BuildOfflineReward(safeRoot);
            BuildCampaignComplete(safeRoot);
            deferredUiBuild = StartCoroutine(BuildDeferredPanels());

            if (game.NetworkClient != null)
            {
                game.NetworkClient.RoomChanged += RefreshSocialPanelIfOpen;
                game.NetworkClient.SocialChanged += OnSocialChanged;
            }
        }

        private IEnumerator BuildDeferredPanels()
        {
            // Let the battlefield, owned guns and HUD render once before constructing pages
            // that are hidden during normal combat.
            yield return null;
            while (game != null && game.IsPriorityAssetWarmupPending) yield return null;
            if (collectionPanel == null) BuildCollection(deferredUiRoot);
            yield return null;
            if (socialPanel == null) BuildSocialPanel(deferredUiRoot);
            yield return null;
            if (friendRequestPanel == null) BuildFriendRequestPanel(deferredUiRoot);
            if (friendRemovalPanel == null) BuildFriendRemovalPanel(deferredUiRoot);
            RefreshFriendRequestPanel();
            yield return null;
            if (settingsPanel == null) BuildSettings(deferredUiRoot);
            deferredUiBuild = null;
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
            CreateBackpackPartImage("Backpack Header", panel, 0, 0f, 0f, 720f, 218f);
            CreateBackpackPartImage("Equipped Area Panel", panel, 1, 24f, 184f, 672f, 402f);
            CreateBackpackPartImage("Catalog Area Panel", panel, 2, 24f, 580f, 672f, 735f);
            CreateBackpackPartImage("Backpack Capacity Frame", panel, 4, 520f, 100f, 160f, 48f);
            CreateBackpackPartImage("Equipped Slot Label Frame", panel, 10, 70f, 205f, 184f, 48f);
            CreateBackpackPartImage("Equipped Count Frame", panel, 10, 536f, 210f, 132f, 48f);
            CreateBackpackPartImage("Catalog Section Label Frame", panel, 10, 75f, 635f, 190f, 45f);
            CreateBackpackPartImage("Catalog Label Icon", panel, 7, 78f, 630f, 42f, 42f);
            CreateBackpackPartImage("Catalog Filter Button Artwork", panel, 11,
                438f, 630f, 214f, 48f);
            CreateText("Catalog Filter Button Label", panel,
                new Vector2(0.638f, 0.516f), new Vector2(0.892f, 0.55f), Vector2.zero, Vector2.zero,
                "按星级筛选  ▼", 20, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color32(255, 238, 207, 255));
            CreateBackpackPartImage("Backpack Slot 0 Frame", panel, 3, 76f, 263f, 186f, 140f);
            CreateBackpackPartImage("Backpack Slot 1 Frame", panel, 3, 274f, 263f, 186f, 140f);
            CreateBackpackPartImage("Backpack Slot 2 Frame", panel, 3, 475f, 263f, 186f, 140f);
            CreateBackpackPartImage("Backpack Slot 3 Frame", panel, 3, 76f, 411f, 186f, 140f);
            CreateBackpackPartImage("Backpack Slot 4 Frame", panel, 3, 274f, 411f, 186f, 140f);
            CreateBackpackPartImage("Backpack Slot 5 Frame", panel, 3, 475f, 411f, 186f, 140f);
            CreateText("Backpack Title", panel, new Vector2(0.31f, 0.89f),
                new Vector2(0.69f, 0.965f), Vector2.zero, Vector2.zero, "背包", 48,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color32(72, 39, 51, 255));
            profileNameText = CreateUpdatedText("Profile Player Name", panel,
                528f, 100f, 144f, 48f, "0/40", 23, TextAnchor.MiddleCenter,
                new Color32(72, 39, 51, 255));
            profileIdText = CreateUpdatedText("Profile Player Id", panel,
                544f, 217f, 116f, 34f, "0/6", 24, TextAnchor.MiddleCenter,
                new Color32(255, 232, 199, 255));
            CreateText("Equipped Section Title", panel, new Vector2(0.13f, 0.82f),
                new Vector2(0.355f, 0.855f), Vector2.zero, Vector2.zero, "已装备法器", 24,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color32(255, 232, 199, 255));
            CreateText("Catalog Section Title", panel, new Vector2(0.16f, 0.515f),
                new Vector2(0.355f, 0.55f), Vector2.zero, Vector2.zero, "法器图鉴", 24,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Color32(255, 232, 199, 255));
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
                profileShowcaseIcons[index] = CreateImage("Profile Gun " + index, panel,
                    new Vector2((left + 20f) / 720f, 1f - (top + 116f) / 1400f),
                    new Vector2((left + 166f) / 720f, 1f - (top + 18f) / 1400f),
                    Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
                profileShowcaseIcons[index].preserveAspect = true;
                profileShowcaseIcons[index].raycastTarget = false;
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
                CreateBackpackPartImage("Backpack Catalog Cell Frame " + index, panel, 3,
                    cellX, cellY, 186f, 142f);
                backpackCatalogIcons[index] = CreateImage("Backpack Catalog Icon " + index, panel,
                    new Vector2((cellX + 22f) / 720f, 1f - (cellY + 120f) / 1400f),
                    new Vector2((cellX + 164f) / 720f, 1f - (cellY + 18f) / 1400f),
                    Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
                backpackCatalogIcons[index].preserveAspect = true;
                backpackCatalogIcons[index].raycastTarget = false;
                backpackCatalogHits[index] = CreateButton("Backpack Catalog Hit " + index, panel,
                    new Vector2((cellX + 4f) / 720f, 1f - (cellY + 138f) / 1400f),
                    new Vector2((cellX + 182f) / 720f, 1f - (cellY + 4f) / 1400f),
                    string.Empty, 16, Color.clear);
                SetTransparentHitArea(backpackCatalogHits[index]);
                var capturedCatalogIndex = index;
                backpackCatalogHits[index].onClick.AddListener(() =>
                {
                    var unlocked = 0;
                    var weaponIndex = -1;
                    for (var itemIndex = 0; itemIndex < WeaponCatalog.All.Length; itemIndex++)
                    {
                        var item = WeaponCatalog.All[itemIndex];
                        var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, item.Type);
                        if (!progress.Unlocked) continue;
                        if (unlocked == capturedCatalogIndex)
                        {
                            weaponIndex = itemIndex;
                            break;
                        }
                        unlocked++;
                    }
                    if (weaponIndex >= 0) OpenBackpackWeaponDetail(weaponIndex, cellY, cellX);
                });
            }
            var catalogHit = CreateBackpackButton("Open Weapon Catalog", panel, 70f, 842f, 215f, 54f, -1);
            catalogHit.onClick.AddListener(() =>
            {
                collectionCatalogPanel.SetActive(true);
                collectionCatalogPanel.transform.SetAsLastSibling();
            });
            collectionCatalogPanel = CreateImage("Weapon Catalog Panel", panel, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.018f, 0.025f, 0.025f, 0.99f)).gameObject;
            var catalog = (RectTransform)collectionCatalogPanel.transform;
            var catalogBackdropClose = CreateButton("Close Weapon Catalog Blank", catalog,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            catalogBackdropClose.transition = Selectable.Transition.None;
            catalogBackdropClose.onClick.AddListener(() => collectionCatalogPanel.SetActive(false));
            CreateUpdatedCroppedBackground("Catalog Background", catalog,
                "UI_Leaderboard", "bg_page", 0.115f);
            CreateUpdatedText("Weapon Catalog Title", catalog,
                116f, 26f, 330f, 68f, "法器图鉴", 34, TextAnchor.MiddleCenter,
                new Color32(255, 196, 74, 255));
            collectionSummaryText = CreateText("Collection Summary", catalog, new Vector2(0.07f, 0.77f),
                new Vector2(0.93f, 0.91f), Vector2.zero, Vector2.zero, string.Empty, 23,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color(0.9f, 0.78f, 0.38f));
            var scrollArea = CreateImage("Weapon Collection Scroll", catalog, new Vector2(0.04f, 0.075f),
                new Vector2(0.96f, 0.76f), Vector2.zero, Vector2.zero, Color.clear);
            var viewport = CreateImage("Weapon Collection Viewport", scrollArea, Vector2.zero,
                Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = CreateRect("Weapon Collection Content", viewport, new Vector2(0f, 1f),
                new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, WeaponCatalog.All.Length * 136f);
            var scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 50f;

            for (var index = 0; index < WeaponCatalog.All.Length; index++)
            {
                var card = CreateImage("Collection Weapon " + index, content,
                    new Vector2(0.02f, 1f), new Vector2(0.98f, 1f),
                    new Vector2(0f, -(index + 1) * 136f + 8f),
                    new Vector2(0f, -index * 136f - 8f), ButtonColor).GetComponent<Image>();
                SetUpdatedImage(card, "UI_Leaderboard", "row_bg");
                collectionWeaponCards[index] = card;
                var cardButton = card.gameObject.AddComponent<Button>();
                cardButton.targetGraphic = card;
                var capturedIndex = index;
                cardButton.onClick.AddListener(() => OpenWeaponDetail(capturedIndex));
                var icon = CreateImage("Weapon Icon", card.transform, new Vector2(0.165f, 0.1f),
                    new Vector2(0.295f, 0.9f), Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                collectionWeaponIcons[index] = icon;
                collectionWeaponTexts[index] = CreateText("Weapon Detail", card.transform,
                    new Vector2(0.315f, 0.06f), new Vector2(0.97f, 0.94f), Vector2.zero, Vector2.zero,
                    string.Empty, 25, TextAnchor.MiddleLeft, FontStyle.Bold, Color.white);
            }

            var closeCatalog = CreateBackpackButton("Close Weapon Catalog", catalog,
                12f, 12f, 82f, 84f, -1);
            closeCatalog.onClick.AddListener(() => collectionCatalogPanel.SetActive(false));
            BuildWeaponDetail(catalog);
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
            var filterHit = CreateBackpackButton("Catalog Star Filter", panel, 454f, 638f, 182f, 32f, -1);
            filterHit.onClick.AddListener(() =>
            {
                backpackFilterMenu.SetActive(!backpackFilterMenu.activeSelf);
            });
            BuildBackpackFilterMenu(panel);
            BuildBackpackDetail(panel);
            collectionCatalogPanel.SetActive(false);
            collectionPanel.SetActive(false);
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
                new Vector2(76f / UpdatedDesignWidth, 1f - 933f / UpdatedDesignHeight),
                new Vector2(266f / UpdatedDesignWidth, 1f - 723f / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.01f)).gameObject;
            var detailRect = (RectTransform)backpackDetailPanel.transform;
            var detailBackground = backpackDetailPanel.GetComponent<Image>();
            detailBackground.raycastTarget = true;

            var frame = CreateImage("Backpack Expanded Detail Frame", detailRect,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            frame.sprite = GunArmyArt.GetUpdate20261105BackpackPart(3);
            frame.raycastTarget = false;
            frame.type = Image.Type.Simple;

            backpackDetailIcon = CreateImage("Backpack Expanded Detail Icon", detailRect,
                new Vector2(0.055f, 0.22f), new Vector2(0.29f, 0.78f),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            backpackDetailIcon.preserveAspect = true;
            backpackDetailIcon.raycastTarget = false;
            backpackDetailIcon.gameObject.SetActive(false);
            CreateBackpackLocalPartImage("Backpack Expanded Detail Name Artwork", detailRect, 13,
                new Vector2(0.14f, 0.52f), new Vector2(0.86f, 0.64f));
            backpackDetailTitle = CreateText("Backpack Expanded Detail Title", detailRect,
                new Vector2(0.16f, 0.52f), new Vector2(0.84f, 0.64f),
                Vector2.zero, Vector2.zero, string.Empty, 15, TextAnchor.MiddleCenter,
                FontStyle.Bold, new Color32(247, 236, 224, 255));
            backpackDetailStatus = CreateText("Backpack Expanded Detail Status", detailRect,
                new Vector2(0.31f, 0.58f), new Vector2(0.91f, 0.72f),
                Vector2.zero, Vector2.zero, string.Empty, 19, TextAnchor.MiddleLeft,
                FontStyle.Bold, new Color32(113, 73, 61, 255));
            backpackDetailStats = CreateText("Backpack Expanded Detail Stats", detailRect,
                new Vector2(0.31f, 0.25f), new Vector2(0.92f, 0.58f),
                Vector2.zero, Vector2.zero, string.Empty, 18, TextAnchor.UpperLeft,
                FontStyle.Normal, new Color32(77, 58, 58, 255));
            backpackDetailStatus.gameObject.SetActive(false);
            backpackDetailStats.gameObject.SetActive(false);

            var infoArtwork = CreateBackpackLocalPartImage("Backpack Expanded Detail Info Artwork",
                detailRect, 13, new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.50f));
            CreateText("Backpack Expanded Detail Info Label", infoArtwork.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "信息", 16,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color32(247, 236, 224, 255));

            backpackDetailActionButton = CreateButton("Backpack Expanded Detail Action", detailRect,
                new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.28f), string.Empty, 18, Color.clear);
            SetTransparentHitArea(backpackDetailActionButton);
            var actionRect = (RectTransform)backpackDetailActionButton.transform;
            backpackDetailActionArtwork = CreateBackpackLocalPartImage("Backpack Expanded Detail Action Artwork",
                actionRect, 12, Vector2.zero, Vector2.one).GetComponent<Image>();
            backpackDetailActionText = CreateText("Backpack Expanded Detail Action Label", actionRect,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "装备", 16,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color32(255, 244, 212, 255));
            backpackDetailActionButton.onClick.AddListener(ApplyBackpackDetailAction);

            backpackDetailPanel.SetActive(false);
        }

        private RectTransform CreateBackpackLocalPartImage(string name, Transform parent, int part,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            var rect = CreateImage(name, parent, anchorMin, anchorMax,
                Vector2.zero, Vector2.zero, Color.white);
            var image = rect.GetComponent<Image>();
            image.sprite = GunArmyArt.GetUpdate20261105BackpackPart(part);
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.color = image.sprite == null ? Color.clear : Color.white;
            return rect;
        }

        private void SetBackpackDetailPosition(float anchorTop, float anchorLeft)
        {
            if (backpackDetailPanel == null) return;
            var top = Mathf.Clamp(anchorTop - 18f, 180f, UpdatedDesignHeight - 210f);
            var left = Mathf.Clamp(anchorLeft - 2f, 8f, UpdatedDesignWidth - 190f - 8f);
            var rect = (RectTransform)backpackDetailPanel.transform;
            rect.anchorMin = new Vector2(left / UpdatedDesignWidth,
                1f - (top + 210f) / UpdatedDesignHeight);
            rect.anchorMax = new Vector2((left + 190f) / UpdatedDesignWidth,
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
                RefreshCollection();
                RefreshBackpackDetail();
            }
        }

        private void CloseBackpackDetail()
        {
            backpackDetailWeaponIndex = -1;
            if (backpackDetailDismissArea != null) backpackDetailDismissArea.SetActive(false);
            if (backpackDetailPanel != null) backpackDetailPanel.SetActive(false);
        }

        private void BuildBackpackFilterMenu(RectTransform parent)
        {
            backpackFilterMenu = CreateImage("Backpack Star Filter Menu", parent,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0f, 0f, 0f, 0.01f)).gameObject;
            var filterRoot = (RectTransform)backpackFilterMenu.transform;
            backpackFilterMenu.GetComponent<Image>().raycastTarget = false;
            var menuImage = CreateBackpackPartImage("Backpack Star Filter Menu Artwork", filterRoot, 5,
                420f, 684f, 250f, 260f).GetComponent<Image>();
            menuImage.raycastTarget = false;
            for (var rarity = 0; rarity < 7; rarity++)
            {
                var capturedRarity = rarity;
                var rowTop = 692f + rarity * 34f;
                var rowButton = CreateButton("Filter Rarity " + (rarity + 1), filterRoot,
                    new Vector2(428f / 720f, 1f - (rowTop + 32f) / 1400f),
                    new Vector2(664f / 720f, 1f - rowTop / 1400f), string.Empty, 16, Color.clear);
                SetTransparentHitArea(rowButton);
                CreateBackpackPartImage("Filter Star Icon " + rarity, filterRoot, 8,
                    432f, rowTop + 4f, 24f, 24f);
                CreateText("Filter Star Label " + rarity, rowButton.transform,
                    Vector2.zero, Vector2.one, new Vector2(30f, 0f), new Vector2(-4f, 0f),
                    new string('★', 7 - rarity), 17, TextAnchor.MiddleLeft, FontStyle.Bold,
                    new Color32(104, 72, 67, 255));
                rowButton.onClick.AddListener(() =>
                {
                    backpackRarityFilter = capturedRarity;
                    backpackFilterMenu.SetActive(false);
                    ApplyBackpackRarityFilter();
                });
            }
            backpackFilterMenu.SetActive(false);
        }

        private void ApplyBackpackRarityFilter()
        {
            if (collectionWeaponCards == null) return;
            for (var index = 0; index < WeaponCatalog.All.Length; index++)
                collectionWeaponCards[index].gameObject.SetActive(backpackRarityFilter < 0 ||
                    (int)WeaponCatalog.All[index].Rarity == backpackRarityFilter);
            var catalogSlot = 0;
            for (var index = 0; index < WeaponCatalog.All.Length && catalogSlot < backpackCatalogIcons.Length; index++)
            {
                var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection,
                    WeaponCatalog.All[index].Type);
                if (!progress.Unlocked) continue;
                backpackCatalogIcons[catalogSlot].gameObject.SetActive(backpackRarityFilter < 0 ||
                    (int)WeaponCatalog.All[index].Rarity == backpackRarityFilter);
                catalogSlot++;
            }
            for (; catalogSlot < backpackCatalogIcons.Length; catalogSlot++)
                backpackCatalogIcons[catalogSlot].gameObject.SetActive(false);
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
            weaponDetailPanel = CreateImage("Weapon Detail Panel", parent, new Vector2(0.035f, 0.105f),
                new Vector2(0.965f, 0.88f), Vector2.zero, Vector2.zero,
                new Color(0.018f, 0.045f, 0.07f, 0.995f)).gameObject;
            var backdropClose = CreateButton("Close Weapon Detail Blank", (RectTransform)weaponDetailPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(() => weaponDetailPanel.SetActive(false));
            SetDeliveredImage(weaponDetailPanel.GetComponent<Image>(), "UI_Leaderboard", "bg_page", true);
            var panel = (RectTransform)weaponDetailPanel.transform;
            weaponDetailTitle = CreateText("Weapon Detail Title", panel, new Vector2(0.06f, 0.86f),
                new Vector2(0.94f, 0.97f), Vector2.zero, Vector2.zero, string.Empty, 38,
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            weaponDetailLeft = CreateText("Weapon Detail Left", panel, new Vector2(0.06f, 0.14f),
                new Vector2(0.49f, 0.34f), Vector2.zero, Vector2.zero, string.Empty, 22,
                TextAnchor.UpperLeft, FontStyle.Normal, Color.white);
            weaponDetailRight = CreateText("Weapon Detail Right", panel, new Vector2(0.51f, 0.14f),
                new Vector2(0.94f, 0.34f), Vector2.zero, Vector2.zero, string.Empty, 22,
                TextAnchor.UpperLeft, FontStyle.Normal, Color.white);
            weaponDetailReferenceIcon = CreateImage("Weapon Reference", panel, new Vector2(0.27f, 0.36f),
                new Vector2(0.73f, 0.76f), Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            weaponDetailReferenceIcon.preserveAspect = true;
            weaponDetailReferenceIcon.raycastTarget = false;
            var closeButton = CreateButton("Close Weapon Detail", panel, new Vector2(0.25f, 0.025f),
                new Vector2(0.75f, 0.115f), "返回资料页", 28, AccentColor);
            closeButton.onClick.AddListener(() => weaponDetailPanel.SetActive(false));
            weaponDetailPanel.SetActive(false);
        }

        private void OpenWeaponDetail(int weaponIndex)
        {
            var weapon = WeaponCatalog.All[weaponIndex];
            weaponDetailReferenceIcon.sprite = GunArmyArt.GetWeaponReference(weapon.Type);
            weaponDetailReferenceIcon.enabled = weaponDetailReferenceIcon.sprite != null;
            NormalizeWeaponImageVisual(weaponDetailReferenceIcon, weapon.Type, false);
            var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, weapon.Type);
            var defenseSegment = game.GetDeployedDefenseSegment(weapon.Type);
            weaponDetailTitle.text = defenseSegment >= 0
                ? $"{weapon.DisplayName} · 防线第{defenseSegment + 1}段"
                : $"{weapon.DisplayName} · {(progress.Unlocked ? "未部署" : "未解锁")}";
            var left = string.Empty;
            var count = 0;
            for (var index = 0; index < game.SaveData.Turrets.Count; index++)
            {
                var turret = game.SaveData.Turrets[index];
                if (turret.Type != weapon.Type) continue;
                if (defenseSegment < 0) break;
                var multiplier = Mathf.Pow(2f, Mathf.Max(0, progress.Level - 1)) *
                    GunArmyProgression.QualityMultiplier(turret.Quality);
                var line = $"防线第{defenseSegment + 1}段  {GunArmyProgression.RarityName(weapon.Rarity)}  稀有度：{GunArmyProgression.QualityName(turret.Quality)}  秒伤 {weapon.BaseDps * multiplier:0.#}\n";
                left += line;
                count++;
            }
            if (count == 0) left = game.SaveData.Turrets.Exists(item => item.Type == weapon.Type)
                ? "已解锁，但当前秒伤未进入前六。"
                : "尚未解锁这种法器。\n从基地宝箱获得后会按秒伤自动部署。";
            weaponDetailLeft.text = left;
            weaponDetailRight.text =
                $"基础射速 {1f / weapon.FireInterval:0.##}/秒\n" +
                $"单弹伤害 {weapon.Damage:0.#} × {weapon.ProjectileCount}\n" +
                $"基础秒伤 {weapon.BaseDps:0.#}  售价 {GunArmyProgression.FormatCoins(weapon.BasePrice)}金币";
            weaponDetailPanel.SetActive(true);
            game.Feedback.Play(GunArmySound.Click);
        }

        private void OpenBackpackWeaponDetail(int weaponIndex, float anchorTop, float anchorLeft)
        {
            if (backpackDetailPanel == null || weaponIndex < 0 || weaponIndex >= WeaponCatalog.All.Length)
                return;
            if (backpackFilterMenu != null) backpackFilterMenu.SetActive(false);
            backpackDetailWeaponIndex = weaponIndex;
            SetBackpackDetailPosition(anchorTop, anchorLeft);
            if (backpackDetailDismissArea != null) backpackDetailDismissArea.SetActive(true);
            backpackDetailPanel.SetActive(true);
            backpackDetailPanel.transform.SetAsLastSibling();
            RefreshBackpackDetail();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void OpenCollection()
        {
            EnsureCollectionBuilt();
            collectionWasPaused = game.IsInterfacePaused;
            game.SetInterfacePaused(true);
            SetGameplayHudInputEnabled(false);
            collectionCatalogPanel.SetActive(false);
            collectionPanel.transform.SetAsLastSibling();
            collectionPanel.SetActive(true);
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
            weaponDetailPanel.SetActive(false);
            CloseBackpackDetail();
            collectionCatalogPanel.SetActive(false);
            collectionPanel.SetActive(false);
            SetGameplayHudInputEnabled(true);
            game.SetInterfacePaused(collectionWasPaused);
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

            var updatedMainInterface = CreateImage("1105 Updated Main Interface", panel,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            var updatedMainImage = updatedMainInterface.GetComponent<Image>();
            updatedMainImage.sprite = GunArmyArt.Update20261105MainInterface;
            updatedMainImage.color = updatedMainImage.sprite == null ? Color.clear : Color.white;
            updatedMainImage.raycastTarget = false;
            updatedMainInterface.SetAsFirstSibling();
            useUpdatedMainInterface = updatedMainImage.sprite != null;
            if (!useUpdatedMainInterface)
            {
                Debug.LogError("Updated main interface could not be loaded. Expected Resources path: GunArmyArt/UI/Update20261105/MainInterface/main_interface_1104");
            }

            CreateArtifactSlotImages(panel);

            // The updated main-interface artwork contains the settings gear, so its
            // click target must be layered above the non-interactive background.
            var settingsHotspot = CreateButton("HUD Settings", panel,
                new Vector2(0.022f, 0.855f), new Vector2(0.125f, 0.906f),
                string.Empty, 20, Color.clear);
            var settingsHotspotImage = settingsHotspot.GetComponent<Image>();
            settingsHotspotImage.raycastTarget = true;
            var settingsHotspotLabel = settingsHotspot.GetComponentInChildren<Text>();
            if (settingsHotspotLabel != null) settingsHotspotLabel.raycastTarget = false;
            settingsHotspot.onClick.AddListener(OpenSettings);
            settingsHotspot.gameObject.SetActive(useUpdatedMainInterface);

            hudHeroPortrait = CreateImage("HUD Profile", panel, new Vector2(0.026f, 0.884f), new Vector2(0.220444f, 0.984f),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            SetHudSprite(hudHeroPortrait, "icon_avatar");
            var profileButton = hudHeroPortrait.gameObject.AddComponent<Button>();
            profileButton.targetGraphic = hudHeroPortrait;
            profileButton.onClick.AddListener(OpenCollection);
            hudHeroPortrait.gameObject.SetActive(false);
            var statPanel = CreateImage("HUD Stat Panel", panel, Vector2.zero,
                Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            var statPanelImage = statPanel.GetComponent<Image>();
            statPanelImage.sprite = null;
            statPanelImage.color = Color.clear;
            statPanelImage.raycastTarget = false;
            // The delivered information-bar sprite already contains the four icons and their
            // 2x2 frames. Only the live values below are layered over this single image.
            // Match the text regions to the widened 2x2 information-bar cells.
            waveText = CreateText("Wave", statPanel, new Vector2(0.13f, 0.955f), new Vector2(0.305f, 0.991f),
                Vector2.zero, Vector2.zero, string.Empty, 18, TextAnchor.MiddleCenter, FontStyle.Bold, HudGoldColor);
            coinText = CreateText("Coins", statPanel, new Vector2(0.43f, 0.955f), new Vector2(0.56f, 0.991f),
                Vector2.zero, Vector2.zero, string.Empty, 18, TextAnchor.MiddleCenter, FontStyle.Bold, HudGoldColor);
            multiplierText = CreateText("Multiplier", statPanel, new Vector2(0.13f, 0.915f), new Vector2(0.305f, 0.951f),
                Vector2.zero, Vector2.zero, string.Empty, 18, TextAnchor.MiddleCenter, FontStyle.Bold, HudGoldColor);
            weaponText = CreateText("Total 秒伤", statPanel, new Vector2(0.43f, 0.915f), new Vector2(0.56f, 0.951f),
                Vector2.zero, Vector2.zero, string.Empty, 18, TextAnchor.MiddleCenter, FontStyle.Bold, HudGoldColor);
            foreach (var hudValueText in new[] { waveText, coinText, multiplierText, weaponText })
            {
                hudValueText.alignment = TextAnchor.MiddleCenter;
                hudValueText.horizontalOverflow = HorizontalWrapMode.Overflow;
                hudValueText.verticalOverflow = VerticalWrapMode.Truncate;
                hudValueText.resizeTextForBestFit = false;
            }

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

            hudCatalogButton = CreateButton("HUD Catalog", panel, new Vector2(0.067f, 0.050f),
                new Vector2(0.250f, 0.130f), "图鉴", 25, Color.white);
            if (useUpdatedMainInterface)
            {
                MakeUpdatedMainInterfaceHotspot(hudCatalogButton);
                var catalogLabel = hudCatalogButton.GetComponentInChildren<Text>();
                if (catalogLabel != null) catalogLabel.gameObject.SetActive(false);
            }
            else
            {
                SetMainInterfaceButtonSprite(hudCatalogButton, GunArmyArt.MainInterfaceCatalogButton);
                AddMainInterfaceActionIcon(hudCatalogButton, GunArmyArt.MainInterfaceCatalogIcon, 0.30f / 6f);
            }
            hudCatalogButton.onClick.AddListener(OpenCollection);

            baseChestButton = CreateButton("Open Home Chest", panel, new Vector2(0.390f, 0.055f),
                new Vector2(0.610f, 0.190f), "开箱", 25, Color.white);
            if (useUpdatedMainInterface) MakeUpdatedMainInterfaceHotspot(baseChestButton);
            else SetMainInterfaceButtonSprite(baseChestButton, GunArmyArt.MainInterfaceOpenBoxButton);
            var baseChestHotspot = baseChestButton.GetComponent<Image>();
            baseChestHotspot.raycastTarget = true;
            baseChestButtonText = baseChestButton.GetComponentInChildren<Text>();
            baseChestButtonText.raycastTarget = false;
            baseChestButtonText.gameObject.SetActive(!useUpdatedMainInterface);
            baseChestButton.onClick.AddListener(OpenHomeChest);

            rebirthButton = CreateButton("HUD Rebirth", panel, new Vector2(0.750f, 0.050f),
                new Vector2(0.940f, 0.130f), string.Empty, 20, Color.white);
            if (useUpdatedMainInterface)
            {
                MakeUpdatedMainInterfaceHotspot(rebirthButton);
            }
            else
            {
                SetMainInterfaceButtonSprite(rebirthButton, GunArmyArt.MainInterfaceRebirthButton);
                AddMainInterfaceActionIcon(rebirthButton, GunArmyArt.MainInterfaceRebirthIcon);
            }
            rebirthButtonText = rebirthButton.GetComponentInChildren<Text>();
            rebirthButtonText.gameObject.SetActive(!useUpdatedMainInterface);
            rebirthButton.onClick.AddListener(OpenRebirth);

            waveBanner = CreateImage("Wave Banner", panel, new Vector2(0.18f, 0.56f), new Vector2(0.82f, 0.78f),
                Vector2.zero, Vector2.zero, Color.white).gameObject;
            var waveBannerImage = waveBanner.GetComponent<Image>();
            waveBannerImage.sprite = LoadWaveBannerSprite();
            // Use the supplied artwork as-is: it already contains the black fill and frame.
            waveBannerImage.type = Image.Type.Simple;
            waveBannerImage.preserveAspect = false;
            waveBannerImage.color = waveBannerImage.sprite == null ? Color.black : Color.white;
            waveBannerImage.raycastTarget = false;
            waveBannerText = CreateText("Wave Banner Text", waveBanner.transform, Vector2.zero, Vector2.one,
                new Vector2(34f, 24f), new Vector2(-34f, -24f), string.Empty, 38,
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            waveBannerText.raycastTarget = false;
            waveBannerReveal = waveBanner.AddComponent<GunArmyUIReveal>();
            waveBanner.SetActive(false);

            // The battle HUD uses one consistent gold treatment. This also covers
            // runtime-only labels such as rebirth and the selected turret detail.
            foreach (var hudText in hudPanel.GetComponentsInChildren<Text>(true))
            {
                hudText.color = HudGoldColor;
            }
            waveBannerText.color = Color.white;
        }

        private void CreateArtifactSlotImages(RectTransform panel)
        {
            var slotCenters = new[] { 0.105f, 0.265f, 0.425f, 0.585f, 0.745f, 0.905f };
            for (var index = 0; index < artifactSlotImages.Length; index++)
            {
                var slot = CreateImage("Artifact Slot " + (index + 1), panel,
                    new Vector2(slotCenters[index] - 0.055f, 0.245f),
                    new Vector2(slotCenters[index] + 0.055f, 0.345f),
                    Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
                slot.sprite = GunArmyArt.Update20261105ArtifactSword;
                slot.preserveAspect = true;
                slot.raycastTarget = false;
                slot.enabled = false;
                artifactSlotImages[index] = slot;
            }
        }

        private void RefreshArtifactSlots()
        {
            if (game == null) return;
            for (var index = 0; index < artifactSlotImages.Length; index++)
            {
                var slot = artifactSlotImages[index];
                if (slot == null) continue;
                slot.sprite = GunArmyArt.Update20261105ArtifactSword;
                slot.enabled = slot.sprite != null && game.TryGetDeployedWeapon(index, out _);
            }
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
            homeChestGuideText = CreateText("Home Chest Guide", panel, new Vector2(0.23f, 0.61f),
                new Vector2(0.77f, 0.655f), Vector2.zero, Vector2.zero, string.Empty, 26,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Color(1f, 0.76f, 0.24f));
            homeChestGuideText.gameObject.SetActive(false);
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
            visitorDirectoryPanel.SetActive(false);
        }

        private void OpenVisitorDirectory()
        {
            game.SetInterfacePaused(true);
            RefreshVisitorDirectory();
            visitorDirectoryPanel.SetActive(true);
            game.Feedback.Play(GunArmySound.Click);
        }

        private void CloseVisitorDirectory()
        {
            visitorDirectoryPanel.SetActive(false);
            game.SetInterfacePaused(false);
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
            visitorDirectoryPanel.SetActive(false);
            game.SetInterfacePaused(false);
            game.Feedback.Play(GunArmySound.Click);
        }

        private void ReturnHomeBase()
        {
            if (game.ReturnPlayerToBase())
            {
                navigationTarget = null;
                visitorDirectoryPanel.SetActive(false);
                game.SetInterfacePaused(false);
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
            visitorProfilePanel.SetActive(false);
        }

        private void OpenVisitorProfile()
        {
            selectedVisitorBase = game.NearestVisitorBase;
            if (selectedVisitorBase == null)
            {
                return;
            }

            game.SetInterfacePaused(true);
            RefreshVisitorProfile();
            visitorProfilePanel.SetActive(true);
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
            visitorProfilePanel.SetActive(false);
            selectedVisitorBase = null;
            game.SetInterfacePaused(false);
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

            socialPanel.SetActive(false);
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
            friendRequestPanel.SetActive(false);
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
            friendRemovalPanel.SetActive(false);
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
            roomInvitePanel.SetActive(false);
        }

        private void OpenSocialPanel()
        {
            EnsureSocialBuilt();
            game.SetInterfacePaused(true);
            socialPanel.SetActive(true);
            socialPanel.transform.SetAsLastSibling();
            RefreshSocialPanel();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void CloseSocialPanel()
        {
            socialPanel.SetActive(false);
            game.SetInterfacePaused(false);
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
                    friendRequestPanel.SetActive(false);
                    game.SetInterfacePaused(friendRequestPreviousInterfacePause);
                }
                return;
            }

            if (friendRequestPanel == null) return;

            var request = requests[0];
            if (!friendRequestPanel.activeSelf)
                friendRequestPreviousInterfacePause = game.IsInterfacePaused;
            if (!string.IsNullOrEmpty(respondingFriendRequestPlayerId) &&
                respondingFriendRequestPlayerId != request.playerId)
                respondingFriendRequestPlayerId = string.Empty;
            var responding = respondingFriendRequestPlayerId == request.playerId;
            friendRequestText.text = responding
                ? $"正在处理 {request.displayName} 的好友申请……"
                : $"{request.displayName} 请求添加你为好友";
            friendRequestAcceptButton.interactable = !responding;
            friendRequestRejectButton.interactable = !responding;
            game.SetInterfacePaused(true);
            friendRequestPanel.SetActive(true);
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
            friendRemovalPreviousInterfacePause = game.IsInterfacePaused;
            friendRemovalText.text = $"确定删除好友 {friendRemovalDisplayName} 吗？";
            friendRemovalConfirmButton.interactable = true;
            friendRemovalCancelButton.interactable = true;
            game.SetInterfacePaused(true);
            friendRemovalPanel.SetActive(true);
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
            friendRemovalPanel.SetActive(false);
            friendRemovalPlayerId = string.Empty;
            friendRemovalDisplayName = string.Empty;
            game.SetInterfacePaused(friendRemovalPreviousInterfacePause);
            RefreshSocialPanelIfOpen();
            if (visitorProfilePanel != null && visitorProfilePanel.activeSelf) RefreshVisitorProfile();
        }

        private void DismissFriendRequest()
        {
            if (friendRequestPanel == null || !friendRequestPanel.activeSelf) return;
            friendRequestPanel.SetActive(false);
            game.SetInterfacePaused(friendRequestPreviousInterfacePause);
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
                if (!roomInvitePanel.activeSelf)
                    roomInvitePreviousInterfacePause = game.IsInterfacePaused;
                roomInviteText.text = $"{invite.inviterDisplayName} 邀请你加入\n{invite.roomId}\n\n" +
                    "加入后自动分配空闲基地，个人进度保持不变。";
                game.SetInterfacePaused(true);
                roomInvitePanel.SetActive(true);
                roomInvitePanel.transform.SetAsLastSibling();
            }
            else if (roomInvitePanel.activeSelf)
            {
                roomInvitePanel.SetActive(false);
                game.SetInterfacePaused(roomInvitePreviousInterfacePause);
            }
            RefreshSocialPanelIfOpen();
        }

        private void DismissRoomInvite()
        {
            if (roomInvitePanel == null || !roomInvitePanel.activeSelf) return;
            roomInvitePanel.SetActive(false);
            game.SetInterfacePaused(roomInvitePreviousInterfacePause);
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
            var panel = CreateDesignArea("Chest Design Area", chestPanel.transform);
            chestReveal = chestPanel.AddComponent<GunArmyUIReveal>();
            chestCardPanel = CreateUpdatedImage("Chest Card Panel", panel, 60f, 210f, 600f, 479f,
                "UI_OpenChest", "card_panel").GetComponent<Image>();
            chestCardFrame = CreateUpdatedImage("Chest Card Frame", panel, 60f, 210f, 600f, 479f,
                "UI_OpenChest", "card_frame").GetComponent<Image>();
            chestQualityRibbon = CreateUpdatedImage("Chest Quality Ribbon", panel, 100f, 196f, 165f, 58f,
                "UI_OpenChest", "quality_ribbon").GetComponent<Image>();
            chestQualityText = CreateUpdatedText("Chest Quality", panel, 110f, 200f, 145f, 48f,
                string.Empty, 25, TextAnchor.MiddleCenter, Color.white);
            chestNameText = CreateUpdatedText("Chest Weapon Name", panel, 250f, 250f, 310f, 58f,
                string.Empty, 29, TextAnchor.MiddleCenter, Color.white);
            chestOfferIcon = CreateImage("Chest Weapon Color", panel, new Vector2(0.19f, 0.65f),
                new Vector2(0.86f, 0.77f), Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            chestOfferIcon.preserveAspect = true;
            chestOfferIcon.raycastTarget = false;
            chestSilhouetteIcon = CreateImage("Chest Weapon Silhouette", panel, new Vector2(0.19f, 0.65f),
                new Vector2(0.86f, 0.77f), Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            chestSilhouetteIcon.preserveAspect = true;
            chestSilhouetteIcon.raycastTarget = false;
            var glowShader = Resources.Load<Shader>("GunArmyArt/UI/Delivery20260918/UI_OuterGlow");
            if (glowShader != null)
            {
                chestSilhouetteMaterial = new Material(glowShader) { hideFlags = HideFlags.DontSave };
                chestSilhouetteIcon.material = chestSilhouetteMaterial;
            }
            chestFireRateText = CreateUpdatedText("Chest Fire Rate", panel, 145f, 500f, 195f, 48f,
                string.Empty, 25, TextAnchor.MiddleCenter, Color.white);
            chestAttackText = CreateUpdatedText("Chest Attack", panel, 380f, 500f, 195f, 48f,
                string.Empty, 25, TextAnchor.MiddleCenter, Color.white);
            chestTraitText = CreateUpdatedText("Chest Trait", panel, 180f, 550f, 360f, 34f,
                string.Empty, 23, TextAnchor.MiddleCenter, Color.white);
            CreateUpdatedImage("Chest Price Coin", panel, 236f, 592f, 38f, 38f,
                "UI_Common/Assets", "coin_big");
            chestPriceText = CreateUpdatedText("Chest Price", panel, 280f, 586f, 235f, 50f,
                string.Empty, 26, TextAnchor.MiddleLeft, new Color32(255, 210, 78, 255));
            chestClosedImage = CreateUpdatedImage("Chest Closed", panel, 254f, 772f, 212f, 177f,
                "UI_OpenChest", "chest_closed").GetComponent<Image>();
            chestOpenImage = CreateUpdatedImage("Chest Open", panel, 244f, 752f, 232f, 214f,
                "UI_OpenChest", "chest_open_full").GetComponent<Image>();
            chestGlowImage = CreateUpdatedImage("Chest Glow", panel, 246f, 754f, 228f, 212f,
                "UI_OpenChest", "fx_chest_glow").GetComponent<Image>();
            chestClosedImage.raycastTarget = true;
            chestOpenImage.raycastTarget = true;
            chestGlowImage.raycastTarget = false;
            chestCoinsText = CreateUpdatedText("Chest Coins", panel, 190f, 112f, 440f, 44f,
                string.Empty, 26, TextAnchor.MiddleLeft, new Color32(255, 210, 78, 255));
            var closeChestButton = CreateButton("Close Chest", panel,
                new Vector2(18f / 720f, 1f - 100f / 1400f),
                new Vector2(103f / 720f, 1f - 15f / 1400f), string.Empty, 22, Color.white);
            SetUpdatedImage(closeChestButton.GetComponent<Image>(), "UI_Common/Buttons", "btn_close");
            closeChestButton.onClick.AddListener(game.CloseChest);

            chestBuyButton = CreateButton("Chest Offer", panel, new Vector2(0.09f, 0.187f),
                new Vector2(0.48f, 0.277f), "购买", 31, Color.white);
            SetUpdatedImage(chestBuyButton.GetComponent<Image>(), "UI_OpenChest", "btn_buy");
            chestOfferText = chestBuyButton.GetComponentInChildren<Text>();
            chestOfferReveal = chestBuyButton.gameObject.AddComponent<GunArmyUIReveal>();
            chestBuyButton.onClick.AddListener(game.BuyChestOffer);

            chestMakeupButton = CreateFinalButton("Chest Makeup Difference", panel,
                200f, 1110f, 320f, 280f, string.Empty, 1,
                "Common", "btn_makeup_difference");
            var chestMakeupImage = chestMakeupButton.GetComponent<Image>();
            if (chestMakeupImage.sprite != null && chestMakeupImage.sprite.texture != null)
            {
                var texture = chestMakeupImage.sprite.texture;
                var croppedRect = new Rect(
                    texture.width * (210f / 1360f), texture.height * (30f / 1024f),
                    texture.width * (940f / 1360f), texture.height * (970f / 1024f));
                var croppedSprite = Sprite.Create(texture, croppedRect, new Vector2(0.5f, 0.5f),
                    chestMakeupImage.sprite.pixelsPerUnit);
                croppedSprite.name = "btn_makeup_difference_cropped";
                chestMakeupImage.sprite = croppedSprite;
            }
            chestMakeupImage.preserveAspect = true;
            chestMakeupLabel = chestMakeupButton.GetComponentInChildren<Text>();
            chestMakeupButton.onClick.AddListener(game.WatchAdToMakeUpChestDifference);

            chestSkipButton = CreateButton("Skip Chest", panel, new Vector2(0.52f, 0.187f),
                new Vector2(0.91f, 0.277f), "跳过", 31, Color.white);
            SetUpdatedImage(chestSkipButton.GetComponent<Image>(), "UI_OpenChest", "btn_skip");
            chestSkipButton.onClick.AddListener(game.SkipChestOffer);
        }

        private void BuildTutorial(RectTransform parent)
        {
            tutorialPanel = CreateImage("Tutorial Panel", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0f, 0f, 0f, 0.92f)).gameObject;
            var backdropClose = CreateButton("Close Tutorial Blank", (RectTransform)tutorialPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(game.CompleteTutorial);
            var panel = CreateDesignArea("Tutorial Design Area", tutorialPanel.transform);
            tutorialArtwork = CreateTutorialImage("Tutorial Page Artwork", panel,
                20f, 220f, 680f, 903f, "tutorial_page_1").GetComponent<Image>();
            tutorialArtwork.raycastTarget = false;
            var closeButton = CreateButton("Close Tutorial", panel,
                new Vector2(590f / UpdatedDesignWidth, 1f - (254f + 72f) / UpdatedDesignHeight),
                new Vector2((590f + 72f) / UpdatedDesignWidth, 1f - 254f / UpdatedDesignHeight),
                string.Empty, 20, Color.clear);
            closeButton.transition = Selectable.Transition.None;
            closeButton.onClick.AddListener(game.CompleteTutorial);
            var nextButton = CreateButton("Tutorial Next", panel,
                new Vector2(185f / UpdatedDesignWidth, 1f - (950f + 108f) / UpdatedDesignHeight),
                new Vector2((185f + 350f) / UpdatedDesignWidth, 1f - 950f / UpdatedDesignHeight),
                string.Empty, 28, Color.clear);
            nextButton.transition = Selectable.Transition.None;
            nextButton.onClick.AddListener(AdvanceTutorial);
            tutorialPanel.SetActive(false);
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
            settingsBackground.SetAsFirstSibling();
            var closeButton = CreateButton("Close Settings", panel,
                new Vector2(627f / UpdatedDesignWidth, 1f - (450.15f + 62f) / UpdatedDesignHeight),
                new Vector2((627f + 62f) / UpdatedDesignWidth, 1f - 450.15f / UpdatedDesignHeight),
                string.Empty, 22, Color.white);
            var closeButtonImage = closeButton.GetComponent<Image>();
            closeButtonImage.sprite = GunArmyArt.Update20261105SettingsClose;
            closeButtonImage.type = Image.Type.Simple;
            closeButtonImage.preserveAspect = true;
            closeButtonImage.color = closeButtonImage.sprite == null ? Color.clear : Color.white;
            closeButton.onClick.AddListener(CloseSettings);
            var rows = new[] { 568.15f, 673.15f, 778.15f };
            var buttonNames = new[] { "Music Toggle", "Settings Sound Toggle",
                "Settings Vibration Toggle" };
            for (var index = 0; index < rows.Length; index++)
            {
                var rowTop = rows[index];
                deliveredSettingsButtons[index] = CreateButton(
                    buttonNames[index], panel,
                    new Vector2(500f / UpdatedDesignWidth,
                        1f - (rowTop + 92f) / UpdatedDesignHeight),
                    new Vector2(675f / UpdatedDesignWidth,
                        1f - (rowTop - 8f) / UpdatedDesignHeight),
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
            settingsPanel.SetActive(false);
        }

        private void OpenSettings()
        {
            EnsureSettingsBuilt();
            if (settingsPanel == null || settingsPanel.activeSelf) return;
            settingsPanel.SetActive(true);
            settingsPanel.transform.SetAsLastSibling();
            RefreshSettingsLabels();
            game.Feedback.Play(GunArmySound.Click);
        }

        private void CloseSettings()
        {
            if (settingsPanel == null || !settingsPanel.activeSelf) return;
            game.SaveAudioVolumes();
            settingsPanel.SetActive(false);
            game.Feedback.Play(GunArmySound.Click);
        }

        private void RefreshSettingsLabels()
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
        }

        private static string SettingsToggleSpriteName(bool enabled)
        {
            return enabled ? "toggle_on" : "toggle_off";
        }

        private void BuildRebirth(RectTransform parent)
        {
            rebirthPanel = CreateImage("Rebirth Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.035f, 0.97f)).gameObject;
            var backdropClose = CreateButton("Close Rebirth Blank", (RectTransform)rebirthPanel.transform,
                Vector2.zero, Vector2.one, string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(CloseRebirth);
            var panel = CreateDesignArea("Rebirth Design Area", rebirthPanel.transform);
            CreateUpdateArtworkImage("Rebirth Background", panel, 20f, 220f, 680f, 903f,
                GunArmyArt.Update20261105Rebirth, "Rebirth", "panel");
            var valueColor = new Color32(244, 213, 178, 255);
            rebirthCurrentWaveText = CreateUpdatedText("Rebirth Current Wave", panel,
                210f, 440f, 105f, 58f, string.Empty, 27, TextAnchor.MiddleCenter, valueColor);
            rebirthResetWaveText = CreateUpdatedText("Rebirth Reset Wave", panel,
                510f, 440f, 105f, 58f, string.Empty, 30, TextAnchor.MiddleCenter, valueColor);
            rebirthRewardText = CreateUpdatedText("Rebirth Reward", panel,
                300f, 543f, 205f, 58f, string.Empty, 30, TextAnchor.MiddleCenter, valueColor);
            rebirthMultiplierBeforeText = CreateUpdatedText("Rebirth Multiplier Before", panel,
                300f, 646f, 125f, 58f, string.Empty, 29, TextAnchor.MiddleCenter, valueColor);
            rebirthMultiplierText = CreateUpdatedText("Rebirth Multiplier", panel,
                435f, 646f, 180f, 58f, string.Empty, 29, TextAnchor.MiddleCenter, valueColor);

            var closeButton = CreateButton("Close Rebirth", panel,
                new Vector2(600f / UpdatedDesignWidth, 1f - 315f / UpdatedDesignHeight),
                new Vector2(700f / UpdatedDesignWidth, 1f - 220f / UpdatedDesignHeight),
                string.Empty, 1, Color.clear);
            closeButton.transition = Selectable.Transition.None;
            closeButton.onClick.AddListener(CloseRebirth);

            var confirmButton = CreateButton("Confirm Rebirth", panel,
                new Vector2(70f / UpdatedDesignWidth, 1f - 1055f / UpdatedDesignHeight),
                new Vector2(345f / UpdatedDesignWidth, 1f - 930f / UpdatedDesignHeight),
                string.Empty, 1, Color.clear);
            confirmButton.transition = Selectable.Transition.None;
            confirmButton.onClick.AddListener(ConfirmRebirth);
            var cancelButton = CreateButton("Cancel Rebirth", panel,
                new Vector2(375f / UpdatedDesignWidth, 1f - 1055f / UpdatedDesignHeight),
                new Vector2(650f / UpdatedDesignWidth, 1f - 930f / UpdatedDesignHeight),
                string.Empty, 1, Color.clear);
            cancelButton.transition = Selectable.Transition.None;
            cancelButton.onClick.AddListener(CloseRebirth);
            rebirthPanel.SetActive(false);
        }

        private void BuildRebirthGuide(RectTransform parent)
        {
            rebirthGuidePanel = CreateImage("Rebirth Guide Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.clear).gameObject;
            rebirthGuidePanel.GetComponent<Image>().raycastTarget = false;
            var panel = CreateDesignArea("Rebirth Guide Design Area", rebirthGuidePanel.transform);
            var dismissArea = CreateButton("Dismiss Rebirth Guide", panel, Vector2.zero, Vector2.one,
                string.Empty, 1, Color.clear);
            dismissArea.transition = Selectable.Transition.None;
            dismissArea.onClick.AddListener(DismissRebirthGuide);
            var card = CreateFinalImage("Rebirth Guide Card", panel, 72f, 490f, 576f, 420f,
                "WaveBanner", "frame_direct");
            var cardImage = card.GetComponent<Image>();
            cardImage.type = Image.Type.Simple;
            cardImage.preserveAspect = false;
            cardImage.raycastTarget = true;
            CreateText("Rebirth Guide Detail", card, new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.78f),
                Vector2.zero, Vector2.zero, "解锁重生功能\n重生可以提供金币倍率和大量金币\n点击其他处关闭", 34,
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            rebirthGuidePanel.SetActive(false);
        }

        private void BuildOfflineReward(RectTransform parent)
        {
            offlineRewardPanel = CreateImage("Offline Reward Panel", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.035f, 0.94f)).gameObject;
            var panel = CreateDesignArea("Offline Reward Design Area", offlineRewardPanel.transform);
            var artwork = CreateImage("Offline Reward Artwork", panel,
                new Vector2(20f / UpdatedDesignWidth, 1f - (435.4f + 511.2f) / UpdatedDesignHeight),
                new Vector2(700f / UpdatedDesignWidth, 1f - 435.4f / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            artwork.sprite = GunArmyArt.OfflineReward1110;
            artwork.type = Image.Type.Simple;
            artwork.preserveAspect = false;
            artwork.raycastTarget = false;
            artwork.color = artwork.sprite == null ? Color.clear : Color.white;
            offlineCoinsText = CreateText("Offline Coins Value", panel,
                new Vector2(336f / UpdatedDesignWidth, 1f - 691f / UpdatedDesignHeight),
                new Vector2(445f / UpdatedDesignWidth, 1f - 659f / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, string.Empty, 32, TextAnchor.MiddleLeft,
                FontStyle.Bold, new Color32(231, 145, 63, 255));
            offlineCoinsText.raycastTarget = false;
            offlineCoinsText.horizontalOverflow = HorizontalWrapMode.Overflow;
            offlineCoinsText.verticalOverflow = VerticalWrapMode.Truncate;
            offlineClaimButton = CreateButton("Claim Offline Reward", panel,
                new Vector2(106.6f / UpdatedDesignWidth, 1f - 871.7f / UpdatedDesignHeight),
                new Vector2(346.7f / UpdatedDesignWidth, 1f - 769.2f / UpdatedDesignHeight),
                string.Empty, 28, Color.white);
            SetTransparentButton(offlineClaimButton);
            offlineClaimButton.onClick.AddListener(game.ClaimOfflineReward);
            offlineDoubleClaimButton = CreateButton("Claim Double Offline Reward", panel,
                new Vector2(373.8f / UpdatedDesignWidth, 1f - 871.7f / UpdatedDesignHeight),
                new Vector2(614.6f / UpdatedDesignWidth, 1f - 769.2f / UpdatedDesignHeight),
                string.Empty, 28, Color.white);
            SetTransparentButton(offlineDoubleClaimButton);
            offlineDoubleClaimButton.onClick.AddListener(game.WatchAdForDoubleOfflineReward);
            offlineRewardPanel.SetActive(false);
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

        private void BuildCampaignComplete(RectTransform parent)
        {
            campaignCompletePanel = CreateImage("Campaign Complete", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.01f, 0.025f, 0.045f, 0.98f)).gameObject;
            var backdropClose = CreateButton("Close Campaign Complete Blank",
                (RectTransform)campaignCompletePanel.transform, Vector2.zero, Vector2.one,
                string.Empty, 1, Color.clear);
            backdropClose.transition = Selectable.Transition.None;
            backdropClose.onClick.AddListener(DismissCampaignComplete);
            var panel = CreateDesignArea("Campaign Complete Design Area", campaignCompletePanel.transform);
            CreateText("Campaign Complete Title", panel, new Vector2(0.1f, 0.67f), new Vector2(0.9f, 0.79f),
                Vector2.zero, Vector2.zero, "200关全部通关", 58, TextAnchor.MiddleCenter, FontStyle.Bold,
                new Color(1f, 0.82f, 0.2f));
            campaignCompleteText = CreateText("Campaign Complete Summary", panel, new Vector2(0.12f, 0.42f),
                new Vector2(0.88f, 0.65f), Vector2.zero, Vector2.zero, string.Empty, 30,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Color(0.72f, 0.9f, 1f));
            var replayButton = CreateButton("Replay Final Level", panel, new Vector2(0.24f, 0.29f),
                new Vector2(0.76f, 0.38f), "重新挑战第200关", 32, AccentColor);
            replayButton.onClick.AddListener(game.RestartFinalLevel);
            campaignCompletePanel.SetActive(false);
        }

        private void OpenRebirth()
        {
            if (!game.CanRebirth)
            {
                return;
            }

            rebirthCurrentWaveText.text = game.CurrentWave.ToString();
            rebirthResetWaveText.text = "1";
            rebirthRewardText.text = GunArmyProgression.FormatCoins(game.RebirthCoinReward);
            rebirthMultiplierBeforeText.text = $"x{game.SaveData.CoinMultiplier:0.0}";
            rebirthMultiplierText.text = $"x{game.RebirthMultiplierAfter:0.0}";
            game.SetInterfacePaused(true);
            rebirthPanel.SetActive(true);
            game.Feedback.Play(GunArmySound.Click);
        }

        private bool IsGameplayGuideReady()
        {
            return hudPanel != null && hudPanel.activeSelf && !game.IsPaused &&
                !game.IsVictory && !game.IsTutorialActive && !game.IsChestOpen &&
                game.PendingOfflineReward <= 0L &&
                (settingsPanel == null || !settingsPanel.activeSelf) &&
                (rebirthPanel == null || !rebirthPanel.activeSelf) &&
                (collectionPanel == null || !collectionPanel.activeSelf) &&
                (socialPanel == null || !socialPanel.activeSelf) &&
                (visitorProfilePanel == null || !visitorProfilePanel.activeSelf) &&
                (visitorDirectoryPanel == null || !visitorDirectoryPanel.activeSelf);
        }

        private void OpenRebirthGuide()
        {
            game.MarkRebirthGuideShown();
            rebirthGuideTimer = 5f;
            rebirthGuidePanel.SetActive(true);
            rebirthGuidePanel.transform.SetAsLastSibling();
        }

        private void DismissRebirthGuide()
        {
            if (rebirthGuidePanel != null)
            {
                rebirthGuidePanel.SetActive(false);
            }
        }

        private void UpdateRebirthGuide()
        {
            if (rebirthGuidePanel == null) return;
            if (rebirthGuidePanel.activeSelf)
            {
                if (!IsGameplayGuideReady())
                {
                    rebirthGuidePanel.SetActive(false);
                    return;
                }

                rebirthGuideTimer -= Time.unscaledDeltaTime;
                if (rebirthGuideTimer <= 0f)
                {
                    rebirthGuidePanel.SetActive(false);
                }
                return;
            }

            if (game.ShouldShowRebirthGuide && IsGameplayGuideReady())
            {
                OpenRebirthGuide();
            }
        }

        private void CloseRebirth()
        {
            rebirthPanel.SetActive(false);
            game.SetInterfacePaused(false);
            game.Feedback.Play(GunArmySound.Click);
        }

        private void DismissCampaignComplete()
        {
            if (campaignCompletePanel != null) campaignCompletePanel.SetActive(false);
        }

        private void ConfirmRebirth()
        {
            rebirthPanel.SetActive(false);
            game.PerformRebirth();
        }

        private void AdvanceTutorial()
        {
            if (tutorialPage < 2)
            {
                tutorialPage++;
                RefreshTutorialPage();
                game.Feedback.Play(GunArmySound.Click);
            }
            else
            {
                game.CompleteTutorial();
            }
        }

        private void RefreshTutorialPage()
        {
            switch (tutorialPage)
            {
                case 0:
                    SetTutorialImage(tutorialArtwork, "tutorial_page_1");
                    break;
                case 1:
                    SetTutorialImage(tutorialArtwork, "tutorial_page_2");
                    break;
                default:
                    SetTutorialImage(tutorialArtwork, "tutorial_page_3");
                    break;
            }
        }

        private void Update()
        {
            if (game == null)
            {
                return;
            }

            if (chestRollActive) UpdateChestRoll();
            UpdateRebirthGuide();

            if (!game.IsVictory)
            {
                coinText.text = $"金币\n{GunArmyProgression.FormatCoins(game.Coins)}";
                multiplierText.text = $"倍率\nx{game.SaveData.CoinMultiplier:0.0}";
                 shareRewardText.text = GunArmyPlatformService.Current.SupportsShare
                     ? "+" + GunArmyProgression.FormatCoins(GunArmyProgression.ShareReward(
                         game.SaveData.HighestWave, game.SaveData))
                     : "未接入";
                chestAccessText.text = "宝箱：无限开启";
                chestAccessText.color = HudGoldColor;
                killText.text = $"批次 {game.CurrentBatch}/{game.TotalBatches} · 击杀 {game.Kills}";
                waveText.text = $"第{game.CurrentWave}关\n剩余{game.RemainingWaveEnemyCount}";
                weaponText.text = $"总秒伤\n{GunArmyProgression.FormatDps(game.TotalTurretDps)}";
                timerText.text = $"{game.CurrentWaveElapsedTime:0}秒";
                RefreshHudRebirth();
                UpdatePlacementHudVisibility();
                if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
                regionText.text = $"自动部署 {game.DeployedTurretCount}/{GunArmyGame.DefenseSegmentCount} · 已解锁 {game.OccupiedTurretSlots}/{WeaponCatalog.All.Length}";
                RefreshArtifactSlots();
                var showHomeChest = !game.IsPaused && !game.IsPlacingTurret && !game.IsChestOpen;
                baseChestButton.gameObject.SetActive(showHomeChest);
                if (showHomeChest)
                {
                    baseChestButton.interactable = true;
                    baseChestButtonText.text = "开箱";
                    baseChestButtonText.gameObject.SetActive(baseChestButton.targetGraphic is Image chestImage &&
                        chestImage.sprite != null);
                }
                UpdateHomeChestButtonFeedback(showHomeChest);
                if (visitorPromptButton != null) visitorPromptButton.gameObject.SetActive(false);
                if (homeChestGuideText != null) homeChestGuideText.gameObject.SetActive(false);

                if (!game.IsReturningToPreviousWave && displayedWave != game.CurrentWave)
                {
                    displayedWave = game.CurrentWave;
                    ShowWaveBanner(displayedWave);
                }

                if (waveBanner.activeSelf)
                {
                    waveBannerTimer -= Time.unscaledDeltaTime;
                    if (waveBannerTimer <= 0f)
                    {
                        waveBanner.SetActive(false);
                    }
                }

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

        private void UpdateHomeChestGuide()
        {
            if (homeChestGuideText == null)
            {
                return;
            }

            var show = game.Player != null && game.Player.gameObject.activeSelf && !game.IsPaused &&
                !game.IsPlacingTurret && !game.IsNearHomeChest;
            homeChestGuideText.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }

            var direction = GunArmyGame.HomeChestPosition - (Vector2)game.Player.transform.position;
            var pulse = (Mathf.Sin(Time.unscaledTime * 5f) + 1f) * 0.5f;
            homeChestGuideText.color = Color.Lerp(new Color(1f, 0.46f, 0.86f),
                new Color(1f, 0.9f, 0.24f), pulse);
            homeChestGuideText.text =
                $"{DirectionArrow(direction)}  基地宝箱 {direction.magnitude:0.0}米 · 可无限开启";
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
            var tutorialJustOpened = game.IsTutorialActive && !tutorialPanel.activeSelf;
            var chestJustOpened = game.IsChestOpen && !chestPanel.activeSelf;
            if (mainPanel != null) mainPanel.SetActive(false);
            if (characterPanel != null) characterPanel.SetActive(false);
            if (heroShowcase != null) heroShowcase.sprite = GunArmyArt.Chest;
            SetHudSprite(hudHeroPortrait, "icon_avatar");
            hudPanel.SetActive(!game.IsVictory);
            campaignCompletePanel.SetActive(game.IsVictory);
            if (game.IsVictory)
            {
                campaignCompleteText.text =
                    $"最终关卡：第 {GunArmyLevelDesign.MaximumLevel} 关\n" +
                    $"累计击杀：{game.Kills}\n总秒伤：{GunArmyProgression.FormatDps(game.TotalTurretDps)}";
                campaignCompletePanel.transform.SetAsLastSibling();
            }
            chestPanel.SetActive(game.IsChestOpen);
            tutorialPanel.SetActive(game.IsTutorialActive);
            UpdatePlacementHudVisibility();
            if (game.IsReturningToPreviousWave || game.IsVictory)
            {
                if (collectionPanel != null) collectionPanel.SetActive(false);
                rebirthPanel.SetActive(false);
                if (visitorProfilePanel != null) visitorProfilePanel.SetActive(false);
                if (visitorDirectoryPanel != null) visitorDirectoryPanel.SetActive(false);
                if (socialPanel != null) socialPanel.SetActive(false);
                if (visitorPromptButton != null) visitorPromptButton.gameObject.SetActive(false);
                if (navigationText != null) navigationText.gameObject.SetActive(false);
            }
            var showOfflineReward = game.PendingOfflineReward > 0L;
            offlineRewardPanel.SetActive(showOfflineReward);
            if (showOfflineReward)
            {
                offlineCoinsText.text = $"+ {GunArmyProgression.FormatCoins(game.PendingOfflineReward)}";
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

            if (tutorialJustOpened)
            {
                tutorialPage = 0;
                RefreshTutorialPage();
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
                    chestOfferReveal.Play(0.12f, 0.22f);
                    if (game.ChestOfferRequiresReveal)
                    {
                        StartChestRoll();
                    }
                    else
                    {
                        chestRollActive = false;
                        chestClosedImage.gameObject.SetActive(false);
                        chestOpenImage.gameObject.SetActive(true);
                        chestGlowImage.gameObject.SetActive(true);
                        var restoredGlow = chestGlowImage.color;
                        restoredGlow.a = 0.75f;
                        chestGlowImage.color = restoredGlow;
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
            if (chestMakeupButton != null) chestMakeupButton.gameObject.SetActive(false);
            chestSkipButton.interactable = false;
            chestCoinsText.text = $"金币 {GunArmyProgression.FormatCoins(game.Coins)} · 幸运 {game.SaveData.Luck}";
            chestOfferText.text = "揭晓中";
            SetUpdatedImage(chestCardPanel, "UI_OpenChest", ChestCardSpriteName(WeaponQuality.Normal));
            chestCardFrame.color = DeliveredQualityColors[0];
            chestQualityRibbon.color = DeliveredQualityColors[0];
            chestQualityText.text = "秘密";
            chestNameText.text = "???";
            chestNameText.color = Color.white;
            chestFireRateText.text = string.Empty;
            chestAttackText.text = string.Empty;
            chestTraitText.text = string.Empty;
            chestPriceText.text = string.Empty;
            chestClosedImage.gameObject.SetActive(true);
            chestOpenImage.gameObject.SetActive(false);
            chestGlowImage.gameObject.SetActive(false);
            ShowChestSilhouette();
        }

        public void PlayNextChestRoll()
        {
            if (chestPanel == null || !chestPanel.activeSelf) return;
            chestOfferReveal.Play(0f, 0.22f);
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
            if (chestRollElapsed >= 0.3f && chestClosedImage.gameObject.activeSelf)
            {
                chestClosedImage.gameObject.SetActive(false);
                chestOpenImage.gameObject.SetActive(true);
                chestGlowImage.gameObject.SetActive(true);
            }
            if (chestGlowImage.gameObject.activeSelf)
            {
                var openingGlow = chestGlowImage.color;
                openingGlow.a = Mathf.Clamp01((chestRollElapsed - 0.3f) / 0.35f) * 0.75f;
                chestGlowImage.color = openingGlow;
            }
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
            var glow = chestGlowImage.color;
            glow.a = 0.75f + Mathf.Sin((chestRollElapsed - 1.7f) * 9f) * 0.2f;
            chestGlowImage.color = glow;
            if (chestRollElapsed < 2.2f) return;
            chestRollActive = false;
            game.CompleteChestOfferReveal();
            chestSkipButton.interactable = true;
            RefreshChest();
        }

        private void ShowChestSilhouette()
        {
            var weaponIndex = (chestRollIndex * 7 + 3) % WeaponCatalog.All.Length;
            var weapon = WeaponCatalog.All[weaponIndex];
            chestRollIndex++;
            ShowChestWeaponSilhouette(weapon);
            chestOfferIcon.enabled = false;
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
                if (homeChestGuideText != null) homeChestGuideText.gameObject.SetActive(false);
            }
        }

        private void ShowWaveBanner(int wave)
        {
            waveBanner.SetActive(true);
            waveBannerText.text = $"第 {wave} 关";
            waveBannerText.color = Color.white;
            waveBannerTimer = 1.45f;
            waveBannerReveal.Play(0f, 0.22f);
        }

        public void ShowWarningLineIntro()
        {
            ShowCombatEventBanner("警戒线 · 怪物越线即失败", new Color(1f, 0.7f, 0.16f), 2.8f);
        }

        public void ShowWaveFallback(int wave)
        {
            ShowCombatEventBanner($"防线失守\n回退至第{wave}波", new Color(1f, 0.34f, 0.24f), GunArmyGame.WaveFallbackDelay);
        }

        private void ShowShareResult(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            ShowCombatEventBanner(message, HudGoldColor, 2.4f);
        }

        private void ShowCombatEventBanner(string message, Color color, float duration)
        {
            waveBanner.SetActive(true);
            waveBannerText.text = message;
            waveBannerText.color = Color.white;
            waveBannerTimer = duration;
            waveBannerReveal.Play(0f, 0.22f);
        }

        private void RefreshMainMenu()
        {
            var data = game.SaveData;
            mainCoinsText.text = $"金币  {GunArmyProgression.FormatCoins(data.Coins)}";
            recordText.text =
                $"当前 {data.CurrentWave}波    最高 {data.HighestWave}波    幸运 {data.Luck}    金币倍率 x{data.CoinMultiplier:0.0}";
            rebirthButton.interactable = game.CanRebirth;
            if (!data.RebirthUnlocked)
            {
                rebirthButtonText.text = "重生\n通关第20关解锁";
            }
            else if (!game.CanRebirth)
            {
                rebirthButtonText.text = "重生\n再次到达21波";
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

            rebirthButton.interactable = game.CanRebirth;
            if (!useUpdatedMainInterface)
            {
                SetMainInterfaceButtonSprite(rebirthButton, GunArmyArt.MainInterfaceRebirthButton);
            }
            if (!game.SaveData.RebirthUnlocked)
            {
                rebirthButtonText.text = "第20关解锁";
            }
            else if (!game.CanRebirth)
            {
                rebirthButtonText.text = "到21关可用";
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
            var qualityCounts = new int[(int)WeaponQuality.Ultimate + 1];
            for (var index = 0; index < WeaponCatalog.All.Length; index++)
            {
                var weapon = WeaponCatalog.All[index];
                var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, weapon.Type);
                var rarityColor = GunArmyProgression.RarityColor(weapon.Rarity);
                collectionWeaponCards[index].color = Color.Lerp(new Color(0.055f, 0.09f, 0.13f, 0.96f),
                    rarityColor, progress.Unlocked ? 0.32f : 0.08f);
                collectionWeaponIcons[index].sprite = progress.Unlocked
                    ? GunArmyArt.GetWeaponReference(weapon.Type)
                    : DeliveredSprite("Silhouettes", $"gun_{index + 1:00}_silhouette");
                collectionWeaponIcons[index].enabled = collectionWeaponIcons[index].sprite != null;
                collectionWeaponIcons[index].color = Color.white;
                NormalizeWeaponImageVisual(collectionWeaponIcons[index], weapon.Type, false, 0.25f);

                if (!progress.Unlocked)
                {
                    collectionWeaponTexts[index].text =
                        $"[{GunArmyProgression.RarityName(weapon.Rarity)}] {weapon.DisplayName}  未解锁\n特性：{GunArmyProgression.TraitName(weapon.Trait)}";
                    collectionWeaponTexts[index].color = new Color(0.58f, 0.62f, 0.68f);
                    continue;
                }

                unlockedCount++;
                var dps = GunArmyProgression.GetDps(weapon, progress);
                var needed = GunArmyProgression.ExperienceForNextLevel(progress.Level);
                collectionWeaponTexts[index].text =
                        $"[{GunArmyProgression.RarityName(weapon.Rarity)}] 稀有度：{GunArmyProgression.QualityName(progress.Quality)} {weapon.DisplayName}  Lv.{progress.Level}\n" +
                    $"经验 {progress.Experience}/{needed}    秒伤 {dps:0.0}    {GunArmyProgression.TraitName(weapon.Trait)}";
                collectionWeaponTexts[index].color = Color.white;
            }

            for (var index = 0; index < game.SaveData.Turrets.Count; index++)
            {
                qualityCounts[(int)game.SaveData.Turrets[index].Quality]++;
            }

            var rebirthStatus = !game.SaveData.RebirthUnlocked
                ? "通关第20关后解锁"
                : game.CanRebirth ? "现在可重生" : "已解锁，需再次到21波";
            collectionSummaryText.text =
                $"收藏进度 {unlockedCount * 100 / WeaponCatalog.All.Length}%    法器 {game.OccupiedTurretSlots}/{WeaponCatalog.All.Length}    总秒伤 {GunArmyProgression.FormatDps(totalDps)}\n" +
                $"累计战斗 {game.SaveData.TotalRuns}次    最高 {game.SaveData.HighestWave}波    最佳击杀 {game.SaveData.BestKills}\n" +
                $"稀有度 普{qualityCounts[0]} 闪{qualityCounts[1]} 电{qualityCounts[2]} 宇{qualityCounts[3]} " +
                $"秘{qualityCounts[4]} 传{qualityCounts[5]} 终{qualityCounts[6]}    重生：{rebirthStatus}";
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
            for (var slot = 0; slot < profileShowcaseIcons.Length; slot++)
            {
                var visible = slot < turretCount;
                profileShowcaseIcons[slot].gameObject.SetActive(visible);
                profileShowcaseTierIcons[slot].gameObject.SetActive(visible);
                profileShowcaseCounts[slot].gameObject.SetActive(false);
                if (!visible) continue;
                var turret = game.SaveData.Turrets[slot];
                var weaponIndex = System.Array.FindIndex(WeaponCatalog.All,
                    item => item.Type == turret.Type);
                if (weaponIndex < 0) continue;
                var weapon = WeaponCatalog.All[weaponIndex];
                profileShowcaseIcons[slot].sprite = GunArmyArt.GetWeaponReference(turret.Type);
                profileShowcaseIcons[slot].color = Color.white;
                NormalizeWeaponImageVisual(profileShowcaseIcons[slot], turret.Type, false);
                profileShowcaseOutlines[slot].effectColor = DeliveredRarityColors[(int)weapon.Rarity];
                profileShowcaseTierIcons[slot].sprite = GunArmyArt.GetUpdate20261105BackpackPart(8);
            }
            var catalogSlot = 0;
            for (var index = 0; index < WeaponCatalog.All.Length && catalogSlot < backpackCatalogIcons.Length; index++)
            {
                var weapon = WeaponCatalog.All[index];
                var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, weapon.Type);
                if (!progress.Unlocked) continue;
                backpackCatalogIcons[catalogSlot].gameObject.SetActive(true);
                backpackCatalogIcons[catalogSlot].sprite = GunArmyArt.GetWeaponReference(weapon.Type);
                backpackCatalogIcons[catalogSlot].enabled = backpackCatalogIcons[catalogSlot].sprite != null;
                backpackCatalogIcons[catalogSlot].color = Color.white;
                NormalizeWeaponImageVisual(backpackCatalogIcons[catalogSlot], weapon.Type, false, 0.25f);
                catalogSlot++;
            }
            for (; catalogSlot < backpackCatalogIcons.Length; catalogSlot++)
                backpackCatalogIcons[catalogSlot].gameObject.SetActive(false);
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
            var dps = GunArmyProgression.GetDps(weapon, progress);
            backpackDetailIcon.sprite = progress.Unlocked
                ? GunArmyArt.GetWeaponReference(weapon.Type)
                : DeliveredSprite("Silhouettes", $"gun_{backpackDetailWeaponIndex + 1:00}_silhouette");
            backpackDetailIcon.enabled = backpackDetailIcon.sprite != null;
            backpackDetailIcon.color = Color.white;
            NormalizeWeaponImageVisual(backpackDetailIcon, weapon.Type, false, 0.2f);
            backpackDetailTitle.text = $"{weapon.DisplayName}  ·  {GunArmyProgression.RarityName(weapon.Rarity)}";
            backpackDetailStatus.text = progress.Unlocked
                ? (equipped ? "当前状态：已装备" : "当前状态：未装备")
                : "当前状态：未解锁";
            backpackDetailStats.text = progress.Unlocked
                ? $"等级 Lv.{progress.Level}    稀有度：{GunArmyProgression.QualityName(progress.Quality)}\n" +
                  $"秒伤 {dps:0.#}    射速 {1f / weapon.FireInterval:0.##}/秒\n" +
                  $"单弹伤害 {weapon.Damage:0.#} × {weapon.ProjectileCount}\n" +
                  $"特性：{GunArmyProgression.TraitName(weapon.Trait)}"
                : $"解锁方式：从基地宝箱获得\n特性：{GunArmyProgression.TraitName(weapon.Trait)}";

            var canEquip = progress.Unlocked && !equipped &&
                game.OccupiedTurretSlots < GunArmyGame.DefenseSegmentCount;
            backpackDetailActionButton.gameObject.SetActive(progress.Unlocked);
            backpackDetailActionButton.interactable = equipped || canEquip;
            backpackDetailActionArtwork.sprite = GunArmyArt.GetUpdate20261105BackpackPart(equipped ? 14 : 12);
            backpackDetailActionArtwork.color = backpackDetailActionArtwork.sprite == null ? Color.clear : Color.white;
            backpackDetailActionText.text = equipped ? "卸下" : "装备";
            backpackDetailActionText.color = equipped
                ? new Color32(255, 242, 235, 255)
                : new Color32(255, 244, 212, 255);
            if (!canEquip && !equipped)
            {
                backpackDetailActionText.text = "已满";
                backpackDetailActionArtwork.color = new Color(1f, 1f, 1f, 0.42f);
            }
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

        private void RefreshChest()
        {
            var weapon = game.ChestOffer;
            var quality = game.ChestOfferQuality;
            var price = game.ChestOfferPrice;
            var progress = GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection, weapon.Type);
            chestCoinsText.text = $"金币 {GunArmyProgression.FormatCoins(game.Coins)} · 幸运 {game.SaveData.Luck}";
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
            var canBuy = game.Coins >= price;
            var canMakeUp = game.CanMakeUpChestDifference;
            chestBuyButton.gameObject.SetActive(true);
            chestBuyButton.interactable = canBuy;
            if (chestMakeupButton != null)
            {
                chestMakeupButton.gameObject.SetActive(canMakeUp);
                chestMakeupButton.interactable = canMakeUp && !game.IsChestMakeupAdPending;
                if (canMakeUp)
                {
                    chestMakeupButton.transform.SetAsLastSibling();
                }
                var makeupImage = chestMakeupButton.GetComponent<Image>();
                var makeupSpriteLoaded = makeupImage != null && makeupImage.sprite != null;
                if (chestMakeupLabel != null)
                {
                    chestMakeupLabel.text = makeupSpriteLoaded
                        ? string.Empty
                        : "看广告直接购买";
                }
                if (makeupImage != null && !makeupSpriteLoaded)
                {
                    makeupImage.color = new Color32(196, 145, 38, 255);
                }
            }
            chestOfferText.text = chestBuyButton.interactable ? "购买" : "金币不足";
            SetUpdatedImage(chestCardPanel, "UI_OpenChest", ChestCardSpriteName(quality));
            chestCardFrame.color = DeliveredQualityColors[Mathf.Clamp((int)quality, 0, 6)];
            chestQualityRibbon.color = chestCardFrame.color;
            chestQualityText.text = $"稀有：{GunArmyProgression.QualityName(quality)}";
            chestQualityText.color = Color.white;
            chestNameText.text = $"{GunArmyProgression.RarityName(weapon.Rarity)} · {weapon.DisplayName}";
            chestNameText.color = GunArmyProgression.RarityColor(weapon.Rarity);
            var level = progress.Unlocked ? progress.Level : 1;
            var damageMultiplier = Mathf.Pow(2f, Mathf.Max(0, level - 1)) *
                GunArmyProgression.QualityMultiplier(quality);
            var shotDamage = weapon.Damage * damageMultiplier;
            var shotsPerSecond = 1f / Mathf.Max(0.01f, weapon.FireInterval);
            chestFireRateText.text = $"射速：{shotsPerSecond:0.##}/秒";
            chestAttackText.text = $"伤害：{shotDamage:0.#}";
            chestTraitText.text = progress.Unlocked
                ? $"{GunArmyProgression.TraitName(weapon.Trait)} · 秒伤 {GunArmyProgression.FormatDps(weapon.BaseDps * damageMultiplier)}"
                : $"{GunArmyProgression.TraitName(weapon.Trait)} · 购买后自动上法器位";
            chestPriceText.text = $"{GunArmyProgression.FormatCoins(price)}金币";
        }

        private static string ChestCardSpriteName(WeaponQuality quality)
        {
            switch (quality)
            {
                case WeaponQuality.Shiny: return "card_green";
                case WeaponQuality.Electric: return "card_blue";
                case WeaponQuality.Cosmic:
                case WeaponQuality.Mystic: return "card_purple";
                case WeaponQuality.Legendary:
                case WeaponQuality.Ultimate: return "card_gold";
                default: return "card_panel";
            }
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

        private static Sprite LoadWaveBannerSprite()
        {
            const string resourcePath = "GunArmyArt/UI/FinalAdjustments20260927/WaveBanner/frame_direct";
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;
            var sprites = Resources.LoadAll<Sprite>("GunArmyArt/UI/FinalAdjustments20260927/WaveBanner");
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

        private static void MakeUpdatedMainInterfaceHotspot(Button button)
        {
            if (button == null) return;
            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = null;
                image.color = Color.clear;
                image.raycastTarget = true;
            }

            var label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.color = Color.clear;
                label.raycastTarget = false;
            }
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

        private static Sprite TutorialSprite(string fileName)
        {
            var key = "Tutorial20260923/" + fileName;
            if (!DeliverySprites.TryGetValue(key, out var sprite))
            {
                sprite = Resources.Load<Sprite>("GunArmyArt/UI/Tutorial20260923/" + fileName);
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

        private static void SetTutorialImage(Image image, string fileName)
        {
            if (image == null) return;
            image.sprite = TutorialSprite(fileName);
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = image.sprite == null ? Color.clear : Color.white;
        }

        private RectTransform CreateTutorialImage(string name, Transform parent,
            float left, float top, float width, float height, string fileName)
        {
            var rect = CreateImage(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                Vector2.zero, Vector2.zero, Color.white);
            SetTutorialImage(rect.GetComponent<Image>(), fileName);
            return rect;
        }

        private Button CreateTutorialButton(string name, RectTransform parent,
            float left, float top, float width, float height, string label, int fontSize, string fileName)
        {
            var button = CreateButton(name, parent,
                new Vector2(left / UpdatedDesignWidth, 1f - (top + height) / UpdatedDesignHeight),
                new Vector2((left + width) / UpdatedDesignWidth, 1f - top / UpdatedDesignHeight),
                label, fontSize, Color.white);
            SetTutorialImage(button.GetComponent<Image>(), fileName);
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

        private RectTransform CreateUpdatedCroppedBackground(string name, Transform parent,
            string category, string fileName, float cropTopRatio)
        {
            var rect = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var rawImage = rect.gameObject.AddComponent<RawImage>();
            var sprite = UpdatedSprite(category, fileName);
            if (sprite == null || sprite.texture == null)
            {
                rawImage.color = PanelColor;
                return rect;
            }

            rawImage.texture = sprite.texture;
            rawImage.color = Color.white;
            rawImage.raycastTarget = false;
            var texture = sprite.texture;
            var textureRect = sprite.textureRect;
            var sourceUv = new Rect(
                textureRect.x / texture.width,
                textureRect.y / texture.height,
                textureRect.width / texture.width,
                textureRect.height / texture.height);
            sourceUv.height *= 1f - Mathf.Clamp01(cropTopRatio);
            rawImage.uvRect = sourceUv;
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


