using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GunArmy
{
    public static class GunArmyQualityChecks
    {
        [MenuItem("GunArmy/Economy/Verify quality and experience")]
        public static void Verify() => Debug.Log(Check());
        static void Require(bool ok, string msg)
        {
            if (!ok) throw new InvalidOperationException(msg);
        }

        // Export normalized chances for each possible acquisition history.
        public static string ExportOdds(string path)
        {
            using var file=new StreamWriter(path,false,new System.Text.UTF8Encoding(true));
            file.WriteLine("资产档,已获形态位图,普通%,闪光%,闪电%,宇宙%,神秘%,传说%,究极%");
            for(int band=0;band<4;band++)
            for(int mask=0;mask<128;mask++)
            {
                var d=new GunArmySaveData {Coins=new long[]{0,102,306,765}[band]};
                var p=new WeaponProgressData {AcquiredQualities=mask,Unlocked=mask!=0};
                file.WriteLine($"{(char)('A'+band)},{mask},"+string.Join(",",Enumerable.Range(0,7)
                    .Select(i=>(100*GunArmyEconomy.QualityChance(d,p,(WeaponQuality)i)).ToString("F8",CultureInfo.InvariantCulture))));
            }
            return "512 probability rows";
        }

        public static string Check()
        {
            double[,] basis={
                {90,8.5,1.2,.25,.045,.0045,.0005},
                {84,12,3,.8,.17,.027,.003},
                {76,16,6,1.6,.35,.045,.005},
                {68,19,9,3.2,.7,.09,.01}
            };
            int[] xp={1,2,4,7,11,16,24};
            int[] power={1,2,5,15,50,150,1000};
            foreach(int level in new[]{1,4,5,6,10,30})
                Require(Math.Abs(GunArmyProgression.DamageFactor(level,WeaponQuality.Normal) /
                    (Math.Pow(2,Math.Min(4,level-1))*Math.Pow(1.2,Math.Max(0,level-5))) - 1) < 0.00001, "growth "+level);
            string[] names={"普通","闪光","闪电","宇宙","神秘","传说","究极"};
            int distributions=0;
            for(int band=0;band<4;band++)
            foreach(int level in new[]{1,12,40})
            for(int mask=0;mask<128;mask++)
            {
                var d=new GunArmySaveData { CurrentWave=1, Coins=new long[]{0,102,306,765}[band] };
                Require(GunArmyEconomy.AssetBand(d)==band,"asset band");
                var p=new WeaponProgressData { AcquiredQualities=mask, Unlocked=mask!=0, Level=level };
                double previous=1, sum=0, expectedWeight=basis[band,0];
                for(int i=0;i<7;i++)
                {
                    var q=(WeaponQuality)i;
                    if(i>0) expectedWeight=Math.Min(expectedWeight*.99,
                        basis[band,i]*((mask&(1<<(i-1)))==0?.4:1));
                    double expected=expectedWeight;
                    Require(Math.Abs(GunArmyEconomy.Weight(d,p,i)-expected)<1e-11,"weight");
                    double chance=GunArmyEconomy.QualityChance(d,p,q);
                    Require(chance>0 && chance<previous,"order");
                    Require(GunArmyEconomy.SelectQuality(d,p,sum+chance/2)==q,"selection");
                    previous=chance;
                    sum+=chance;
                }
                Require(Math.Abs(sum-1)<1e-12,"total");
                distributions++;
            }
            int pairs=0;
            foreach(var w in WeaponCatalog.All)
            for(int i=0;i<7;i++)
            for(int j=0;j<7;j++)
            {
                var d=new GunArmySaveData();
                var p=GunArmyProgression.FindOrCreate(d.WeaponCollection,w.Type);
                var first=(WeaponQuality)i;
                GunArmyProgression.Acquire(d,p,first);
                Require(p.Unlocked && p.Level==1 && p.Experience==0 && p.Quality==first &&
                    p.AcquiredQualities==(1<<i) && GunArmyProgression.QualityName(first)==names[i],"first");
                var slot=new GunArmyTurretPlacementData {Type=w.Type,Quality=first};
                d.Turrets.Add(slot);
                GunArmyProgression.Acquire(d,p,(WeaponQuality)j);
                int highest=Math.Max(i,j);
                Require((int)p.Quality==highest && slot.Quality==p.Quality &&
                    p.AcquiredQualities==((1<<i)|(1<<j)),"inheritance");
                // 1 + 3 + ... + (2n-1) = n squared.
                Require((p.Level-1)*(p.Level-1)+p.Experience==xp[j] &&
                    p.Experience>=0 && p.Experience<2*p.Level-1,"duplicate xp");
                Require(Mathf.Approximately(GunArmyProgression.GetDps(w,p),
                    w.BaseDps*Mathf.Pow(2,p.Level-1)*power[highest]),"damage");
                pairs++;
            }
            long max=WeaponCatalog.All.Max(w=>GunArmyProgression.GetOfferPrice(w,WeaponQuality.Ultimate));
            Require(max==1120000000000000000L,"maximum price");
            return $"PASS distributions={distributions}, pairs={pairs}, maximum={max}";
        }
    }
}
