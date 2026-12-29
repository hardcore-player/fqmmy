using System;
using System.IO;
using System.Linq;
using System.Text;

namespace GunArmy
{
    // An isolated experiment. No PlayerPrefs, platform requests or live game objects.
    public static class GunArmyPacing
    {
        const int Runs=300, Seed=20261225, Decisions=10;
        static readonly string[] Groups={"主动储蓄","低价常购","频繁补差","偶尔补差","重生再推"};
        static StreamWriter Table(string dir,string name,string headers)
        {
            var file=new StreamWriter(Path.Combine(dir,name+".csv"),false,new UTF8Encoding(true));
            file.WriteLine(headers);
            return file;
        }

        static long[] Credits(int s,float multiplier)
        {
            var p=GunArmyLevelDesign.GetPlan(s);
            var wallet=new GunArmySaveData { CoinMultiplier=multiplier };
            var ticks=new long[Decisions];
            long earned=0,credited=0;
            for(int k=0;k<p.TotalPlannedCount;k++)
            {
                bool front=k<p.FrontUnitCount;
                bool light=k<p.NormalCount;
                var kind=light ? (k<p.AssaultCount ? GunArmyEnemyBalanceClass.Assault : GunArmyEnemyBalanceClass.Normal) :
                    front ? GunArmyEnemyBalanceClass.Weight : p.UsesBoss2Health ? GunArmyEnemyBalanceClass.Boss2 : GunArmyEnemyBalanceClass.Boss1;
                int index=light?k:front?k-p.NormalCount:k-p.FrontUnitCount;
                bool taken=false;
                GunArmyEconomy.TryCreditDefeat(wallet,GunArmyEconomy.Drop(p,kind,index),
                    ref taken,ref earned,ref credited,out long delta);
                ticks[((k+1)*Decisions-1)/p.TotalPlannedCount]+=delta;
            }
            if(credited!=GunArmyEconomy.WaveIncome(s,wallet)) throw new Exception("income "+s);
            return ticks;
        }

        static double Expected(GunArmySaveData d,int pool)
        {
            var group=GunArmyEconomy.Pool(d.CurrentWave,(GunArmyEconomy.OfferPool)pool,d);
            GunArmyEconomy.LevelRange(d.CurrentWave,pool>=2,out int min,out int max);
            double sum=0;
            for(int i=0;i<group.Count;i++)
                for(int l=min;l<=max;l++)
                    sum+=GunArmyEconomy.QuotePrice(d,group[i],WeaponQuality.Normal,l);
            return sum/group.Count/(max-min+1);
        }

        static double Pressure(int s)
        {
            var p=GunArmyLevelDesign.GetPlan(s);
            double hp=(p.NormalCount-p.AssaultCount)*GunArmyLevelDesign.EnemyHealth(s,GunArmyEnemyBalanceClass.Normal)
                +p.AssaultCount*GunArmyLevelDesign.EnemyHealth(s,GunArmyEnemyBalanceClass.Assault)
                +p.WeightCount*GunArmyLevelDesign.EnemyHealth(s,GunArmyEnemyBalanceClass.Weight)
                +p.BossCount*GunArmyLevelDesign.EnemyHealth(s,p.UsesBoss2Health?GunArmyEnemyBalanceClass.Boss2:GunArmyEnemyBalanceClass.Boss1);
            return hp/((p.TargetDurationMin+p.TargetDurationMax)*.5);
        }

        static int EasyWaves(GunArmySaveData d,WeaponData weapon,double[] pressure)
        {
            var p=GunArmyProgression.FindOrCreate(d.WeaponCollection,weapon.Type);
            double dps=GunArmyProgression.GetDps(weapon,p);
            int count=0;
            for(int s=d.CurrentWave+1;s<=200;s++)
            {
                if(dps<2*pressure[s]*GunArmyProgression.RunHealthFactor(d,s)) break;
                count++;
            }
            return count;
        }

