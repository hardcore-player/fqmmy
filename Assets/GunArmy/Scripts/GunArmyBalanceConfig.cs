using System;
using UnityEngine;

namespace GunArmy
{
    public enum GunArmyEnemyBalanceClass
    {
        Normal,
        Weight,
        Boss1,
        Boss2,
        Mechanism
    }

    public readonly struct GunArmyLevelPlan
    {
        public readonly int Level;
        public readonly bool IsBossLevel;
        public readonly bool UsesBoss2Health;
        public readonly int BatchCount;
        public readonly int NormalCount;
        public readonly int WeightCount;
        public readonly float BatchInterval;
        public readonly float UnitInterval;
        public readonly float TargetDurationMin;
        public readonly float TargetDurationMax;

        public int FrontUnitCount => NormalCount + WeightCount;
        public int TotalPlannedCount => FrontUnitCount + (IsBossLevel ? 1 : 0);

        public GunArmyLevelPlan(int level, bool isBossLevel, bool usesBoss2Health, int batchCount,
            int normalCount, int weightCount, float batchInterval, float unitInterval,
            float targetDurationMin, float targetDurationMax)
        {
            Level = level;
            IsBossLevel = isBossLevel;
            UsesBoss2Health = usesBoss2Health;
            BatchCount = batchCount;
            NormalCount = normalCount;
            WeightCount = weightCount;
            BatchInterval = batchInterval;
            UnitInterval = unitInterval;
            TargetDurationMin = targetDurationMin;
            TargetDurationMax = targetDurationMax;
        }
    }

    public static class GunArmyLevelDesign
    {
        public const int MaximumLevel = 200;
        public const int MaximumActiveEnemies = 40;
        // 表格中的第一把枪械为每发5点伤害、每秒射击3次，基础秒伤为15。
        public const double DpsAtLevelOne = 15d;
        public const double DpsAtLevel120 = 10000000d;
        public const double DpsAtLevel200 = 1000000000000d;
        public const double PriceAtLevelOne = 20d;
        public const double PriceAtLevel120 = 200000000d;
        public const double PriceAtLevel200 = 224000000000d;
        public const double NormalKillSeconds = 0.8d;
        public const double WeightKillSeconds = 2.5d;
        public const double Boss1KillSeconds = 15d;
        public const double Boss2KillSeconds = 22d;
        public const double FirstLevelHealthMultiplier = 0.7d;
        public const double CoinGrowthExponent = 0.25d;
        public const int NormalCoinStart = 1;

        private static readonly int[] BatchCounts = { 4, 4, 5, 5, 6, 6, 7, 7, 8, 8 };
        private static readonly int[] NormalCountMinimums = { 20, 24, 28, 32, 36, 42, 48, 54, 60, 66 };
        private static readonly int[] NormalCountMaximums = { 28, 32, 36, 42, 48, 54, 60, 68, 76, 84 };
        private static readonly float[] WeightRatios = { 0.05f, 0.08f, 0.10f, 0.12f, 0.14f, 0.16f, 0.18f, 0.20f, 0.22f, 0.24f };
        private static readonly float[] BatchIntervals = { 1.2f, 1.4f, 1.6f, 1.8f, 2f, 2.1f, 2.2f, 2.3f, 2.4f, 2.5f };
        private static readonly float[] UnitIntervals = { 0.35f, 0.38f, 0.42f, 0.46f, 0.5f, 0.54f, 0.58f, 0.62f, 0.66f, 0.7f };
        private static readonly float[] TargetDurationMinimums = { 18f, 22f, 25f, 28f, 30f, 32f, 34f, 36f, 38f, 40f };
        private static readonly float[] TargetDurationMaximums = { 28f, 32f, 35f, 38f, 42f, 44f, 46f, 48f, 50f, 52f };

        public static double StandardDps(int level)
        {
            var safeLevel = Mathf.Clamp(level, 1, MaximumLevel);
            var firstGrowth = Math.Pow(DpsAtLevel120 / DpsAtLevelOne, 1d / 119d);
            var secondGrowth = Math.Pow(DpsAtLevel200 / DpsAtLevel120, 1d / 80d);
            return DpsAtLevelOne * Math.Pow(firstGrowth, Math.Min(safeLevel, 120) - 1) *
                Math.Pow(secondGrowth, Math.Max(safeLevel - 120, 0));
        }

