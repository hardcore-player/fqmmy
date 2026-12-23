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

        public static string Compare(string path)
        {
            int corrected = 0, rows = 0;
            foreach (var line in File.ReadAllLines(path).Skip(1))
            {
                var c = line.Split(',');
                var d = new GunArmySaveData { HighestWave=int.Parse(c[0]), RebirthCount=int.Parse(c[1]) };
                var p = new WeaponProgressData { Level=int.Parse(c[2]), Unlocked=c[3]!="无" };
                for (int i=0;i<7;i++)
                    if (c[3].Split('/').Contains(GunArmyProgression.QualityName((WeaponQuality)i)))
                        p.AcquiredQualities |= 1<<i;
                bool different=false;
                for (int i=0;i<7;i++)
                {
                    var q=(WeaponQuality)i;
                    double expected=double.Parse(c[4+i],CultureInfo.InvariantCulture);
                    double chance=GunArmyEconomy.QualityChance(d,p,q);
                    if (Math.Abs(chance*100-expected)<=0.000000051) continue;
                    different=true;
                    Require(!p.Unlocked && p.Level>1 &&
                        chance==GunArmyEconomy.QualityChance(d,new WeaponProgressData(),q),"model "+line);
                }
                rows++;
                if (different) corrected++;
            }
            return $"rows={rows}, unowned level corrections={corrected}";
        }

        public static string Check()
        {
            double[] basis={100,9,1,.12,.015,.0018,.0002};
            int[] xp={1,2,4,7,11,16,24};
            int[] power={1,2,5,15,50,150,1000};
            foreach(int level in new[]{1,4,5,6,10,30})
                Require(Math.Abs(GunArmyProgression.DamageFactor(level,WeaponQuality.Normal) /
                    (Math.Pow(2,Math.Min(4,level-1))*Math.Pow(1.2,Math.Max(0,level-5))) - 1) < 0.00001, "growth "+level);
            string[] names={"普通","闪亮","电能","宇宙","神秘","传说","究极"};
            int distributions=0;
            foreach(int stage in new[]{1,30,200})
            foreach(int rebirth in new[]{0,3})
            foreach(int level in new[]{1,12,40})
            for(int mask=0;mask<128;mask++)
            {
                var d=new GunArmySaveData { HighestWave=stage, RebirthCount=rebirth };
                var p=new WeaponProgressData { AcquiredQualities=mask, Unlocked=mask!=0, Level=level };
                double f=Math.Min(3,1+(stage-1)/100d+rebirth*.06+(mask==0?0:level-1)*.02);
                double previous=1, sum=0;
                for(int i=0;i<7;i++)
                {
                    var q=(WeaponQuality)i;
                    double expected=basis[i]*Math.Pow(f,.6*i)*(i>0 && (mask&(1<<(i-1)))==0?.4:1);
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
