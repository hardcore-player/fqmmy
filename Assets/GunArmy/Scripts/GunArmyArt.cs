using System.Collections.Generic;
using UnityEngine;

namespace GunArmy
{
    public enum GunArmyEnemyTheme
    {
        Skeleton,
        Zombie,
        Wolf,
        Slime,
        Element
    }

    public static class GunArmyArt
    {
        public const int EnemyThemeLength = 40;
        private static readonly string[] WolfEnemies =
        {
            "wolf_fire", "wolf_shadow", "wolf_ice", "spike_wolf",
            "armor_wolf", "eye_wolf", "bone_wolf", "mineral_wolf"
        };
        private static readonly string[] WolfSpineEnemies =
        {
            "Wolf/wolf_1", "Wolf/wolf_2", "Wolf/wolf_3", "Wolf/wolf_4",
            "Wolf/wolf_5", "Wolf/wolf_6", "Wolf/wolf_7", "Wolf/wolf_8"
        };
        private static readonly string[] WolfSpineBosses = { "Wolf/wolf_boss_1", "Wolf/wolf_boss_2" };
        private static readonly string[] SlimeEnemies =
        {
            "slime_pumpkin", "slime_vampire", "slime_ghost", "slime_cat",
            "slime_witch", "slime_mummy", "slime_spider"
        };
        private static readonly string[] ZombieEnemies =
        {
            "g1_bc_2", "g1_bc_3", "g1_bc_4", "g1_bc_5"
        };
        private static readonly string[] ElementSpineEnemies =
        {
            "Element/element_1", "Element/element_2", "Element/element_3",
            "Element/element_4", "Element/element_5"
        };
        private static readonly string[] ElementSpineBosses = { "Element/element_boss_1", "Element/element_boss_2" };
        private static readonly string[] SkeletonEnemies =
        {
            "Skeletons/skeleton_1", "Skeletons/skeleton_2", "Skeletons/skeleton_3",
            "Skeletons/skeleton_4", "Skeletons/skeleton_5", "Skeletons/skeleton_6",
            "Skeletons/skeleton_7"
        };
        private static readonly Dictionary<string, Sprite> themedEnemySprites =
            new Dictionary<string, Sprite>();
        private static Sprite player;
        private static readonly Sprite[][] heroSprites = new Sprite[2][];
        private static readonly Texture2D[] heroTextures = new Texture2D[2];
        private static Sprite coin;
        private static Sprite chest;
        private static Sprite battleDesert;
        private static Sprite update20261105MainInterface;
        private static readonly Sprite[] update20261105BackpackParts = new Sprite[18];
        private static Sprite update20261105Settings;
        private static Sprite update20261105VibrationCheck;
        private static Sprite update20261105SettingsClose;
        private static Sprite offlineReward1110;
        private static Sprite openBagPanel;
        private static Sprite openBagStarPlaque;
        private static Sprite openBagDivider;
        private static Sprite openBagBag;
        private static Sprite openBagSparkle;
        private static Sprite openBagAdCard;
        private static Sprite openBagAdFilm;
        private static Sprite openBagAutoBuyBanner;
        private static Sprite openBagCoinStack;
        private static Sprite openBagClose;
        private static Sprite openBagPropLantern;
        private static Sprite openBagPropStoneLantern;
        private static Sprite openBagPropPlant;
        private static Sprite openBagPropPlantTall;
        private static Sprite mainInterfaceInfoBar;
        private static readonly Sprite[] mainInterfaceInfoIcons = new Sprite[4];
        private static readonly Sprite[] mainInterfaceButtons = new Sprite[3];
        private static readonly Sprite[] mainInterfaceActionIcons = new Sprite[2];
        private static readonly Sprite[] weaponSprites = new Sprite[40];
        private static readonly Sprite[,] weaponAnimationSprites = new Sprite[40, 3];
        private static readonly bool[,] weaponAnimationLoaded = new bool[40, 3];
        // Alpha bounds from the delivered idle frames, in normalized sprite-rect coordinates.
        // The source canvases vary from 512 px to 2880 px and contain different transparent margins.
        private static readonly Vector4[] WeaponVisibleRectsByCatalog =
        {
            new Vector4(0.176136f, 0.271505f, 0.821023f, 0.680108f),
            new Vector4(0.132813f, 0.264045f, 0.828125f, 0.689139f),
            new Vector4(0.093750f, 0.246777f, 0.845703f, 0.692449f),
            new Vector4(0.039063f, 0.374768f, 0.939453f, 0.619666f),
            new Vector4(0.310547f, 0.033816f, 0.669922f, 0.661836f),
            new Vector4(0.220703f, 0.000000f, 0.775391f, 0.812155f),
            new Vector4(0.115234f, 0.258364f, 0.812500f, 0.687732f),
            new Vector4(0.297526f, 0.101974f, 0.649089f, 0.845395f),
            new Vector4(0.129883f, 0.242188f, 0.860352f, 0.679688f),
            new Vector4(0.139648f, 0.156250f, 0.803711f, 0.742188f),
            new Vector4(0.139205f, 0.066964f, 0.696023f, 0.906250f),
            new Vector4(0.006494f, 0.044643f, 0.901786f, 0.900298f),
            new Vector4(0.016820f, 0.056548f, 0.871560f, 0.904762f),
            new Vector4(0.057034f, 0.068966f, 0.925856f, 0.954907f),
            new Vector4(0.054869f, 0.060345f, 0.918605f, 0.920259f),
            new Vector4(0.100694f, 0.179087f, 0.843750f, 0.712139f),
            new Vector4(0.151103f, 0.048214f, 0.991544f, 0.906250f),
            new Vector4(0.006410f, 0.070043f, 0.862180f, 0.906250f),
            new Vector4(0.006667f, 0.078125f, 0.890417f, 0.904830f),
            new Vector4(0.005952f, 0.045139f, 0.879464f, 0.903935f),
            new Vector4(0.134821f, 0.050781f, 0.992857f, 0.902344f),
            new Vector4(0.136397f, 0.064453f, 0.995588f, 0.907227f),
            new Vector4(0.006494f, 0.084821f, 0.895698f, 0.904762f),
            new Vector4(0.069583f, 0.060547f, 0.911250f, 0.906250f),
            new Vector4(0.036806f, 0.051282f, 0.872917f, 0.907051f),
            new Vector4(0.006250f, 0.056250f, 0.864453f, 0.905208f),
            new Vector4(0.063985f, 0.045855f, 0.914077f, 0.911817f),
            new Vector4(0.006098f, 0.073750f, 0.888720f, 0.905000f),
            new Vector4(0.005747f, 0.053309f, 0.854167f, 0.906250f),
            new Vector4(0.006024f, 0.049242f, 0.858810f, 0.905303f),
            new Vector4(0.007692f, 0.058712f, 0.811058f, 0.906250f),
            new Vector4(0.005952f, 0.058750f, 0.890997f, 0.903750f),
            new Vector4(0.167969f, 0.054116f, 0.994673f, 0.908537f),
            new Vector4(0.009146f, 0.231482f, 0.836128f, 0.982639f),
            new Vector4(0.005882f, 0.051683f, 0.881985f, 0.903846f),
            new Vector4(0.006494f, 0.063542f, 0.862825f, 0.906250f),
            new Vector4(0.188393f, 0.051215f, 0.997321f, 0.906250f),
            new Vector4(0.056641f, 0.330813f, 0.941406f, 0.663516f),
            new Vector4(0.005814f, 0.068750f, 0.876817f, 0.906250f),
            new Vector4(0.006494f, 0.074074f, 0.876623f, 0.906250f)
        };