        public static double StandardWeaponPrice(int level)
        {
            var safeLevel = Mathf.Clamp(level, 1, MaximumLevel);
            var firstGrowth = Math.Pow(PriceAtLevel120 / PriceAtLevelOne, 1d / 119d);
            var secondGrowth = Math.Pow(PriceAtLevel200 / PriceAtLevel120, 1d / 80d);
            return PriceAtLevelOne * Math.Pow(firstGrowth, Math.Min(safeLevel, 120) - 1) *
                Math.Pow(secondGrowth, Math.Max(safeLevel - 120, 0));
        }

        public static float EnemyHealth(int level, GunArmyEnemyBalanceClass balanceClass)
        {
            var killSeconds = balanceClass == GunArmyEnemyBalanceClass.Weight
                ? WeightKillSeconds
                : balanceClass == GunArmyEnemyBalanceClass.Boss1
                    ? Boss1KillSeconds
                    : balanceClass == GunArmyEnemyBalanceClass.Boss2
                        ? Boss2KillSeconds
                        : NormalKillSeconds;
            var health = Math.Ceiling(StandardDps(level) * killSeconds);
            if (Mathf.Clamp(level, 1, MaximumLevel) == 1)
            {
                health *= FirstLevelHealthMultiplier;
            }
            return ClampHealth(health);
        }

        public static int BaseCoinReward(int level, GunArmyEnemyBalanceClass balanceClass)
        {
            if (balanceClass == GunArmyEnemyBalanceClass.Mechanism) return 0;
            var normal = Math.Ceiling(NormalCoinStart *
                Math.Pow(StandardWeaponPrice(level) / PriceAtLevelOne, CoinGrowthExponent));
            var multiplier = balanceClass == GunArmyEnemyBalanceClass.Weight ? 2d :
                balanceClass == GunArmyEnemyBalanceClass.Boss1 || balanceClass == GunArmyEnemyBalanceClass.Boss2
                    ? 20d
                    : 1d;
            return (int)Math.Min(int.MaxValue, Math.Ceiling(normal * multiplier));
        }

        public static GunArmyLevelPlan GetPlan(int level)
        {
            var safeLevel = Mathf.Clamp(level, 1, MaximumLevel);
            if (safeLevel == 1)
            {
                // The starter pistol needs room to clear a full wave on its own.
                return new GunArmyLevelPlan(1, false, false, 4, 8, 0,
                    BatchIntervals[0], 1.2f,
                    TargetDurationMinimums[0], TargetDurationMaximums[0]);
            }
            var band = Mathf.Clamp((safeLevel - 1) / 20, 0, 9);
            var bandStart = band * 20 + 1;
            var bandEnd = (band + 1) * 20;
            var progress = bandEnd <= bandStart ? 0f : (safeLevel - bandStart) / (float)(bandEnd - bandStart);
            var normalCount = Mathf.RoundToInt(Mathf.Lerp(
                NormalCountMinimums[band], NormalCountMaximums[band], progress));
            var weightCount = Mathf.RoundToInt(normalCount * WeightRatios[band]);
            var isBossLevel = safeLevel % 20 == 0;
            var usesBoss2Health = isBossLevel && safeLevel % GunArmyArt.EnemyThemeLength == 0;
            return new GunArmyLevelPlan(safeLevel, isBossLevel, usesBoss2Health, BatchCounts[band], normalCount,
                weightCount, BatchIntervals[band], UnitIntervals[band],
                TargetDurationMinimums[band], TargetDurationMaximums[band]);
        }

        private static float ClampHealth(double health)
        {
            return health >= float.MaxValue ? float.MaxValue : Mathf.Max(1f, (float)health);
        }
    }

    [CreateAssetMenu(fileName = "GunArmyBalanceConfig", menuName = "GunArmy/Balance Config")]
    public sealed class GunArmyBalanceConfig : ScriptableObject
    {
        [Header("Match")]
        [Min(5f)] public float WaveDuration = 27f;

        [Header("Spawning")]
        [Min(0.1f)] public float InitialSpawnInterval = 1.05f;
        [Min(0.1f)] public float FinalSpawnInterval = 0.32f;
        [Min(1f)] public float FirstEliteTime = 12f;
        [Min(1f)] public float EliteInterval = 18f;

        [Header("Progression")]
        [Range(0f, 0.5f)] public float EnemyHealthPerWave = 0.1f;

        public static GunArmyBalanceConfig LoadOrCreateRuntimeDefault()
        {
            var config = Resources.Load<GunArmyBalanceConfig>("GunArmyBalanceConfig");
            return config != null ? config : CreateInstance<GunArmyBalanceConfig>();
        }

        private void OnValidate()
        {
            WaveDuration = Mathf.Max(5f, WaveDuration);
        }
    }
}