        static void Recovery(string output)
        {
            using var f=Table(output,"清零恢复","起始关,倍率,样本,固定起点预算关数,边打边买五件平均关数,中位关数,P90关数,三关内成交比例,四关内成交比例,平均查看报价数,未完成");
            foreach(float mult in new[]{1f,1.5f,3f,10f,26.9f})
            {
                var ticks=Enumerable.Range(1,200).Select(s=>Credits(s,mult)).ToArray();
                for(int start=1;start<=200;start++)
                {
                    var unit=GunArmySave.CreateNew();
                    unit.CoinMultiplier=mult;
                    unit.CurrentWave=start;
                    double target=5*Expected(unit,0);
                    long income=0;
                    int budget=0;
                    while(income<target) income+=ticks[Math.Min(199,start-1+budget++)].Sum();
                    int samples=(start==1 || start==3 || start==5 || start==7 || start==8 || start==30 || start==80 || start==120 || start==160 || start==200)?Runs:20;
                    int[] finish=new int[samples];
                    int views=0;
                    for(int r=0;r<samples;r++)
                    {
                        var rng=new Random(Seed+start*1000+r);
                        var d=GunArmySave.CreateNew();
                        d.CoinMultiplier=mult;
                        d.RebirthCount=mult>1?1:0;
                        var tx=new GunArmyChestPurchase();
                        int bought=0;
                        for(int k=1;k<=12 && bought<5;k++)
                        {
                            int s=Math.Min(200,start+k-1);
                            d.CurrentWave=d.HighestWave=s;
                            var pool=GunArmyEconomy.Pool(s,GunArmyEconomy.OfferPool.Low,d);
                            foreach(long delta in ticks[s-1])
                            {
                                GunArmySave.AddCoins(d,delta);
                                views++;
                                GunArmyEconomy.OpenOffer(d,false,out var w,out var q,rng);
                                bool low=q==WeaponQuality.Normal && w.BasePrice>=pool[0].BasePrice &&
                                    w.BasePrice<=pool[pool.Count-1].BasePrice;
                                bool paid=low && tx.Buy(d,out _);
                                GunArmyEconomy.OpenOffer(d,!paid,out _,out _,rng);
                                if(paid && ++bought==5){finish[r]=k; break;}
                            }
                        }
                        if(bought<5) finish[r]=13;
                    }
                    Array.Sort(finish);
                    f.WriteLine(FormattableString.Invariant($"{start},{mult},{samples},{budget},{finish.Average():F3},{finish[samples/2]},{finish[samples*9/10-1]},{finish.Count(v=>v<=3)/(double)samples:F4},{finish.Count(v=>v<=4)/(double)samples:F4},{views/(double)samples:F2},{finish.Count(v=>v==13)}"));
                }
            }
        }

