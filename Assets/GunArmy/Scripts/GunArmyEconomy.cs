using System;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunArmy
{
    public static class GunArmyEconomy
    {
        // Shared tuning for combat, chest prices and the progression API.
        const double StartingIncome = 51d, Growth = 1.12;
        const int BossDivisor = 5, HeavyWeight = 2;
        const int EarlyEnd = 30, MidEnd = 80, TutorialPrice = 60;
        const int NearOffset = 30, FarOffset = 70, FutureTickets = 50, ExtremeTickets = 2;
        const int EarlySeconds = 60, MidSeconds = 30, LateSeconds = 10;
        const int EarlyWindow = 4, LaterWindow = 5, BudgetTenths = 9;
        const double StageFactor = .01, RebirthFactor = .06, LevelFactor = .02;
        const double QualityExponent = .6, MissingPrevious = .4;
        public const int BoostDrawCount = 3;
        // Cumulative boundaries for low, current and advanced offers.
        static readonly int[] Regular = {42,68,88}, Boosted = {38,56,80};
        static readonly long[] Prices = {1,12,180,1800,20000,300000,5000000};
        static readonly int[] Power = {1,2,5,15,50,150,1000};
        public static long PriceFactor(WeaponQuality q) => (uint)q < Prices.Length ? Prices[(int)q] : 1;
        public static int PowerFactor(WeaponQuality q) => (uint)q < Power.Length ? Power[(int)q] : 1;

        public static long Income(int wave) => (long)Math.Round(StartingIncome * Math.Pow(Growth, Mathf.Clamp(wave,1,GunArmyLevelDesign.MaximumLevel+FarOffset)-1));

        public static long Drop(GunArmyLevelPlan plan, GunArmyEnemyBalanceClass kind, int index)
        {
            if (kind == GunArmyEnemyBalanceClass.Mechanism) return 0;
            long total = Income(plan.Level);
            long bosses = plan.BossCount == 0 ? 0 : (total+BossDivisor/2)/BossDivisor;
            long front = total - bosses;
            long normal = (long)Math.Round((double)front * plan.NormalCount /
                Math.Max(1,plan.NormalCount + HeavyWeight*plan.WeightCount), MidpointRounding.AwayFromZero);
            bool light = kind == GunArmyEnemyBalanceClass.Normal || kind == GunArmyEnemyBalanceClass.Assault;
            bool heavy = kind == GunArmyEnemyBalanceClass.Weight;
            long pool = light ? normal : heavy ? front-normal : bosses;
            int count = light ? plan.NormalCount : heavy ? plan.WeightCount : plan.BossCount;
            return index < 0 || index >= count ? 0 : pool/count + (index == count-1 ? pool%count : 0);
        }

        // Per-attempt counters. Enemy ownership of the flag also covers the boss escort sweep.
        public static bool TryCreditDefeat(GunArmySaveData data, long reward, ref bool claimed,
            ref long earned, ref long credited, out long delta)
        {
            delta = 0;
            if (claimed || data == null || reward < 0) return false;
            claimed = true;
            earned = reward > long.MaxValue - earned ? long.MaxValue : earned + reward;
            long total = GunArmyProgression.ApplyCoinMultipliers(earned, data);
            if (total > credited)
            {
                delta = total - credited;
                credited = total;
                GunArmySave.AddCoins(data, delta);
            }
            return true;
        }

        static readonly int[] Waves = {10,20,30,40,50,60,80,100,120,150,180,200};
        static readonly float[] Bonus = {1,2,3.5f,5,7,9,14,20,28,42,60,80};
        public static float Gain(int wave)
        {
            for (int i=1;i<Waves.Length;i++)
                if (wave<=Waves[i]) return Mathf.Lerp(Bonus[i-1],Bonus[i],
                    Mathf.InverseLerp(Waves[i-1],Waves[i],wave));
            return 80;
        }

        static readonly double[] Weights = {100,9,1,.12,.015,.0018,.0002};
        public static double Weight(GunArmySaveData data, WeaponProgressData p, int i)
        {
            int level = p.Unlocked ? Math.Max(1,p.Level) : 1;
            double growth = 1 + Math.Min(2, (data.HighestWave-1)*StageFactor +
                data.RebirthCount*RebirthFactor + (level-1)*LevelFactor);
            bool previous = i == 0 || (p.AcquiredQualities & (1 << (i-1))) != 0;
            return Weights[i] * Math.Pow(growth, i * QualityExponent) * (previous ? 1 : MissingPrevious);
        }

        static double TotalWeight(GunArmySaveData data, WeaponProgressData progress)
        {
            double total = 0;
            for (int i=0; i<Weights.Length; i++) total += Weight(data,progress,i);
            return total;
        }

        public static double QualityChance(GunArmySaveData data, WeaponProgressData progress, WeaponQuality quality)
        {
            return Weight(data,progress,(int)quality) / TotalWeight(data,progress);
        }

        public static WeaponQuality SelectQuality(GunArmySaveData data, WeaponProgressData progress, double sample)
        {
            double target = sample * TotalWeight(data,progress);
            for (int i=0; i<Weights.Length-1; i++)
            {
                target -= Weight(data,progress,i);
                if (target < 0) return (WeaponQuality)i;
            }
            return WeaponQuality.Ultimate;
        }

        static readonly WeaponData[] Sorted = WeaponCatalog.All.OrderBy(w=>w.BasePrice).ToArray();

        public enum OfferPool { Low, Current, Advanced, Future, Extreme }

        public readonly struct Candidates
        {
            readonly int start;
            public readonly int Count;
            internal Candidates(int first, int end)
            {
                start = first;
                Count = end - first;
            }
            public WeaponData this[int index] => (uint)index < Count
                ? Sorted[start + index] : throw new ArgumentOutOfRangeException(nameof(index));
        }

        static int UpperBound(long price)
        {
            int first = 0, end = Sorted.Length;
            while (first < end)
            {
                int mid = (first + end) / 2;
                if (Sorted[mid].BasePrice <= price) first = mid + 1;
                else end = mid;
            }
            return first;
        }

        public static Candidates Pool(int wave, OfferPool pool)
        {
            int s = Mathf.Clamp(wave, 1, GunArmyLevelDesign.MaximumLevel);
            long g = Income(s);
            int seconds = s <= EarlyEnd ? EarlySeconds : s <= MidEnd ? MidSeconds : LateSeconds;
            int low = UpperBound(g * seconds / 150);
            int current = UpperBound(g);
            long budget = 0;
            int window = s <= EarlyEnd ? EarlyWindow : LaterWindow;
            for (int i = 0; i < window; i++) budget += Income(s + i);
            int advanced = UpperBound((budget * BudgetTenths + 5) / 10);
            if (pool == OfferPool.Future || pool == OfferPool.Extreme)
            {
                int future = UpperBound(Income(s + NearOffset));
                if (pool == OfferPool.Extreme)
                {
                    int extreme = UpperBound(Income(s + FarOffset));
                    if (extreme > future) return new Candidates(future, extreme);
                }
                if (future > advanced) return new Candidates(advanced, future);
                // Model fallback when no more expensive tier exists.
                int tail = pool == OfferPool.Extreme ? 1 : 3;
                return new Candidates(Math.Max(0, Sorted.Length - tail), Sorted.Length);
            }
            if (pool == OfferPool.Advanced && advanced > current)
                return new Candidates(current, advanced);
            if (pool != OfferPool.Low && current > low)
                return new Candidates(low, current);
            return new Candidates(0, Math.Max(1, low));
        }

        // Future offers include a 4% chance of selecting the extreme pool.
        public const int TicketCount = 100 * FutureTickets;
        public static OfferPool SelectPool(bool boosted, int ticket)
        {
            var limits = boosted ? Boosted : Regular;
            int bucket = ticket / FutureTickets;
            if (bucket < limits[0]) return OfferPool.Low;
            if (bucket < limits[1]) return OfferPool.Current;
            if (bucket < limits[2]) return OfferPool.Advanced;
            return ticket % FutureTickets < ExtremeTickets ? OfferPool.Extreme : OfferPool.Future;
        }

        public static void AfterPurchase(GunArmySaveData data)
        {
            long threshold = GunArmyProgression.ApplyCoinMultipliers(Income(data.CurrentWave), data);
            data.EnhancedDraws = data.Coins < threshold ? BoostDrawCount : 0;
        }

        // Only a new quote consumes a draw. Reopening restores the locked price and item.
        public static bool OpenOffer(GunArmySaveData data, bool skip, out WeaponData weapon, out WeaponQuality quality)
        {
            if (!skip && data.HasPendingChestOffer)
            {
                weapon = WeaponCatalog.Get(data.PendingChestOfferType);
                quality = data.PendingChestOfferQuality;
                return false;
            }
            weapon = Roll(data, out quality);
            data.HasPendingChestOffer = true;
            data.PendingChestOfferType = weapon.Type;
            data.PendingChestOfferQuality = quality;
            data.PendingChestOfferPrice = Price(data, weapon, quality);
            data.FirstChestOfferGenerated = true;
            return true;
        }

        static bool FirstRunAt(GunArmySaveData d, int wave) =>
            d != null && d.RebirthCount == 0 && d.CurrentWave == wave && d.HighestWave == wave;

        static bool HasShinyOrBetter(GunArmySaveData d) =>
            d.WeaponCollection.Exists(p => p.Type == WeaponType.Pistol &&
                ((p.Unlocked && p.Quality >= WeaponQuality.Shiny) || (p.AcquiredQualities & 0x7e) != 0));

        public static bool IsStarterDiscount(WeaponData weapon, WeaponQuality quality, long price) =>
            weapon.Type == WeaponType.Pistol && quality == WeaponQuality.Shiny &&
            price == TutorialPrice && price < GunArmyProgression.GetOfferPrice(weapon,quality);

        // Keep the selected item on rebirth, but the introductory price belongs to the first run.
        public static void EndStarterDiscount(GunArmySaveData d)
        {
            if (!d.HasPendingChestOffer) return;
            var weapon = WeaponCatalog.Get(d.PendingChestOfferType);
            if (IsStarterDiscount(weapon,d.PendingChestOfferQuality,d.PendingChestOfferPrice))
                d.PendingChestOfferPrice = GunArmyProgression.GetOfferPrice(weapon,d.PendingChestOfferQuality);
        }

        public static string OfferBenefit(WeaponQuality quality) =>
            quality == WeaponQuality.Normal ? string.Empty :
            $"同等级普通法器伤害的 {PowerFactor(quality)} 倍";

        public static string OfferNote(WeaponData weapon, WeaponQuality quality, long price, WeaponProgressData p)
        {
            if (IsStarterDiscount(weapon,quality,price))
                return $"首购 {price} 金币（原价 {GunArmyProgression.GetOfferPrice(weapon,quality)}）";
            if (p.Unlocked && p.Quality > quality)
                return $"保留{GunArmyProgression.QualityName(p.Quality)}品质，经验 +{GunArmyProgression.QualityExperience(quality)}";
            return string.Empty;
        }

        public static long Price(GunArmySaveData d, WeaponData w, WeaponQuality q)
        {
            if (FirstRunAt(d,4) && w.Type == WeaponType.Pistol && q == WeaponQuality.Shiny &&
                !HasShinyOrBetter(d)) return TutorialPrice;
            return GunArmyProgression.GetOfferPrice(w,q);
        }

        public static WeaponData Roll(GunArmySaveData d, out WeaponQuality quality)
        {
            int s=d.CurrentWave;
            bool boost=d.EnhancedDraws>0;
            if (boost) d.EnhancedDraws--;
            if (FirstRunAt(d,s) && (s>=2 && s<=5)
                && (d.TutorialDraws & (1<<s))==0)
            {
                d.TutorialDraws |= 1<<s;
                if (s==3)
                {
                    quality=WeaponQuality.Normal;
                    return WeaponCatalog.Get(WeaponType.Arkham); // 八卦镜
                }
                quality=s==5 ? WeaponQuality.Electric : WeaponQuality.Shiny;
                return WeaponCatalog.Pistol;
            }
            var candidates = Pool(s, SelectPool(boost, Random.Range(0, TicketCount)));
            var w = candidates[Random.Range(0, candidates.Count)];
            var p=GunArmyProgression.FindOrCreate(d.WeaponCollection,w.Type);
            // Two integer draws keep rare qualities from being rounded to a float-sized grid.
            const int range = 1 << 24;
            double sample = (Random.Range(0,range) + Random.Range(0,range)/(double)range) / range;
            quality = SelectQuality(d,p,sample);
            return w;
        }
    }
}