        // Personal player characters were removed; keep this legacy optional accessor quiet.
        public static Sprite Player => Resources.Load<Sprite>("GunArmyArt/Characters/player");
        public static Sprite GetHero(GunArmyCharacter character, GunArmyFacing facing = GunArmyFacing.Front)
        {
            var characterIndex = (int)character;
            if (heroSprites[characterIndex] == null)
            {
                var path = character == GunArmyCharacter.Female
                    ? "GunArmyArt/Characters/hero_female"
                    : "GunArmyArt/Characters/hero_male";
                heroTextures[characterIndex] = Resources.Load<Texture2D>(path);
                var texture = heroTextures[characterIndex];
                if (texture != null)
                {
                    heroSprites[characterIndex] = new Sprite[4];
                    var cellWidth = texture.width / 4f;
                    for (var index = 0; index < 4; index++)
                    {
                        var sprite = Sprite.Create(texture,
                            new Rect(index * cellWidth, 0f, cellWidth, texture.height),
                            new Vector2(0.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
                        sprite.name = System.IO.Path.GetFileName(path) + "_" + index;
                        heroSprites[characterIndex][index] = sprite;
                    }
                }
            }
            var sprites = heroSprites[characterIndex];
            if (sprites == null || sprites.Length == 0) return Player;
            return sprites[Mathf.Clamp((int)facing, 0, sprites.Length - 1)];
        }
        public static Sprite Coin => OpenBagCoinStack;
        private static readonly string[] BulletArtworkPaths =
        {
            "子弹发光优化_50x50_20261204/01_原造型优化_50x50/1_青蓝扇形",
            "子弹发光优化_50x50_20261204/01_原造型优化_50x50/2_金色拖尾",
            "子弹发光优化_50x50_20261204/01_原造型优化_50x50/3_金色梭形",
            "子弹发光优化_50x50_20261204/01_原造型优化_50x50/4_青蓝光环",
            "子弹发光优化_50x50_20261204/01_原造型优化_50x50/5_紫色菱晶",
            "子弹发光优化_50x50_20261204/02_新增造型_50x50/6_驱邪飞符",
            "子弹发光优化_50x50_20261204/02_新增造型_50x50/7_青雷矢",
            "子弹发光优化_50x50_20261204/02_新增造型_50x50/8_幽焰灵火",
        };
        private static readonly Sprite[] bulletArtwork = new Sprite[BulletArtworkPaths.Length];
        // Indexed by the artifact catalog, independently of legacy save IDs.
        private static readonly int[] artifactBulletForms =
        {
            0, 5, 2, 3, 2, 6, 4, 5, 2, 3,
            3, 3, 0, 0, 2, 2, 5, 3, 1, 6,
            6, 1, 4, 5, 7, 7, 1, 0, 3, 7,
            7, 3, 3, 4, 4, 2, 3, 6, 4, 0,
        };

        public static int BulletArtworkIndex(WeaponType type) =>
            artifactBulletForms[GunArmyArtifactArt.CatalogIndex(type)];

        public static float BulletArtworkSize(WeaponType type)
        {
            var index = BulletArtworkIndex(type);
            return index == 0 ? .58f : index == 3 ? .46f : index == 4 ? .40f : .42f;
        }

        public static IEnumerable<string> RequiredBulletArtworkPaths() => BulletArtworkPaths;

        public static Sprite BulletArtwork(WeaponType type)
        {
            var index = BulletArtworkIndex(type);
            return Load(ref bulletArtwork[index], "GunArmyArt/" + BulletArtworkPaths[index]);
        }

        private static readonly Sprite[] coinDropFrames = new Sprite[8];
        public const float CoinDropFrameDuration = .06f;
        public static Sprite CoinDropFrame(int frame)
        {
            frame = Mathf.Clamp(frame, 0, coinDropFrames.Length - 1);
            return Load(ref coinDropFrames[frame], $"GunArmyArt/CoinDrop1117/frame_{frame + 1:00}");
        }
        public static Sprite Chest => OpenBagBag;
        public static Sprite BattleDesert => Update20261105MainInterface;
        public static Sprite Update20261105MainInterface => Load(ref update20261105MainInterface,
            "GunArmyArt/UI/NewVersion/Map/map");
        public static Sprite GetUpdate20261105BackpackPart(int index)
        {
            string[] names =
            {
                "backpack_header", "backpack_equipped_panel", "backpack_catalog_panel",
                null, "backpack_capacity_frame", "backpack_filter_menu",
                null, "backpack_section_icon", "backpack_star",
                null, "backpack_section_label", "backpack_button_filter",
                null, null, null,
                "backpack_page_previous", "backpack_page_next", "backpack_page_frame"
            };
            if (index < 0 || index >= names.Length) return null;
            if (index == 9) return Update20261105VibrationCheck;
            if (names[index] == null) return null;
            if (update20261105BackpackParts[index] == null)
                update20261105BackpackParts[index] = Resources.Load<Sprite>(
                    "GunArmyArt/UI/Update20261105/BackpackParts/" + names[index]);
            return update20261105BackpackParts[index];
        }
        public static Sprite Update20261105Settings => Load(ref update20261105Settings,
            "GunArmyArt/UI/Update20261105/Settings/settings_1104");
        public static Sprite Update20261105VibrationCheck => Load(ref update20261105VibrationCheck,
            "GunArmyArt/UI/Update20261105/Settings/vibration_check");
        public static Sprite Update20261105SettingsClose => Load(ref update20261105SettingsClose,
            "GunArmyArt/UI/Update20261105/SourceInterface/Settings/关闭");
        public static Sprite OfflineReward1110 => Load(ref offlineReward1110,
            "GunArmyArt/UI/Update20261105/OfflineReward/offline_reward_1110");
        // 1111 交付：开袋界面（替换旧开箱弹窗）。星形沿用背包星图，避免重复进包。
        public static Sprite OpenBagPanel => Load(ref openBagPanel,
            "GunArmyArt/UI/Update20261111/OpenBag/panel");
        public static Sprite OpenBagStarPlaque => Load(ref openBagStarPlaque,
            "GunArmyArt/UI/Update20261111/OpenBag/star_plaque");
        public static Sprite OpenBagDivider => Load(ref openBagDivider,
            "GunArmyArt/UI/Update20261111/OpenBag/divider");
        public static Sprite OpenBagBag => Load(ref openBagBag,
            "GunArmyArt/UI/Update20261111/OpenBag/bag");
        public static Sprite OpenBagSparkle => Load(ref openBagSparkle,
            "GunArmyArt/UI/Update20261111/OpenBag/sparkle");
        public static Sprite OpenBagAdCard => Load(ref openBagAdCard,
            "GunArmyArt/UI/Update20261111/OpenBag/ad_card");
        public static Sprite OpenBagAdFilm => Load(ref openBagAdFilm,
            "GunArmyArt/UI/Update20261111/OpenBag/ad_film");
        public static Sprite OpenBagAutoBuyBanner => Load(ref openBagAutoBuyBanner,
            "GunArmyArt/UI/Update20261111/OpenBag/auto_buy_banner");
        public static Sprite OpenBagCoinStack => Load(ref openBagCoinStack,
            "GunArmyArt/UI/Update20261111/OpenBag/coin_stack");
        public static Sprite OpenBagClose => Load(ref openBagClose,
            "GunArmyArt/UI/Update20261111/OpenBag/close_button");
        public static Sprite OpenBagPropLantern => Load(ref openBagPropLantern,
            "GunArmyArt/UI/Update20261111/OpenBag/prop_lantern");
        public static Sprite OpenBagPropStoneLantern => Load(ref openBagPropStoneLantern,
            "GunArmyArt/UI/Update20261111/OpenBag/prop_stone_lantern");
        public static Sprite OpenBagPropPlant => Load(ref openBagPropPlant,
            "GunArmyArt/UI/Update20261111/OpenBag/prop_plant");
        public static Sprite OpenBagPropPlantTall => Load(ref openBagPropPlantTall,
            "GunArmyArt/UI/Update20261111/OpenBag/prop_plant_tall");
        public static Sprite OpenBagStar => GetUpdate20261105BackpackPart(8);
        public static Sprite MainInterfaceInfoBar => Load(ref mainInterfaceInfoBar,
            "GunArmyArt/UI/MainInterface/info_bar_background");
        public static Sprite MainInterfaceStageIcon => LoadMainInterfaceIcon(0, "icon_stage_flag");
        public static Sprite MainInterfaceCoinsIcon => LoadMainInterfaceIcon(1, "icon_coins");
        public static Sprite MainInterfaceMultiplierIcon => LoadMainInterfaceIcon(2, "icon_coin_multiplier");
        public static Sprite MainInterfaceDpsIcon => LoadMainInterfaceIcon(3, "icon_damage_per_second");
        public static Sprite MainInterfaceCatalogButton => LoadMainInterfaceButton(0, "button_catalog");
        public static Sprite MainInterfaceOpenBoxButton => LoadMainInterfaceButton(1, "button_open_box");
        public static Sprite MainInterfaceRebirthButton => LoadMainInterfaceButton(2, "button_rebirth");
        public static Sprite MainInterfaceCatalogIcon => LoadMainInterfaceActionIcon(0, "icon_catalog");
        public static Sprite MainInterfaceRebirthIcon => LoadMainInterfaceActionIcon(1, "icon_rebirth");

        public static GunArmyEnemyTheme GetEnemyTheme(int level)
        {
            var themeIndex = Mathf.Clamp((Mathf.Max(1, level) - 1) / EnemyThemeLength, 0, 4);
            return (GunArmyEnemyTheme)themeIndex;
        }

        public static string GetEnemyThemeName(int level)
        {
            switch (GetEnemyTheme(level))
            {
                case GunArmyEnemyTheme.Zombie: return "僵尸";
                case GunArmyEnemyTheme.Wolf: return "狼群";
                case GunArmyEnemyTheme.Slime: return "史莱姆";
                case GunArmyEnemyTheme.Element: return "元素";
                default: return "骷髅";
            }
        }

        public static int GetEnemyVariantCount(GunArmyEnemyTheme theme)
        {
            switch (theme)
            {
                case GunArmyEnemyTheme.Skeleton:
                    return SkeletonEnemies.Length;
                case GunArmyEnemyTheme.Wolf:
                    return WolfSpineEnemies.Length;
                case GunArmyEnemyTheme.Slime:
                    return SlimeEnemies.Length;
                case GunArmyEnemyTheme.Element:
                    return ElementSpineEnemies.Length;
                default:
                    return ZombieEnemies.Length;
            }
        }

        public static string GetFallbackEnemySpine(GunArmyEnemyTheme theme, bool isBoss)
        {
            if (theme == GunArmyEnemyTheme.Skeleton)
            {
                return isBoss ? "Skeletons/skeleton_boss_1" : "Skeletons/skeleton_1";
            }

            if (theme == GunArmyEnemyTheme.Zombie || theme == GunArmyEnemyTheme.Element)
            {
                if (theme == GunArmyEnemyTheme.Element)
                    return isBoss ? ElementSpineBosses[0] : ElementSpineEnemies[0];
                return isBoss ? "g1_boss_2_V2" : "g1_bc_2";
            }

            if (theme == GunArmyEnemyTheme.Wolf)
                return isBoss ? WolfSpineBosses[0] : WolfSpineEnemies[0];

            return string.Empty;
        }

        public static Sprite GetThemedEnemy(int level, bool isBoss, bool boss2, int variantSeed,
            out string spineResourceName)
        {
            return GetThemedEnemy(GetEnemyTheme(level), isBoss, boss2, variantSeed, out spineResourceName);
        }

        public static Sprite GetThemedEnemy(GunArmyEnemyTheme theme, bool isBoss, bool boss2, int variantSeed,
            out string spineResourceName)
        {
            spineResourceName = string.Empty;
            if (theme == GunArmyEnemyTheme.Skeleton)
            {
                spineResourceName = isBoss
                    ? (boss2 ? "Skeletons/skeleton_boss_2" : "Skeletons/skeleton_boss_1")
                    : SkeletonEnemies[PositiveIndex(variantSeed, SkeletonEnemies.Length)];
                return null;
            }

            if (theme == GunArmyEnemyTheme.Zombie || theme == GunArmyEnemyTheme.Element)
            {
                if (theme == GunArmyEnemyTheme.Element)
                {
                    spineResourceName = isBoss
                        ? ElementSpineBosses[boss2 ? 1 : 0]
                        : ElementSpineEnemies[PositiveIndex(variantSeed, ElementSpineEnemies.Length)];
                    return null;
                }
                if (isBoss)
                {
                    spineResourceName = "g1_boss_2_V2";
                }
                else
                {
                    spineResourceName = ZombieEnemies[PositiveIndex(variantSeed, ZombieEnemies.Length)];
                }
                return null;
            }

            if (theme == GunArmyEnemyTheme.Wolf)
            {
                spineResourceName = isBoss
                    ? WolfSpineBosses[boss2 ? 1 : 0]
                    : WolfSpineEnemies[PositiveIndex(variantSeed, WolfSpineEnemies.Length)];
                return null;
            }

            if (theme == GunArmyEnemyTheme.Slime)
            {
                var name = isBoss ? (boss2 ? "boss_zombie_king" : "boss_tree_elder") :
                    SlimeEnemies[PositiveIndex(variantSeed, SlimeEnemies.Length)];
                return LoadThemedEnemy("Slime/" + name);
            }

            return null;
        }

        public static Sprite GetWeapon(WeaponType type) => GunArmyArtifactArt.WeaponFrame(type, 0);
        public static Sprite GetWeaponFrame(WeaponType type, int frameIndex) =>
            GunArmyArtifactArt.WeaponFrame(type, frameIndex);
        public static Sprite GetWeaponReference(WeaponType type) => GunArmyArtifactArt.WeaponIdle(type);
        public static bool WeaponArtworkFacesLeft(WeaponType type) => false;
        // Delivered attack frames point up/right; static inventory art keeps its source orientation.
        public static float WeaponArtworkBarrelAngle(WeaponType type) =>
            GunArmyArtifactArt.AttackFrameCounts[GunArmyArtifactArt.CatalogIndex(type)] > 0 ? 65f : 225f;
        public static float WeaponArtworkAimCorrection(WeaponType type, bool facingLeft) =>
            facingLeft ? WeaponArtworkBarrelAngle(type) : -WeaponArtworkBarrelAngle(type);
        public static bool TryGetWeaponVisibleBounds(WeaponType type, Sprite sprite,
            out Vector2 minimum, out Vector2 maximum) =>
            GunArmyArtifactArt.TryBounds(type, sprite, out minimum, out maximum);

        private static void AddNormalEnemyPreloadKeys(GunArmyEnemyTheme theme, HashSet<string> spineNames,
            HashSet<string> spritePaths)
        {
            if (theme == GunArmyEnemyTheme.Skeleton)
            {
                for (var index = 0; index < SkeletonEnemies.Length; index++)
                    spineNames.Add(SkeletonEnemies[index]);
                return;
            }
            if (theme == GunArmyEnemyTheme.Zombie)
            {
                for (var index = 0; index < ZombieEnemies.Length; index++)
                    spineNames.Add(ZombieEnemies[index]);
                return;
            }
            if (theme == GunArmyEnemyTheme.Wolf)
            {
                for (var index = 0; index < WolfSpineEnemies.Length; index++)
                    spineNames.Add(WolfSpineEnemies[index]);
                return;
            }
            if (theme == GunArmyEnemyTheme.Element)
            {
                for (var index = 0; index < ElementSpineEnemies.Length; index++)
                    spineNames.Add(ElementSpineEnemies[index]);
                return;
            }
            var names = SlimeEnemies;
            var folder = "Slime/";
            for (var index = 0; index < names.Length; index++) spritePaths.Add(folder + names[index]);
        }

        private static void AddBossEnemyPreloadKey(GunArmyEnemyTheme theme, bool boss2,
            HashSet<string> spineNames, HashSet<string> spritePaths)
        {
            if (theme == GunArmyEnemyTheme.Skeleton)
            {
                spineNames.Add(boss2 ? "Skeletons/skeleton_boss_2" : "Skeletons/skeleton_boss_1");
            }
            else if (theme == GunArmyEnemyTheme.Zombie)
            {
                spineNames.Add("g1_boss_2_V2");
            }
            else if (theme == GunArmyEnemyTheme.Wolf)
            {
                spineNames.Add(WolfSpineBosses[boss2 ? 1 : 0]);
            }
            else if (theme == GunArmyEnemyTheme.Element)
            {
                spineNames.Add(ElementSpineBosses[boss2 ? 1 : 0]);
            }
            else
            {
                spritePaths.Add("Slime/" + (boss2 ? "boss_zombie_king" : "boss_tree_elder"));
            }
        }

        private static Sprite Load(ref Sprite cache, string path)
        {
            if (cache == null)
            {
                cache = Resources.Load<Sprite>(path);

#if UNITY_EDITOR
                if (cache == null && path.StartsWith("GunArmyArt/子弹发光优化_50x50_20261204/"))
                {
                    cache = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                        "Assets/GunArmy/Resources/" + path + ".png");
                }
#endif
                if (cache == null)
                {
                    var texture = Resources.Load<Texture2D>(path);
                    if (texture != null)
                    {
                        cache = Sprite.Create(texture,
                            new Rect(0f, 0f, texture.width, texture.height),
                            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                        cache.name = System.IO.Path.GetFileName(path);
                    }
                    else
                    {
                        Debug.LogError("GunArmyArt resource missing: " + path);
                    }
                }
            }

            return cache;
        }

        private static Sprite LoadMainInterfaceIcon(int index, string fileName)
        {
            if (mainInterfaceInfoIcons[index] == null)
                mainInterfaceInfoIcons[index] = Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/" + fileName);
            return mainInterfaceInfoIcons[index];
        }

        private static Sprite LoadMainInterfaceButton(int index, string fileName)
        {
            if (mainInterfaceButtons[index] == null)
                mainInterfaceButtons[index] = Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/" + fileName);
            return mainInterfaceButtons[index];
        }

        private static Sprite LoadMainInterfaceActionIcon(int index, string fileName)
        {
            if (mainInterfaceActionIcons[index] == null)
                mainInterfaceActionIcons[index] = Resources.Load<Sprite>("GunArmyArt/UI/MainInterface/" + fileName);
            return mainInterfaceActionIcons[index];
        }

        private static int PositiveIndex(int seed, int count)
        {
            return (seed & int.MaxValue) % Mathf.Max(1, count);
        }

        private static Sprite LoadThemedEnemy(string relativePath)
        {
            if (!themedEnemySprites.TryGetValue(relativePath, out var sprite))
            {
                sprite = Resources.Load<Sprite>("GunArmyArt/Enemies/Themes/" + relativePath);
                themedEnemySprites[relativePath] = sprite;
            }
            return sprite;
        }
    }
}

