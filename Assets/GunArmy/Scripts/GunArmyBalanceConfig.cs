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
        Mechanism,
        Assault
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

        // NormalCount includes assault replacements sharing the same drop ordinals.
        public int AssaultCount => GunArmyLevelDesign.AssaultCount(this);
        public int FrontUnitCount => NormalCount + WeightCount;
        public int TotalPlannedCount => FrontUnitCount + BossCount;
        public int BossCount => IsBossLevel ? GunArmyLevelDesign.BossCount(Level) : 0;
        public bool Finale => Level % 5 == 0;
        public int BossKind => Level % 10 == 0 ? 9 : GunArmyLevelDesign.MainKind(Level);

        private readonly int secondBossOverride;
        public int BossKindAt(int index) => index == 1 && secondBossOverride > 0
            ? secondBossOverride - 1 : BossKind;

        public GunArmyLevelPlan(int level, bool isBossLevel, bool usesBoss2Health, int batchCount,
            int normalCount, int weightCount, float batchInterval, float unitInterval,
            float targetDurationMin, float targetDurationMax, int secondBossKind = -1)
        {
            secondBossOverride = secondBossKind + 1;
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
        public const float NormalCountScale = 1.25f;
        public const float GruntSpeed = 2.05f;
        public const float HeavySpeedScale = .65f;
        public const float MaximumSpeedGain = .30f;

        public static float WaveSpeedScale(int level) =>
            1f + MaximumSpeedGain * (Mathf.Clamp(level, 1, MaximumLevel) - 1) / (MaximumLevel - 1);

        public const float AssaultSpeedScale = 1.18f;
        public const double AssaultHealthScale = 1.45d;
        public const float HeavyHealthScale = 3f;

        public static bool CanAssault(int kind) => kind == 1 || kind == 3 || kind == 8;

        public static int AssaultCount(GunArmyLevelPlan plan)
        {
            int s = plan.Level;
            if (s < 6 || plan.NormalCount == 0) return 0;
            int percent = s < 20 ? 8 : s < 60 ? 12 : 15;
            // FrontKind alternates both species within the first pair.
            if (!CanAssault(FrontKind(s, 0)) && !CanAssault(FrontKind(s, 1))) return 0;
            return plan.NormalCount * percent / 100;
        }

        // Apply after shuffling, in actual release order. Space replacements across
        // eligible grunts. Heavy slots and the appearance sequence never move.
        public static void AssignAssaults(GunArmyLevelPlan plan, GunArmyEnemyBalanceClass[] roles)
        {
            int requested = plan.AssaultCount;
            if (requested == 0) return;
            int eligible = 0;
            for (int i = 0; i < roles.Length; i++)
                if (roles[i] == GunArmyEnemyBalanceClass.Normal && CanAssault(FrontKind(plan.Level, i)))
                    eligible++;
            int count = Math.Min(requested, eligible);
            int accumulator = eligible / 2;
            for (int i = 0; i < roles.Length; i++)
            {
                if (roles[i] != GunArmyEnemyBalanceClass.Normal || !CanAssault(FrontKind(plan.Level, i))) continue;
                accumulator += count;
                if (accumulator < eligible) continue;
                accumulator -= eligible;
                roles[i] = GunArmyEnemyBalanceClass.Assault;
            }
        }
        // Each pair repeats the preceding species. Later bands add more pairs.
        private static readonly int[] Main = { 0,0,4,4,1,2,2,3,3,4,5,5,6,6,7,8,8,4,4,8 };
        private static readonly int[] Support = { -1,-1,-1,-1,0,-1,-1,-1,2,8,-1,1,-1,-1,3,-1,4,-1,6,7 };
        private static readonly string[] Titles = {
            "幽冥鬼王", "红衣怨灵", "百灯鬼王", "纸人将军", "千年尸王",
            "伞妖姥姥", "万魂草人", "血偶之母", "镇魂尸将", "恶灵BOSS"
        };
        public static string BossTitle(int kind) => Titles[kind];

        public static int MainKind(int level) => Main[(level - 1) % 20];
        public static int FrontKind(int level, int index)
        {
            int second = Support[(level - 1) % 20];
            // Alternate the leading species each rank, including across batch boundaries.
            int files = BossCount(level) == 1 ? 2 : 3;
            int rank = index / files;
            int column = index % files;
            return second >= 0 && (rank + column) % 2 == 1 ? second : MainKind(level);
        }

        public static int BossCount(int level)
        {
            switch ((level - 1) % 20 + 1)
            {
                case 2: case 7: case 12: case 17: return 2;
                case 4: case 14: return level > 20 ? 2 : 1;
                case 9: case 19: return level > 60 ? 2 : 1;
                default: return 1;
            }
        }

        public static float BossScale(int level) =>
            level % 10 == 0 ? 1.8f : level % 5 == 0 ? 1.65f : 1.5f;

        public static float BossSpeedRatio(int level) =>
            level % 20 == 0 ? .32f : level % 10 == 0 ? .38f : level % 5 == 0 ? .52f : .65f;

        public const double PairedBossHealthScale = .65d;

        // Both legacy Boss classes use the wave tier. Apply the pair discount once.
        public static double BossHealthRatio(int level)
        {
            int s = Mathf.Clamp(level, 1, MaximumLevel);
            int units = s % 20 == 0 ? 37 : s % 10 == 0 ? 29 : s % 5 == 0 ? 20 : 12;
            return BossCount(s) == 2 ? units * PairedBossHealthScale : units;
        }

        
        // V2 wave anchors. Never depend on the current team or ad history.
        private static readonly (int Wave, int Hp)[] HealthAnchors =
        {
            (1, 3), (2, 4), (3, 6), (4, 6), (5, 11), (7, 16), (8, 25), (9, 46),
            (10, 95), (12, 115), (15, 150), (20, 305), (25, 380), (30, 550),
            (40, 900), (50, 1400), (60, 2400), (80, 7800), (100, 32000),
            (120, 130000), (150, 1200000), (180, 9500000), (200, 40000000)
        };

        private static double NormalHealth(int wave)
        {
            for (int i = 1; i < HealthAnchors.Length; i++)
            {
                var end = HealthAnchors[i];
                if (wave > end.Wave) continue;
                var start = HealthAnchors[i - 1];
                double t = (double)(wave - start.Wave) / (end.Wave - start.Wave);
                return Math.Round(start.Hp * Math.Pow((double)end.Hp / start.Hp, t),
                    MidpointRounding.AwayFromZero);
            }
            return HealthAnchors[HealthAnchors.Length - 1].Hp;
        }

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

        public static double EnemyHealth(int level, GunArmyEnemyBalanceClass balanceClass)
        {
            int wave = Mathf.Clamp(level, 1, MaximumLevel);
            double normal = NormalHealth(wave);
            double scale;
            switch (balanceClass)
            {
                case GunArmyEnemyBalanceClass.Weight: scale = HeavyHealthScale; break;
                case GunArmyEnemyBalanceClass.Assault: scale = AssaultHealthScale; break;
                case GunArmyEnemyBalanceClass.Boss1:
                case GunArmyEnemyBalanceClass.Boss2: scale = BossHealthRatio(wave); break;
                default: return normal;
            }
            return Math.Round(normal * scale, MidpointRounding.AwayFromZero);
        }

        public static long BaseCoinReward(int level, GunArmyEnemyBalanceClass balanceClass, int bossIndex = 0)
        {
            return GunArmyEconomy.Drop(GetPlan(level), balanceClass, bossIndex);
        }

        public static GunArmyLevelPlan GetPlan(int level)
        {
            var safeLevel = Mathf.Clamp(level, 1, MaximumLevel);
            if (safeLevel == 1)
            {
                // The starter pistol needs room to clear a full wave on its own.
                return new GunArmyLevelPlan(1, true, false, 4, Mathf.RoundToInt(8 * NormalCountScale), 0,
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
            return new GunArmyLevelPlan(safeLevel, true, safeLevel % 10 == 0, BatchCounts[band], Mathf.RoundToInt(normalCount * NormalCountScale),
                weightCount, BatchIntervals[band], UnitIntervals[band],
                TargetDurationMinimums[band], TargetDurationMaximums[band]);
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

        private static GunArmyBalanceConfig runtimeDefault;

        public static GunArmyBalanceConfig LoadOrCreateRuntimeDefault()
        {
            var config = Resources.Load<GunArmyBalanceConfig>("GunArmyBalanceConfig");
            if (config != null) return config;
            if (!runtimeDefault) runtimeDefault = CreateInstance<GunArmyBalanceConfig>();
            return runtimeDefault;
        }

        private void OnValidate()
        {
            WaveDuration = Mathf.Max(5f, WaveDuration);
        }
    }
}