        public static string Run(string output)
        {
            Directory.CreateDirectory(output);
            using var stages=Table(output,"关卡模拟","策略,关卡,样本,倍率,平均实收,低价普通均价,当期普通均价,进阶普通均价,平均余款,余款可买低价件数,进阶及以上占比,电能及以上占比,平均报价等级,金币成交,广告成交,广告单件后续高伤关数均值,最长高伤关数");
            using var trials=Table(output,"每轮结果","策略,编号,种子,查看报价数,金币成交,广告成交,金币购买支出,广告扣除,终局余额,重生奖励,重生前余额,重生后余额");
            var pressure=new double[201];
            for(int s=1;s<=200;s++) pressure[s]=Pressure(s);
            for(int g=0;g<Groups.Length;g++)
            {
                var amounts=new double[201,9];
                var ticks=Enumerable.Range(1,200).Select(s=>Credits(s,g==4?3:1)).ToArray();
                for(int r=0;r<Runs;r++)
                {
                    int seed=Seed+g*10000+r;
                    var rng=new Random(seed);
                    var d=GunArmySave.CreateNew();
                    var tx=new GunArmyChestPurchase();
                    long spent=0,adsPaid=0,bonus=0,before=0,after=0;
                    int coins=0,ads=0;
                    if(g==4)
                    {
                        d.CurrentWave=d.HighestWave=20;
                        GunArmySave.AddCoins(d,GunArmyProgression.RebirthBaseCoins(20));
                        before=d.Coins;
                        GunArmyProgression.RecordFailure(d);
                        if(!GunArmyProgression.TryRebirth(d) || d.CoinMultiplier!=3) throw new Exception("rebirth");
                        after=d.Coins;
                        bonus=after-before;
                    }
                    for(int s=1;s<=200;s++)
                    {
                        d.CurrentWave=s;
                        d.HighestWave=Math.Max(d.HighestWave,s);
                        var low=GunArmyEconomy.Pool(s,GunArmyEconomy.OfferPool.Low,d);
                        var advanced=GunArmyEconomy.Pool(s,GunArmyEconomy.OfferPool.Advanced,d);
                        foreach(long delta in ticks[s-1])
                        {
                            GunArmySave.AddCoins(d,delta);
                            amounts[s,0]+=delta;
                            GunArmyEconomy.OpenOffer(d,false,out var w,out var q,rng);
                            bool high=w.BasePrice>=advanced[0].BasePrice;
                            bool rare=q>=WeaponQuality.Electric;
                            bool cheap=w.BasePrice<=low[low.Count-1].BasePrice && q==WeaponQuality.Normal;
                            amounts[s,1]+=high?1:0;
                            amounts[s,2]+=rare?1:0;
                            amounts[s,3]+=d.PendingChestOfferLevel;
                            long balance=d.Coins;
                            bool paid=false;
                            if(balance>=d.PendingChestOfferPrice)
                            {
                                bool want=g==0 ? high||rare : g==1 ? cheap : cheap||high||rare;
                                if(want)
                                {
                                    paid=tx.Buy(d,out _);
                                    if(!paid) throw new Exception("payment");
                                    spent+=balance-d.Coins;
                                    coins++;
                                    amounts[s,4]++;
                                }
                            }
                            else if((high||rare) && (g==2 || (g==3 && rng.NextDouble()<.1)))
                            {
                                tx.Simulate(d,cb=>cb(true),()=>true,(ok,up)=>paid=ok);
                                if(!paid || d.Coins!=0) throw new Exception("makeup");
                                adsPaid+=balance;
                                ads++;
                                amounts[s,5]++;
                                int easy=EasyWaves(d,w,pressure);
                                amounts[s,6]+=easy;
                                amounts[s,7]=Math.Max(amounts[s,7],easy);
                            }
                            // A purchase generates the next locked offer immediately. A skip also rolls once.
                            GunArmyEconomy.OpenOffer(d,!paid,out _,out _,rng);
                        }
                        amounts[s,8]+=d.Coins;
                    }
                    long gross=after+ticks.Sum(a=>a.Sum());
                    if(gross!=spent+adsPaid+d.Coins) throw new Exception("unbalanced ledger");
                    trials.WriteLine($"{Groups[g]},{r+1},{seed},{Decisions*200},{coins},{ads},{spent},{adsPaid},{d.Coins},{bonus},{before},{after}");
                }
                for(int s=1;s<=200;s++)
                {
                    var d=new GunArmySaveData {CurrentWave=s,CoinMultiplier=g==4?3:1};
                    double draws=Runs*Decisions,low=Expected(d,0),cash=amounts[s,8]/Runs;
                    stages.WriteLine(FormattableString.Invariant($"{Groups[g]},{s},{Runs},{d.CoinMultiplier},{amounts[s,0]/Runs:F0},{low:F2},{Expected(d,1):F2},{Expected(d,2):F2},{cash:F2},{cash/low:F3},{amounts[s,1]/draws:F5},{amounts[s,2]/draws:F5},{amounts[s,3]/draws:F3},{amounts[s,4]},{amounts[s,5]},{amounts[s,6]/Math.Max(1,amounts[s,5]):F2},{amounts[s,7]}"));
                }
                trials.Flush();
                stages.Flush();
            }
            Recovery(output);
            return "PASS 1500 runs, 300000 waves, 3000000 observations, 1000 recovery groups";
        }
    }
}
