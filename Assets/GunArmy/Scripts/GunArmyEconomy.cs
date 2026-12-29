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
        const int EarlyEnd = 30, TutorialPrice = 60;
        const int NearOffset = 30, FarOffset = 70;
        const int EarlyWindow = 4, LaterWindow = 5, BudgetTenths = 9;
        const double MissingPrevious = .4;
        const decimal LowBudgetShare = .7m;
        public const int BoostDrawCount = 3;
        static readonly long[] Prices = {1,12,180,1800,20000,300000,5000000};
        static readonly int[] Power = {1,2,5,15,50,150,1000};
        public static long PriceFactor(WeaponQuality q) => (uint)q < Prices.Length ? Prices[(int)q] : 1;
        public static int PowerFactor(WeaponQuality q) => (uint)q < Power.Length ? Power[(int)q] : 1;

        // Asset bands are measured in current-wave incomes. Collection value is capped
        // so one rare drop cannot permanently saturate the probability bands.
        public static int AssetBand(GunArmySaveData d)
        {
            if (d == null) return 0;
            decimal income=Math.Max(1L,WaveIncome(d.CurrentWave,d));
            decimal collection=0;
            ulong owned=0;
            if(d.WeaponCollection!=null)
                foreach(var p in d.WeaponCollection)
                {
                    if(p==null || !p.Unlocked || (uint)p.Type>=WeaponCatalog.All.Length) continue;
                    ulong bit=1UL<<(int)p.Type;
                    if((owned&bit)!=0) continue;
                    owned|=bit;
                    collection+=WeaponCatalog.Get(p.Type).BasePrice*.25m;
                    if(collection>=5m*income) break;
                }
            decimal units=Math.Max(0L,d.Coins)/income+Math.Min(5m,collection/income);
            return units >= 15 ? 3 : units >= 6 ? 2 : units >= 2 ? 1 : 0;
        }

        static readonly double[,] PoolOdds = {
            {42,26,20,11.52,.48}, {34,26,23,16.2,.8},
            {26,24,26,22.5,1.5}, {20,22,28,27,3}
        };
        static readonly double[,] TierOdds = {
            {90,8.5,1.2,.25,.045,.0045,.0005},
            {84,12,3,.8,.17,.027,.003},
            {76,16,6,1.6,.35,.045,.005},
            {68,19,9,3.2,.7,.09,.01}
        };
        // Keep engine calls outside deterministic simulations run with the Unity Mono runtime.
        static int LiveRange(int min,int max) => Random.Range(min,max);
        static double Sample(System.Random rng) => rng!=null ? rng.NextDouble() : (LiveRange(0,1<<24) + LiveRange(0,1<<24)/(double)(1<<24))/(1<<24);
        public static double QualityOdds(int band, int tier) => TierOdds[Mathf.Clamp(band,0,3),tier];
        public static OfferPool AssetPool(int band, double sample)
        {
            for (int i=0;i<4;i++) if ((sample-=PoolOdds[Mathf.Clamp(band,0,3),i]/100d)<0) return (OfferPool)i;
            return OfferPool.Extreme;
        }

        static readonly int[] LevelNodes={1,3,5,7,10,13,16};
        static readonly decimal[] PriceNodes={1m,1.5m,2.2m,3.2m,5.5m,9m,15m};
        public static decimal LevelPrice(int level)
        {
            var lv=LevelNodes;
            var cost=PriceNodes;
            level=Mathf.Clamp(level,1,16);
            for(int i=1;i<lv.Length;i++)
                if(level<=lv[i]) return cost[i-1]+(cost[i]-cost[i-1])*(level-lv[i-1])/(lv[i]-lv[i-1]);
            return cost[cost.Length-1];
        }

        public static int QuoteLevel(int wave, bool advanced, System.Random rng=null)
        {
            LevelRange(wave,advanced,out int lo,out int hi);
            return rng==null ? LiveRange(lo,hi+1) : rng.Next(lo,hi+1);
        }

        public static void LevelRange(int wave,bool advanced,out int lo,out int hi)
        {
            int s=Mathf.Clamp(wave,1,200);
            if(s<=10) lo=hi=1;
            else if(s<=30) {lo=advanced?2:1;hi=advanced?3:2;}
            else if(s<=50) {lo=advanced?3:2;hi=advanced?5:3;}
            else if(s<=80) {lo=advanced?5:3;hi=advanced?7:5;}
            else if(s<=120) {lo=advanced?7:5;hi=advanced?10:7;}
            else if(s<=160) {lo=advanced?10:7;hi=advanced?13:10;}
            else {lo=advanced?13:10;hi=advanced?16:13;}
        }

        public static long LevelAdjustedPrice(long basePrice,int level)
        {
            decimal value=(decimal)basePrice*LevelPrice(level);
            return value>=long.MaxValue ? long.MaxValue : (long)decimal.Ceiling(value);
        }

        // Catalog prices have large gaps at later waves. Normalize new quotes to the
        // current income so five low-pool normal offers average 3.5 wave incomes.
        // The resulting price is saved with the quote and never recalculated on reopen.
        // Leave room for four higher pools. Rebirth moves affordable types forward.
        static Candidates LowPool(int wave, long income)
        {
            int end=UpperBound((long)(income*LowBudgetShare/MeanLevelPrice(wave,false)));
            end=Mathf.Clamp(end,2,Sorted.Length-4);
            // Keep two comparable choices even during a star-tier transition.
            // Advance only when both items from the next bracket fit the budget.
            while(end>2 && Sorted[end-1].BasePrice>Sorted[end-2].BasePrice*1.6m) end--;
            return new Candidates(end-2,end);
        }

        static decimal MeanLevelPrice(int wave,bool advanced)
        {
            LevelRange(wave,advanced,out int lo,out int hi);
            decimal sum=0;
            for(int i=lo;i<=hi;i++) sum+=LevelPrice(i);
            return sum/(hi-lo+1);
        }

        public static long WaveIncome(int wave,GunArmySaveData data) =>
            data==null ? Income(wave) : GunArmyProgression.ApplyCoinMultipliers(Income(wave),data);

        public static decimal WavePriceScale(int wave,GunArmySaveData data=null)
        {
            int s=Mathf.Clamp(wave,1,GunArmyLevelDesign.MaximumLevel);
            long income=WaveIncome(s,data);
            var low=LowPool(s,income);
            decimal baseSum=0;
            for(int i=0;i<low.Count;i++) baseSum+=low[i].BasePrice;
            decimal mean=baseSum/low.Count * MeanLevelPrice(s,false);
            return income*LowBudgetShare/mean;
        }

        public static long QuotePrice(GunArmySaveData data,WeaponData w,WeaponQuality q,int level)
        {
            decimal value=(decimal)GunArmyProgression.GetOfferPrice(w,q)*LevelPrice(level);
            decimal scale=WavePriceScale(data.CurrentWave,data);
            if(scale>=long.MaxValue/value) return long.MaxValue;
            return Math.Max(1L,(long)decimal.Ceiling(value*scale));
        }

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

        public static double Weight(GunArmySaveData data, WeaponProgressData p, int i) =>
            Weight(AssetBand(data),p,i);

        static double Weight(int band, WeaponProgressData p, int i)
        {
            double weight=QualityOdds(band,0);
            for(int tier=1;tier<=i;tier++)
            {
                bool previous=(p.AcquiredQualities & (1<<(tier-1)))!=0;
                weight=Math.Min(weight*.99d,QualityOdds(band,tier)*(previous?1d:MissingPrevious));
            }
            return weight;
        }
        static double TotalWeight(int band, WeaponProgressData p)
        {
            double total=0;
            for(int i=0;i<7;i++) total+=Weight(band,p,i);
            return total;
        }

        public static double QualityChance(GunArmySaveData data, WeaponProgressData p, WeaponQuality q)
        {
            int band=AssetBand(data);
            return Weight(band,p,(int)q)/TotalWeight(band,p);
        }

        public static WeaponQuality SelectQuality(GunArmySaveData data, WeaponProgressData p,double sample) =>
            SelectQuality(AssetBand(data),p,sample);

        static WeaponQuality SelectQuality(int band, WeaponProgressData p,double sample)
        {
            double target=sample*TotalWeight(band,p);
            for(int i=0;i<6;i++) if((target-=Weight(band,p,i))<0) return (WeaponQuality)i;
            return WeaponQuality.Ultimate;
        }
        static readonly WeaponData[] Sorted = WeaponCatalog.All.OrderBy(w=>w.BasePrice).ToArray();

        public enum OfferPool { Low, Current, Advanced, Future, Extreme }

        public readonly struct Candidates
        {
            readonly int start;
            public readonly int Count;
            internal readonly int End;
            internal Candidates(int first, int end)
            {
                start = first;
                Count = end - first;
                End = end;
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

        public static Candidates Pool(int wave, OfferPool pool,GunArmySaveData data=null)
        {
            int s = Mathf.Clamp(wave, 1, GunArmyLevelDesign.MaximumLevel);
            long g = WaveIncome(s,data);
            var lowPool=LowPool(s,g);
            int low=lowPool.End;
            if(pool==OfferPool.Low) return lowPool;
            decimal scale=WavePriceScale(s,data);
            // Partition by expected normal-quality price. Reserve one distinct type for
            // each later pool when the catalog skips a whole price range.
            int n=Sorted.Length;
            int current=PoolEnd(low,n-3,g*1.6m,scale*MeanLevelPrice(s,false));
            if(pool==OfferPool.Current) return new Candidates(low,current);
            decimal budget=0;
            int window=s<=EarlyEnd ? EarlyWindow : LaterWindow;
            for(int i=0;i<window;i++) budget+=WaveIncome(s+i,data);
            decimal advancedScale=scale*MeanLevelPrice(s,true);
            int advanced=PoolEnd(current,n-2,budget*BudgetTenths/10m,advancedScale);
            if(pool==OfferPool.Advanced) return new Candidates(current,advanced);
            int future=PoolEnd(advanced,n-1,WaveIncome(s+NearOffset,data),advancedScale);
            if(pool==OfferPool.Future) return new Candidates(advanced,future);
            int extreme=PoolEnd(future,n,WaveIncome(s+FarOffset,data),advancedScale);
            return new Candidates(future,extreme);
        }

        static int PoolEnd(int previous,int last,decimal budget,decimal factor)
        {
            decimal raw=budget/factor;
            int end=UpperBound(raw>=long.MaxValue ? long.MaxValue : (long)raw);
            return Mathf.Clamp(end,previous+1,last);
        }

        public static void AfterPurchase(GunArmySaveData data)
        {
            long threshold = GunArmyProgression.ApplyCoinMultipliers(Income(data.CurrentWave), data);
            data.EnhancedDraws = data.Coins < threshold ? BoostDrawCount : 0;
        }

        // Only a new quote consumes a draw. Reopening restores the locked price and item.
        public static bool OpenOffer(GunArmySaveData data, bool skip, out WeaponData weapon, out WeaponQuality quality, System.Random rng=null)
        {
            if (!skip && data.HasPendingChestOffer)
            {
                weapon = WeaponCatalog.Get(data.PendingChestOfferType);
                quality = data.PendingChestOfferQuality;
                return false;
            }
            int tutorialBefore=data.TutorialDraws;
            weapon = Roll(data, out quality, out bool advancedPool,rng);
            bool tutorial=data.TutorialDraws!=tutorialBefore;
            data.HasPendingChestOffer = true;
            data.PendingChestOfferType = weapon.Type;
            data.PendingChestOfferQuality = quality;
            bool advanced = advancedPool || quality >= WeaponQuality.Electric;
            data.PendingChestOfferLevel = tutorial ? 1 : QuoteLevel(data.CurrentWave,advanced,rng);
            data.PendingChestOfferPrice = tutorial ? Price(data,weapon,quality,true) : Price(data,weapon,quality);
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
            return IsStarterDiscount(weapon, quality, price)
                ? $"首购 {price} 金币（原价 {GunArmyProgression.GetOfferPrice(weapon,quality)}）"
                : AcquisitionNote(weapon, quality, p);
        }

        public static string AcquisitionNote(WeaponData weapon, WeaponQuality quality, WeaponProgressData p)
        {
            if (!p.Unlocked) return $"购买后获得{GunArmyProgression.QualityName(quality)}{weapon.DisplayName}";
            string current = GunArmyProgression.QualityName(p.Quality);
            if (GunArmyProgression.WillMutate(p, quality))
                return $"购买后将替换原有的{current}{weapon.DisplayName}";
            return p.Quality == quality ? "形态不变，购买后增加经验" : $"保留{current}形态，购买后增加经验";
        }

        public static long Price(GunArmySaveData d, WeaponData w, WeaponQuality q, bool tutorial=false)
        {
            if (FirstRunAt(d,4) && w.Type == WeaponType.Pistol && q == WeaponQuality.Shiny &&
                !HasShinyOrBetter(d)) return TutorialPrice;
            long basePrice=GunArmyProgression.GetOfferPrice(w,q);
            if(tutorial || d==null || !d.HasPendingChestOffer) return basePrice;
            return QuotePrice(d,w,q,d.PendingChestOfferLevel);
        }

        static WeaponData Roll(GunArmySaveData d, out WeaponQuality quality, out bool advanced,System.Random rng)
        {
            int s=d.CurrentWave;
            advanced=false;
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
            int band=AssetBand(d);
            var pool=AssetPool(band,Sample(rng));
            advanced=pool>=OfferPool.Advanced;
            var candidates = Pool(s,pool,d);
            var w = candidates[rng==null ? LiveRange(0,candidates.Count) : rng.Next(candidates.Count)];
            var p=GunArmyProgression.FindOrCreate(d.WeaponCollection,w.Type);
            quality=SelectQuality(band,p,Sample(rng));
            return w;
        }
    }
}
