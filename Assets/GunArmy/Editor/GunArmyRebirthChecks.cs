using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GunArmy
{
    public static class GunArmyRebirthChecks
    {
        [MenuItem("GunArmy/Economy/Verify rebirth")]
        public static void Verify() => Debug.Log(Check());

        static void Require(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }

        static long Base(int cleared)
        {
            long sum = 0;
            for (int i=0;i<cleared;i++) sum += (long)Math.Round(51d*Math.Pow(1.12,i));
            return sum;
        }

        static float ExpectedGain(int wave)
        {
            int[] stages={1,10,20,30,40,50,60,80,100,120,150,180,200};
            double[] bonus={1,1,2,3.5,5,7,9,14,20,28,42,60,80};
            int i=1;
            while(stages[i]<wave) i++;
            double t=(double)(wave-stages[i-1])/(stages[i]-stages[i-1]);
            return (float)(bonus[i-1]+t*(bonus[i]-bonus[i-1]));
        }

        public static string Check()
        {
            var run=GunArmySave.CreateNew();
            run.TutorialDraws=60;
            Require(GunArmyProgression.RunHealthFactor(run,200)==1,"first run");
            int[] waves={9,15,20,30,40,50};
            float[] totals={2,3.5f,5.5f,9,14,21};
            for(int i=0;i<waves.Length;i++)
            {
                int h=waves[i];
                run.CurrentWave=run.HighestWave=h;
                GunArmyProgression.RecordFailure(run);
                Require(GunArmyProgression.TryRebirth(run) && run.CoinMultiplier==totals[i],"sequence");
                run.HighestWave=run.CurrentWave=h+6;
                run=GunArmySave.Deserialize(GunArmySave.Serialize(run));
                Require(run.RebirthReferenceWave==h && run.TutorialDraws==60,"snapshot");
                for(int j=-1;j<=6;j++)
                {
                    double expected=1+.004*(i+1)*Math.Clamp(j,0,5);
                    for(int retry=0;retry<2;retry++)
                        Require(Math.Abs(GunArmyProgression.RunHealthFactor(run,h+j)-expected)<1e-10,"ramp");
                }
            }
            var legacy=GunArmySave.Deserialize(@"{""SaveVersion"":14,""HighestWave"":64,""CurrentWave"":12,""RebirthCount"":9}");
            Require(legacy.RebirthReferenceWave==64 && GunArmyProgression.RunHealthFactor(legacy,69)==1.12,"legacy cap");
            for(int s=1;s<=200;s++)
            {
                var sample = new GunArmySaveData { CurrentWave=s, HighestWave=200,
                    CoinMultiplier=1.5f, Coins=37, PendingOfflineReward=123456L, OnlineRewardBasis=800L };
                Require(!GunArmyProgression.TryRebirth(sample) && sample.Coins==37,"locked");
                Require(GunArmyProgression.RecordFailure(sample) && !GunArmyProgression.RecordFailure(sample)
                    && sample.CurrentWave==s && sample.Coins==37 && sample.RebirthCount==0,"optional retry");
                long reward=(long)Math.Floor(Base(s-1)*.75m);
                float next=GunArmyProgression.NextRebirthMultiplier(sample);
                Require(Mathf.Approximately(next,1.5f+ExpectedGain(s)) &&
                    GunArmyProgression.RebirthReward(s,sample)==reward,"preview " + s);
                Require(GunArmyProgression.TryRebirth(sample) && !GunArmyProgression.TryRebirth(sample) &&
                    sample.Coins==37+reward && sample.CurrentWave==1 && sample.HighestWave==200 &&
                    sample.RebirthCount==1 && sample.CoinMultiplier==next && !sample.RebirthUnlocked &&
                    sample.PendingOfflineReward==123456L && sample.OnlineRewardBasis==800L,"settle " + s);
            }

            var d=GunArmySave.CreateNew();
            d.CurrentWave=d.HighestWave=20;
            d.Coins=123;
            d.Luck=9;
            var p=d.WeaponCollection.Single(x=>x.Unlocked);
            GunArmyProgression.Acquire(d,p,WeaponQuality.Cosmic);
            GunArmyProgression.Acquire(d,p,WeaponQuality.Shiny);
            string before=JsonUtility.ToJson(p);
            int slot=d.Turrets.Single().SlotIndex;
            GunArmyProgression.RecordFailure(d);
            d=GunArmySave.Deserialize(GunArmySave.Serialize(d));
            Require(GunArmyProgression.TryRebirth(d) && d.CoinMultiplier==3 &&
                GunArmyProgression.ApplyCoinMultipliers(51,d)==153 && d.Coins==123+Base(19)/2,"wave20");
            d.CurrentWave=d.HighestWave=50;
            GunArmyProgression.RecordFailure(d);
            Require(GunArmyProgression.TryRebirth(d),"wave50");
            d=GunArmySave.Deserialize(GunArmySave.Serialize(d));
            Require(d.RebirthCount==2 && d.CoinMultiplier==10 && d.Coins==123+Base(19)/2+Base(49)*3/2 &&
                GunArmyProgression.ApplyCoinMultipliers(51,d)==510 && d.Luck==9 && d.HighestWave==50 &&
                d.Turrets.Single().SlotIndex==slot && d.Turrets.Single().Quality==WeaponQuality.Cosmic &&
                JsonUtility.ToJson(d.WeaponCollection.Single(x=>x.Unlocked))==before,"inheritance");

            var final=new GunArmySaveData {CurrentWave=200,HighestWave=200,RebirthUnlocked=true};
            long partial=GunArmyProgression.RebirthReward(200,final);
            long online=GunArmyProgression.OnlineRewardRebirthBasis(final);
            long share=GunArmyProgression.ShareReward(200,final);
            final.CampaignCompleted=true;
            final=GunArmySave.Deserialize(GunArmySave.Serialize(final));
            long full=GunArmyProgression.RebirthReward(200,final);
            Require(partial==Base(199)/2 && full==Base(200)/2 &&
                online==GunArmyProgression.OnlineRewardRebirthBasis(final) &&
                share==GunArmyProgression.ShareReward(200,final),"final wave");
            GunArmyProgression.RecordFailure(final);
            Require(GunArmyProgression.TryRebirth(final) && !GunArmyProgression.TryRebirth(final) &&
                final.Coins==full && !final.CampaignCompleted && final.CoinMultiplier==81,"no repeat");
            var huge=new GunArmySaveData {CoinMultiplier=4000000f,CampaignCompleted=true,CurrentWave=200};
            Require(GunArmyProgression.RebirthReward(200,huge)==Base(200)*2000000L,"halve before cap");
            return $"PASS 200 waves, 1->3->10, first wave 153/510, partial={partial}, full={full}";
        }
    }
}
