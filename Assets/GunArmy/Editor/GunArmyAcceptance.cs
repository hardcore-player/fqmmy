using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunArmy
{
    // Editor-only, isolated wallets. No scene, platform, PlayerPrefs or cloud writes.
    public static class GunArmyAcceptance
    {
        const int Seed = 20261217;
        static readonly string[] Groups = {"主动储蓄","不看广告","偶尔广告","积极广告"};
        static readonly Encoding Utf8 = new UTF8Encoding(true);
        static double Duration(GunArmyLevelPlan p) => (p.TargetDurationMin+p.TargetDurationMax)/2d;
        static double Health(GunArmyLevelPlan p) =>
            p.AssaultCount*(double)GunArmyLevelDesign.EnemyHealth(p.Level,GunArmyEnemyBalanceClass.Assault) +
            (p.NormalCount-p.AssaultCount)*(double)GunArmyLevelDesign.EnemyHealth(p.Level,GunArmyEnemyBalanceClass.Normal) +
            p.WeightCount*(double)GunArmyLevelDesign.EnemyHealth(p.Level,GunArmyEnemyBalanceClass.Weight) +
            p.BossCount*(double)GunArmyLevelDesign.EnemyHealth(p.Level,p.UsesBoss2Health ?
                GunArmyEnemyBalanceClass.Boss2 : GunArmyEnemyBalanceClass.Boss1);

        static double Power(GunArmySaveData d) => d.WeaponCollection.Where(p=>p.Unlocked)
            .Select(p=>(double)GunArmyProgression.GetDps(WeaponCatalog.Get(p.Type),p))
            .OrderByDescending(v=>v).Take(6).Sum();

        public static string Run(string output, int group)
        {
            var original=Random.state;
            try
            {
                Directory.CreateDirectory(output);
                string title=Groups[group];
                using var details=new StreamWriter(Path.Combine(output,title+".csv"),false,Utf8);
                details.WriteLine("样本,关卡,关前秒伤,标准收入,报价数,成交法器,品质,报价金币,支付金币,模拟广告,余额,关后秒伤");
                using var results=new StreamWriter(Path.Combine(output,title+"汇总.csv"),false,Utf8);
                results.WriteLine("组别,样本,种子,报价总数,金币购买,模拟广告,首次金币购入更高秒伤关,首次闪亮或以上关,估计首次压力关,压力秒数,最终余额");
                for(int run=0;run<300;run++)
                {
                    int seed=Seed+group*1000+run;
                    Random.InitState(seed);
                    var decisions=new System.Random(seed);
                    var d=GunArmySave.CreateNew();
                    var tx=new GunArmyChestPurchase();
                    int ads=0,buys=0,rolls=0,upgrade=0,shine=0,wall=0,seconds=0;
                    double clock=0, power=Power(d);
                    for(int s=1;s<=200;s++)
                    {
                        var plan=GunArmyLevelDesign.GetPlan(s);
                        d.CurrentWave=d.HighestWave=s;
                        double before=power;
                        if(wall==0 && Health(plan)/power>plan.TargetDurationMax)
                        {
                            wall=s;
                            seconds=(int)Math.Round(clock+plan.TargetDurationMax);
                        }
                        clock+=Duration(plan);
                        long income=GunArmyEconomy.Income(s);
                        GunArmySave.AddCoins(d,income);
                        int seen=0,ad=0;
                        long paid=0,price=0;
                        string name="",tier="";
                        if(group!=0 || s>3)
                        {
                            for(int j=0;j<10;j++)
                            {
                                GunArmyEconomy.OpenOffer(d,d.HasPendingChestOffer,out var w,out var q);
                                seen++; rolls++;
                                var p=GunArmyProgression.FindOrCreate(d.WeaponCollection,w.Type);
                                bool rich=d.Coins>=d.PendingChestOfferPrice;
                                double preview=w.BaseDps*GunArmyProgression.DamageFactor(p.Unlocked?p.Level:1,q);
                                if(!(j==9 || s==4 || preview>before)) continue;
                                if(!rich && (group<2 || (group==2 && decisions.NextDouble()>=.05))) continue;
                                price=d.PendingChestOfferPrice;
                                paid=Math.Min(d.Coins,price);
                                if(rich)
                                {
                                    if(!tx.Buy(d,out _)) throw new Exception("payment");
                                    buys++;
                                    if(upgrade==0 && preview>15) upgrade=s;
                                }
                                else
                                {
                                    tx.Simulate(d,callback=>callback(true),()=>true,(ok,up)=>{if(!ok)throw new Exception("ad");});
                                    ads++; ad=1;
                                }
                                if(q!=WeaponQuality.Normal && shine==0) shine=s;
                                name=w.DisplayName; tier=GunArmyProgression.QualityName(q);
                                power=Power(d);
                                break;
                            }
                        }
                        details.WriteLine(FormattableString.Invariant($"{run+1},{s},{before:0.##},{income},{seen},{name},{tier},{price},{paid},{ad},{d.Coins},{power:0.##}"));
                    }
                    results.WriteLine($"{title},{run+1},{seed},{rolls},{buys},{ads},{upgrade},{shine},{wall},{seconds},{d.Coins}");
                }
                return title+" 300 x 200";
            }
            finally { Random.state=original; }
        }
    }
}
