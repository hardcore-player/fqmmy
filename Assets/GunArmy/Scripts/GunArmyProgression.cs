using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GunArmy
{
    public enum GunArmyCharacter { Male, Female }
    public enum GunArmyFacing { Front, Right, Left, Back }
    // Legacy field name retained for save compatibility: different turret types use star tiers.
    public enum WeaponRarity { Common, Uncommon, Rare, Epic, Legendary, Mythic, Ultimate }
    // Legacy field name retained for save compatibility: duplicate copies of one turret use rarity tiers.
    public enum WeaponQuality { Normal, Shiny, Electric, Cosmic, Mystic, Legendary, Ultimate }
    public enum WeaponTrait { Standard, Cone, RapidFire, Piercing, AreaDamage }

    [Serializable]
    public sealed class WeaponProgressData
    {
        public WeaponType Type;
        public bool Unlocked;
        public int Level = 1;
        public int Experience;
        public WeaponQuality Quality;
        public int AcquiredQualities;
    }

    public static class GunArmyProgression
    {
        public const int OfflineIntervalMinutes = 10;
        public const int MaximumOfflineHours = 24;
        public const long ShareRewardMinimum = 10000L;
        public const long SubscriptionRewardCoins = 100000L;
        public const long EntryRewardCoins = 100000L;

        private static readonly (int Minutes, long BaseCoins, int RebirthPercent)[] OnlineRewardTiers =
        {
            (2, 1000L, 10),
            (5, 1500L, 15),
            (10, 2000L, 20),
            (20, 3000L, 25),
            (30, 4000L, 30),
            (45, 5000L, 35),
            (60, 6000L, 40)
        };

        public static int OnlineRewardTierCount => OnlineRewardTiers.Length;

        public static (int Minutes, long Coins) OnlineRewardTier(int index, long rebirthCoins)
        {
            var tier = OnlineRewardTiers[index];
            var bonus = decimal.Floor(Math.Max(0L, rebirthCoins) * (decimal)tier.RebirthPercent / 100m);
            return (tier.Minutes, ClampCoins(tier.BaseCoins + bonus));
        }

        public static long OnlineRewardRebirthBasis(GunArmySaveData data)
        {
            return data == null ? 0L : HistoricalRewardBasis(Math.Max(21, data.HighestWave), data);
        }

        // Rows are luck 0-4, 5-9, ... 35-39, 40+; columns follow WeaponRarity.
        private static readonly float[,] RarityWeights =
        {
            { 58f, 26f, 10f, 4.5f, 1f, 0.3f, 0.2f },
            { 48f, 30f, 13f, 6f, 2.5f, 0.3f, 0.2f },
            { 44f, 28f, 16f, 8f, 3f, 0.8f, 0.2f },
            { 40f, 28f, 18f, 8f, 4f, 1.5f, 0.5f },
            { 32f, 28f, 19f, 11f, 6f, 2.5f, 1.5f },
            { 25f, 25f, 20f, 17f, 8f, 3.5f, 1.5f },
            { 20f, 22f, 22f, 19f, 10f, 4.5f, 2.5f },
            { 13f, 18f, 22f, 24f, 14f, 6f, 3f },
            { 10f, 15f, 20f, 20f, 20f, 10f, 5f }
        };

        public static int ExperienceForNextLevel(int currentLevel) => Mathf.Max(1, currentLevel * 2 - 1);

        public static string FormatCoins(long value)
        {
            decimal scaled = value;
            var negative = scaled < 0m;
            if (negative) scaled = -scaled;
            if (scaled < 1000m) return value.ToString(CultureInfo.InvariantCulture);

            var suffixes = new[] { "k", "M", "B", "T", "Qa", "Qi" };
            var suffixIndex = -1;
            while (scaled >= 1000m && suffixIndex < suffixes.Length - 1)
            {
                scaled /= 1000m;
                suffixIndex++;
            }
            scaled = decimal.Round(scaled, 1, MidpointRounding.AwayFromZero);
            if (scaled >= 1000m && suffixIndex < suffixes.Length - 1)
            {
                scaled /= 1000m;
                suffixIndex++;
            }
            return (negative ? "-" : string.Empty) +
                scaled.ToString("0.#", CultureInfo.InvariantCulture) + suffixes[suffixIndex];
        }

        public static string FormatDps(double value)
        {
            if (double.IsNaN(value) || value <= 0d) return "0";
            if (double.IsPositiveInfinity(value)) return "∞";
            if (value < 1000d) return value.ToString("0.#", CultureInfo.InvariantCulture);

            var suffixes = new[] { "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
            var suffixIndex = -1;
            while (value >= 1000d && suffixIndex < suffixes.Length - 1)
            {
                value /= 1000d;
                suffixIndex++;
            }
            return value >= 1000d
                ? value.ToString("0.0e+0", CultureInfo.InvariantCulture)
                : value.ToString("0.0", CultureInfo.InvariantCulture) + suffixes[suffixIndex];
        }

        public static long StandardWaveBaseCoins(int wave)
        {
            return GunArmyEconomy.Income(wave);
        }

        // Clear totals are independent of retries, wallet balance and non-combat rewards.
        static class ClearedIncome
        {
            internal static readonly long[] Totals = new long[GunArmyLevelDesign.MaximumLevel + 1];
            static ClearedIncome()
            {
                for (int wave = 1; wave < Totals.Length; wave++)
                    Totals[wave] = checked(Totals[wave - 1] + StandardWaveBaseCoins(wave));
            }
        }

        public static long RebirthBaseCoins(int currentWave)
        {
            int cleared = Mathf.Clamp(currentWave, 1, GunArmyLevelDesign.MaximumLevel + 1) - 1;
            return ClearedIncome.Totals[cleared];
        }

        public static long ApplyCoinMultipliers(long baseCoins, GunArmySaveData data) =>
            ScaleCoins(baseCoins, data, 1m);

        static long ScaleCoins(long baseCoins, GunArmySaveData data, decimal fraction)
        {
            if (baseCoins <= 0L || data == null) return 0L;
            var multiplier = Mathf.Max(1f, data.CoinMultiplier);
            if (float.IsNaN(multiplier)) multiplier = 1f;
            if (multiplier >= (float)decimal.MaxValue) return long.MaxValue;
            decimal factor = (decimal)multiplier * fraction;
            if (factor > long.MaxValue / (decimal)baseCoins) return long.MaxValue;
            return ClampCoins(decimal.Floor(baseCoins * factor));
        }

        // Online and sharing calculations use historical progress, never this run's completion flag.
        static long HistoricalRewardBasis(int highestWave, GunArmySaveData data) =>
            ApplyCoinMultipliers(RebirthBaseCoins(highestWave), data) / 2L;

        public static long RebirthReward(int currentWave, GunArmySaveData data)
        {
            bool clearedFinal = currentWave == GunArmyLevelDesign.MaximumLevel &&
                data != null && data.CampaignCompleted;
            return ScaleCoins(RebirthBaseCoins(clearedFinal ? currentWave + 1 : currentWave), data, .5m);
        }

        public static float NextRebirthMultiplier(GunArmySaveData data) =>
            data.CoinMultiplier + GunArmyEconomy.Gain(data.CurrentWave);

        public static bool RecordFailure(GunArmySaveData data)
        {
            bool first = !data.RebirthUnlocked;
            data.RebirthUnlocked = true;
            return first;
        }

        public static double RunHealthFactor(GunArmySaveData data, int wave)
        {
            if (data == null || data.RebirthCount <= 0 || data.RebirthReferenceWave <= 0) return 1d;
            double ramp = Math.Clamp((wave - (double)data.RebirthReferenceWave) / 5d, 0d, 1d);
            return 1d + Math.Min(.12d, .02d * data.RebirthCount) * ramp;
        }

        public static bool TryRebirth(GunArmySaveData data)
        {
            if (data == null || !data.RebirthUnlocked) return false;
            long reward = RebirthReward(data.CurrentWave, data);
            float next = NextRebirthMultiplier(data);
            data.RebirthReferenceWave = Math.Max(data.HighestWave, data.CurrentWave);
            data.RebirthUnlocked = false;
            GunArmySave.AddCoins(data, reward);
            data.CoinMultiplier = next;
            if (data.RebirthCount < int.MaxValue) data.RebirthCount++;
            GunArmyEconomy.EndStarterDiscount(data);
            data.CampaignCompleted = false;
            data.EnhancedDraws = 0;
            data.CurrentWave = 1;
            return true;
        }

        public static long ShareReward(int highestWave, GunArmySaveData data)
        {
            var rebirthReward = HistoricalRewardBasis(highestWave, data);
            // Round the half-up share amount toward positive infinity without overflowing.
            var halfReward = rebirthReward / 2L + rebirthReward % 2L;
            return Math.Max(ShareRewardMinimum, halfReward);
        }

        public static bool CanMakeUpChestDifference(long coins, long offerPrice, long differenceLimit)
        {
            if (coins < 0L || offerPrice <= coins || differenceLimit <= 0L) return false;
            var shortfall = offerPrice - coins;
            return shortfall > 0L && shortfall <= differenceLimit;
        }

        public static long ChestMakeupAmount(long coins, long offerPrice, long differenceLimit)
        {
            if (!CanMakeUpChestDifference(coins, offerPrice, differenceLimit)) return 0L;
            var shortfall = offerPrice - coins;
            return shortfall;
        }

        public static long OfflineReward(int wave, int completeIntervals, GunArmySaveData data)
        {
            if (completeIntervals <= 0) return 0L;
            var baseReward = (decimal)StandardWaveBaseCoins(wave) * completeIntervals / 10m;
            var total = baseReward * (decimal)Mathf.Max(1f, data.CoinMultiplier);
            return ClampCoins(decimal.Floor(total));
        }

        public static long ChestMakeupDifferenceLimit(int highestWave, GunArmySaveData data)
        {
            return long.MaxValue;
        }

        private static long ClampCoins(decimal amount)
        {
            if (amount <= 0m) return 0L;
            return amount >= long.MaxValue ? long.MaxValue : (long)amount;
        }

        static readonly int[] DuplicateExperience = {1,2,4,7,11,16,24};
        public static int QualityExperience(WeaponQuality quality) =>
            (uint)quality < DuplicateExperience.Length ? DuplicateExperience[(int)quality] : 1;
        public static float QualityMultiplier(WeaponQuality quality) => GunArmyEconomy.PowerFactor(quality);
        public static long QualityPriceMultiplier(WeaponQuality quality) => GunArmyEconomy.PriceFactor(quality);

        public static string RarityName(WeaponRarity rarity)
        {
            switch (rarity)
            {
                case WeaponRarity.Uncommon: return "2星";
                case WeaponRarity.Rare: return "3星";
                case WeaponRarity.Epic: return "4星";
                case WeaponRarity.Legendary: return "5星";
                case WeaponRarity.Mythic: return "6星";
                case WeaponRarity.Ultimate: return "7星";
                default: return "1星";
            }
        }

        // Only the active form can be equipped. The bit mask is acquisition history.
        public static bool WillMutate(WeaponProgressData owned, WeaponQuality offer) =>
            owned != null && owned.Unlocked && offer > owned.Quality;

        public static string FormDescription(WeaponQuality quality) =>
            quality == WeaponQuality.Normal ? "形态：普通" :
            $"变异形态：{QualityName(quality)}　变异阶段：{"一二三四五六"[(int)quality - 1]}次变异";

        public static string QualityName(WeaponQuality quality)
        {
            switch (quality)
            {
                case WeaponQuality.Shiny: return "闪光";
                case WeaponQuality.Electric: return "闪电";
                case WeaponQuality.Cosmic: return "宇宙";
                case WeaponQuality.Mystic: return "神秘";
                case WeaponQuality.Legendary: return "传说";
                case WeaponQuality.Ultimate: return "究极";
                default: return "普通";
            }
        }

        public static Color RarityColor(WeaponRarity rarity)
        {
            switch (rarity)
            {
                case WeaponRarity.Uncommon: return new Color(0.28f, 0.9f, 0.35f);
                case WeaponRarity.Rare: return new Color(0.25f, 0.55f, 1f);
                case WeaponRarity.Epic: return new Color(0.72f, 0.3f, 1f);
                case WeaponRarity.Legendary: return new Color(1f, 0.72f, 0.12f);
                case WeaponRarity.Mythic: return new Color(1f, 0.18f, 0.16f);
                case WeaponRarity.Ultimate: return new Color(0.35f, 1f, 0.55f);
                default: return Color.white;
            }
        }

        public static Color QualityColor(WeaponQuality quality)
        {
            switch (quality)
            {
                case WeaponQuality.Shiny: return new Color32(255, 210, 78, 255);
                case WeaponQuality.Electric: return new Color32(57, 246, 255, 255);
                case WeaponQuality.Cosmic: return new Color32(122, 92, 255, 255);
                case WeaponQuality.Mystic: return new Color32(255, 40, 100, 255);
                case WeaponQuality.Legendary: return new Color32(255, 138, 43, 255);
                case WeaponQuality.Ultimate: return new Color32(57, 255, 138, 255);
                default: return new Color32(154, 154, 154, 255);
            }
        }

        public static string TraitName(WeaponTrait trait)
        {
            switch (trait)
            {
                case WeaponTrait.Cone: return "集中射击";
                case WeaponTrait.RapidFire: return "高速连射";
                case WeaponTrait.Piercing: return "穿透";
                case WeaponTrait.AreaDamage: return "范围伤害";
                default: return "标准射击";
            }
        }

        public static float DamageFactor(int level, WeaponQuality quality) =>
            (level <= 5 ? Mathf.Pow(2f, Mathf.Max(0, level - 1)) : 16f * Mathf.Pow(1.2f, level - 5))
            * QualityMultiplier(quality);

        public static float GetDps(WeaponData weapon, WeaponProgressData progress)
        {
            return progress == null || !progress.Unlocked ? 0f :
                weapon.BaseDps * DamageFactor(progress.Level, progress.Quality);
        }

        public static long GetOfferPrice(WeaponData weapon, WeaponQuality quality)
        {
            var price = (decimal)weapon.BasePrice * QualityPriceMultiplier(quality);
            return price >= long.MaxValue ? long.MaxValue : (long)decimal.Ceiling(price);
        }

        public static float GetWeaponOfferWeight(WeaponData weapon, int luck)
        {
            var count = CountWeaponsOfRarity(weapon.Rarity);
            return count == 0 ? 0f : GetRarityOfferWeight(weapon.Rarity, luck) / count;
        }

        public static float GetWeaponOfferChance(WeaponData weapon, int luck)
        {
            var count = CountWeaponsOfRarity(weapon.Rarity);
            return count == 0 ? 0f : GetRarityOfferChance(weapon.Rarity, luck) / count;
        }

        public static float GetRarityOfferWeight(WeaponRarity rarity, int luck)
        {
            var row = Mathf.Clamp(Mathf.Max(0, luck) / 5, 0, RarityWeights.GetLength(0) - 1);
            var column = (int)rarity;
            return column < 0 || column >= RarityWeights.GetLength(1) ? 0f : RarityWeights[row, column];
        }

        public static float GetRarityOfferChance(WeaponRarity rarity, int luck)
        {
            var total = 0f;
            for (var index = 0; index < RarityWeights.GetLength(1); index++)
            {
                var candidate = (WeaponRarity)index;
                if (CountWeaponsOfRarity(candidate) > 0) total += GetRarityOfferWeight(candidate, luck);
            }
            return total <= 0f || CountWeaponsOfRarity(rarity) == 0
                ? 0f : GetRarityOfferWeight(rarity, luck) / total;
        }

        public static int CountWeaponsOfRarity(WeaponRarity rarity)
        {
            var count = 0;
            foreach (var weapon in WeaponCatalog.All)
                if (weapon.Rarity == rarity) count++;
            return count;
        }

        public static void SortByPower(GunArmySaveData data, List<GunArmyTurretPlacementData> slots)
        {
            float Power(WeaponType type) => GetDps(WeaponCatalog.Get(type),
                data.WeaponCollection.Find(p => p.Type == type));
            slots.Sort((left, right) =>
            {
                int rank = Power(right.Type).CompareTo(Power(left.Type));
                return rank != 0 ? rank : left.Type.CompareTo(right.Type);
            });
        }

        // Acquiring a lower duplicate grants its own experience without downgrading a deployed weapon.
        public static void Acquire(GunArmySaveData data, WeaponProgressData progress, WeaponQuality quality, int offerLevel = 1)
        {
            // SlotIndex is the weapon's catalog slot, not its left-to-right combat position.
            // Freeze the old layout before DPS changes. The explicit strongest action reranks it.
            if (!data.KeepDeployedOrder && WillMutate(progress, quality) &&
                data.Turrets.Exists(t => t != null && t.Type == progress.Type))
            {
                SortByPower(data, data.Turrets);
                data.KeepDeployedOrder = true;
            }
            ApplyDuplicate(progress, quality, offerLevel);
            foreach (var placement in data.Turrets)
                if (placement != null && placement.Type == progress.Type)
                    placement.Quality = progress.Quality;
        }

        // The card projects the very same level floor and XP as settlement, on a copy.
        public static WeaponProgressData PreviewOffer(WeaponProgressData owned, WeaponQuality quality, int level)
        {
            var result = new WeaponProgressData
            {
                Type = owned.Type, Unlocked = owned.Unlocked, Quality = owned.Quality,
                Level = owned.Level, Experience = owned.Experience, AcquiredQualities = owned.AcquiredQualities
            };
            ApplyDuplicate(result, quality, level);
            return result;
        }

        public static void ApplyDuplicate(WeaponProgressData progress, WeaponQuality quality, int offerLevel = 1)
        {
            int floor = Mathf.Clamp(offerLevel, 1, 16);
            if (progress.Unlocked) progress.AcquiredQualities |= 1 << (int)progress.Quality;
            progress.AcquiredQualities |= 1 << (int)quality;
            if (!progress.Unlocked)
            {
                progress.Unlocked = true;
                progress.Level = floor;
                progress.Experience = 0;
                progress.Quality = quality;
                return;
            }
            progress.Level = Math.Max(progress.Level, floor);
            progress.Experience += QualityExperience(quality);
            if (WillMutate(progress, quality)) progress.Quality = quality;
            while (progress.Experience >= ExperienceForNextLevel(progress.Level))
            {
                progress.Experience -= ExperienceForNextLevel(progress.Level);
                progress.Level++;
            }
        }

        public static WeaponProgressData FindOrCreate(List<WeaponProgressData> collection, WeaponType type)
        {
            for (var index = 0; index < collection.Count; index++)
                if (collection[index].Type == type) return collection[index];
            var progress = new WeaponProgressData { Type = type };
            collection.Add(progress);
            return progress;
        }
    }
}
