using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GunArmy
{
    // Pure catalog and plan checks. No scene, player save, network or random draws.
    public static class GunArmyEconomyBaseline
    {
        [MenuItem("GunArmy/Economy/Verify baseline")]
        public static void Verify() => Debug.Log(Check());

        public static string Check()
        {
            var weapons = WeaponCatalog.All;
            if (weapons.Length != 40 || weapons.Select(w => w.Type).Distinct().Count() != 40 ||
                Enum.GetValues(typeof(WeaponQuality)).Length != 7 || GunArmyLevelDesign.MaximumLevel != 200)
                throw new InvalidOperationException("Unexpected economy catalog size");
            long[] prices = {1,12,180,1800,20000,300000,5000000};
            int[] xp = {1,2,4,7,11,16,24};
            int[] power = {1,2,5,15,50,150,1000};
            for (int i=0; i<7; i++)
            {
                var q = (WeaponQuality)i;
                if (GunArmyProgression.QualityMultiplier(q) != power[i] ||
                    GunArmyProgression.QualityExperience(q) != xp[i])
                    throw new InvalidOperationException("Quality " + q);
                foreach (var w in weapons)
                    if (GunArmyProgression.GetOfferPrice(w,q) != checked(w.BasePrice*prices[i]))
                        throw new InvalidOperationException("Price " + w.Type + " " + q);
            }
            long total=0;
            for (int s=1; s<=200; s++)
            {
                var plan = GunArmyLevelDesign.GetPlan(s);
                long sum=0;
                for (int j=0;j<plan.NormalCount;j++) sum+=GunArmyEconomy.Drop(plan,GunArmyEnemyBalanceClass.Normal,j);
                for (int j=0;j<plan.WeightCount;j++) sum+=GunArmyEconomy.Drop(plan,GunArmyEnemyBalanceClass.Weight,j);
                for (int j=0;j<plan.BossCount;j++) sum+=GunArmyEconomy.Drop(plan,
                    plan.UsesBoss2Health ? GunArmyEnemyBalanceClass.Boss2 : GunArmyEnemyBalanceClass.Boss1,j);
                if (sum!=(long)Math.Round(51d*Math.Pow(1.12,s-1)) || sum!=GunArmyProgression.StandardWaveBaseCoins(s))
                    throw new InvalidOperationException("Income at wave " + s);
                total+=sum;
            }
            return $"PASS 40 weapons, 7 qualities, 280 prices, 200 waves, total={total}";
        }
    }
}
