using System;
using UnityEditor;
using UnityEngine;

namespace GunArmy
{
    public static class GunArmyDropChecks
    {
        [MenuItem("GunArmy/Economy/Verify kill rewards")]
        public static void Verify() => Debug.Log(Check());

        static void Require(bool valid, string label)
        {
            if (!valid) throw new InvalidOperationException(label);
        }

        static void Kill(GunArmySaveData wallet, long reward, ref long earned, ref long credited)
        {
            long start = wallet.Coins, expected = earned + reward;
            long after = (long)Math.Floor(expected * (decimal)wallet.CoinMultiplier);
            long change = after - credited;
            bool claimed = false;
            Require(GunArmyEconomy.TryCreditDefeat(wallet, reward, ref claimed,
                ref earned, ref credited, out long delta) && delta == change &&
                wallet.Coins == start + change, "immediate credit");
            Require(!GunArmyEconomy.TryCreditDefeat(wallet, reward, ref claimed,
                ref earned, ref credited, out delta) && delta == 0 &&
                wallet.Coins == start + change && earned == expected && credited == after, "duplicate");
        }

        static int Run(GunArmyLevelPlan plan, float factor)
        {
            long total = (long)Math.Round(51d * Math.Pow(1.12, plan.Level - 1));
            long bosses = plan.BossCount == 0 ? 0 : (long)Math.Round(total * .2m);
            long front = total - bosses;
            long normal = (long)Math.Round((decimal)front * plan.NormalCount /
                (plan.NormalCount + 2 * plan.WeightCount), MidpointRounding.AwayFromZero);
            var wallet = new GunArmySaveData { Coins = 37, CoinMultiplier = factor };
            long earned = 0, credited = 0;
            // Boss first also exercises the final escort payout in reverse order.
            void Group(GunArmyEnemyBalanceClass kind, int count, long pool)
            {
                for (int i = count - 1; i >= 0; --i)
                {
                    long reward = GunArmyEconomy.Drop(plan,kind,i);
                    Require(reward == pool/count + (i == count-1 ? pool%count : 0), "split " + plan.Level);
                    Kill(wallet, reward, ref earned, ref credited);
                }
            }
            Group(plan.UsesBoss2Health ? GunArmyEnemyBalanceClass.Boss2 : GunArmyEnemyBalanceClass.Boss1,
                plan.BossCount,bosses);
            Group(GunArmyEnemyBalanceClass.Weight,plan.WeightCount,front-normal);
            Group(GunArmyEnemyBalanceClass.Normal,plan.NormalCount,normal);
            Require(earned == total && wallet.Coins == 37 + (long)Math.Floor(total*(decimal)factor),
                "wave total " + plan.Level);
            return plan.TotalPlannedCount;
        }

        public static string Check()
        {
            int single = 0, dual = 0, kills = 0;
            long firstFour = 0;
            for (int s=1;s<=200;s++)
            {
                var plan = GunArmyLevelDesign.GetPlan(s);
                if (plan.BossCount == 1) single++;
                if (plan.BossCount == 2) dual++;
                if (s<=4) firstFour += GunArmyEconomy.Income(s);
                kills += Run(plan,1f) + Run(plan,1.5f) + Run(plan,32.2f);
            }
            Require(single>0 && dual>0 && firstFour==244, "coverage");
            Run(new GunArmyLevelPlan(1,false,false,1,3,2,1,1,1,1),1.5f);
            Require(GunArmyLevelDesign.BaseCoinReward(1,GunArmyEnemyBalanceClass.Mechanism)==0,"mechanism");

            var wallet = new GunArmySaveData { CoinMultiplier=1.5f };
            long earned=0, credited=0;
            Kill(wallet,5,ref earned,ref credited);
            // A failed attempt keeps paid coins, but fractional carry belongs to that attempt.
            earned=credited=0;
            Kill(wallet,5,ref earned,ref credited);
            Require(wallet.Coins==14,"retry");
            wallet.Coins=long.MaxValue-2;
            wallet.CoinMultiplier=float.MaxValue;
            bool claimed=false;
            GunArmyEconomy.TryCreditDefeat(wallet,long.MaxValue,ref claimed,ref earned,ref credited,out _);
            Require(wallet.Coins==long.MaxValue && earned==long.MaxValue && credited==long.MaxValue,"overflow");
            Require(GunArmyProgression.FormatCoins(317655725426L)=="317.7B" &&
                GunArmyProgression.FormatCoins(long.MaxValue)=="9.2Qi","display");
            return $"PASS single={single}, dual={dual}, kills={kills}, duplicates={kills}, retry=14, cap={wallet.Coins}";
        }
    }
}
