using System;
using System.IO;
using System.Text;
using Random = UnityEngine.Random;

namespace GunArmy
{
    public static class GunArmyPacing
    {
        // A synthetic kill schedule, with actual per-unit credits and actual offer/checkout code.
        public static string Run(string output)
        {
            var rng=Random.state;
            try
            {
                using var file=new StreamWriter(Path.Combine(output,"清零与进阶.csv"),false,new UTF8Encoding(true));
                file.WriteLine("起点关卡,样本,低价上限法器,单价,够买五把秒,成交五把秒,成交抽数,进阶目标,目标价格,够买关数,成交关数,目标抽数");
                int rows=0;
                foreach(int start in new[]{1,4,10,30,31,50,65,80,81,100,150,180,200})
                {
                    var low=GunArmyEconomy.Pool(start,GunArmyEconomy.OfferPool.Low);
                    var cheap=low[low.Count-1];
                    var high=GunArmyEconomy.Pool(start,GunArmyEconomy.OfferPool.Advanced);
                    var target=high[high.Count-1];
                    for(int run=0;run<300;run++)
                    {
                        Random.InitState(20261217+start*1000+run);
                        var d=GunArmySave.CreateNew();
                        var tx=new GunArmyChestPurchase();
                        d.CurrentWave=d.HighestWave=start;
                        GunArmyEconomy.AfterPurchase(d);
                        long gross=0;
                        double budget=0,complete=0,time=0,nextDraw=2.2;
                        int count=0,draws=0;
                        for(int step=0;step<12 && (budget==0 || count<5);step++)
                        {
                            int s=Math.Min(200,start+step);
                            var plan=GunArmyLevelDesign.GetPlan(s);
                            double length=(plan.TargetDurationMin+plan.TargetDurationMax)/2d;
                            d.CurrentWave=d.HighestWave=s;
                            long earned=0,credited=0;
                            for(int i=0;i<plan.TotalPlannedCount;i++)
                            {
                                int index=i;
                                var kind=GunArmyEnemyBalanceClass.Normal;
                                if(i>=plan.FrontUnitCount){kind=GunArmyEnemyBalanceClass.Boss1;index-=plan.FrontUnitCount;}
                                else if(i>=plan.NormalCount){kind=GunArmyEnemyBalanceClass.Weight;index-=plan.NormalCount;}
                                double t=time+length*(i+1)/plan.TotalPlannedCount;
                                while(nextDraw<t && count<5)
                                {
                                    GunArmyEconomy.OpenOffer(d,d.HasPendingChestOffer,out var w,out var q);
                                    draws++;
                                    if(q==WeaponQuality.Normal && w.BasePrice<=cheap.BasePrice && tx.Buy(d,out _))
                                        if(++count==5) complete=nextDraw;
                                    nextDraw+=2.2;
                                }
                                bool claimed=false;
                                long coins=GunArmyEconomy.Drop(plan,kind,index);
                                GunArmyEconomy.TryCreditDefeat(d,coins,ref claimed,ref earned,ref credited,out long delta);
                                gross+=delta;
                                if(budget==0 && gross>=cheap.BasePrice*5) budget=t;
                            }
                            time+=length;
                        }
                        d=GunArmySave.CreateNew();
                        d.CurrentWave=d.HighestWave=start;
                        GunArmyEconomy.AfterPurchase(d);
                        int afford=0,obtained=0,attempts=0;
                        for(int k=1;k<=12 && obtained==0;k++)
                        {
                            int s=Math.Min(200,start+k-1);
                            d.CurrentWave=d.HighestWave=s;
                            GunArmySave.AddCoins(d,GunArmyEconomy.Income(s));
                            if(afford==0 && d.Coins>=target.BasePrice) afford=k;
                            for(int j=0;j<10;j++)
                            {
                                if(!d.HasPendingChestOffer || d.PendingChestOfferType!=target.Type ||
                                    d.PendingChestOfferQuality!=WeaponQuality.Normal)
                                {
                                    GunArmyEconomy.OpenOffer(d,d.HasPendingChestOffer,out _,out _);
                                    attempts++;
                                }
                                if(d.PendingChestOfferType!=target.Type || d.PendingChestOfferQuality!=WeaponQuality.Normal) continue;
                                if(tx.Buy(d,out _)) obtained=k;
                                break;
                            }
                        }
                        file.WriteLine(FormattableString.Invariant($"{start},{run+1},{cheap.DisplayName},{cheap.BasePrice},{budget:F2},{complete:F2},{draws},{target.DisplayName},{target.BasePrice},{afford},{obtained},{attempts}"));
                        rows++;
                    }
                }
                return "rows="+rows;
            }
            finally {Random.state=rng;}
        }
    }
}
