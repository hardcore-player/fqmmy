using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunArmy
{
    public static class GunArmyOfferChecks
    {
        [MenuItem("GunArmy/Economy/Verify free draws")]
        public static void Verify() => Debug.Log(Check());

        static void Require(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }

        // Optional editor-only comparison. Gameplay and the menu don't need any CSV.
        public static string Compare(string path)
        {
            var lines = File.ReadAllLines(path);
            Require(lines.Length == 201,"row count");
            for (int s=1; s<=200; s++)
            {
                var cells = lines[s].Split(',');
                Require(cells.Length == 6 && cells[0] == s.ToString(),"columns");
                for (int k=0; k<5; k++)
                {
                    var pool = GunArmyEconomy.Pool(s,(GunArmyEconomy.OfferPool)k);
                    var names = string.Join("/",Enumerable.Range(0,pool.Count).Select(i=>pool[i].DisplayName));
                    Require(cells[k+1] == names, $"model difference wave {s} pool {k} {names}");
                }
            }
            return "PASS 1000 pools match";
        }

        public static string Check()
        {
            var saved = Random.state;
            try
            {
                Random.InitState(20261217);
                for(int band=0;band<4;band++)
                {
                    int[] counts = new int[5];
                    for(int i=0;i<10000;i++)
                        counts[(int)GunArmyEconomy.AssetPool(band,(i+.5)/10000d)]++;
                    int[][] expected={
                        new[]{4200,2600,2000,1152,48},new[]{3400,2600,2300,1620,80},
                        new[]{2600,2400,2600,2250,150},new[]{2000,2200,2800,2700,300}
                    };
                    Require(counts.SequenceEqual(expected[band]),"asset pool weights "+band);
                }
                Require(GunArmyEconomy.LevelPrice(1)==1m && GunArmyEconomy.LevelPrice(5)==2.2m &&
                    GunArmyEconomy.LevelPrice(16)==15m,"level price anchors");
                for(int s=1;s<=200;s++)
                {
                    var low=GunArmyEconomy.Pool(s,GunArmyEconomy.OfferPool.Low);
                    decimal scale=GunArmyEconomy.WavePriceScale(s);
                    int lo=s<=10?1:s<=30?1:s<=50?2:s<=80?3:s<=120?5:s<=160?7:10;
                    int hi=s<=10?1:s<=30?2:s<=50?3:s<=80?5:s<=120?7:s<=160?10:13;
                    decimal sum=0;
                    for(int i=0;i<low.Count;i++)
                        for(int level=lo;level<=hi;level++)
                            sum+=decimal.Ceiling(low[i].BasePrice*GunArmyEconomy.LevelPrice(level)*scale);
                    decimal five=5*sum/(low.Count*(hi-lo+1));
                    decimal income=GunArmyEconomy.Income(s);
                    Require(five>=3.5m*income-.01m && five<=3.5m*income+5.01m,"low budget "+s);
                }
                int[] ends={10,30,50,80,120,160,200};
                int[] ordinary={1,1,2,3,5,7,10,13}, advanced={1,2,3,5,7,10,13,16};
                for(int s=1;s<=200;s++)
                {
                    int index=Array.FindIndex(ends,end=>s<=end);
                    foreach(bool high in new[]{false,true})
                    {
                        var nodes=high ? advanced : ordinary;
                        GunArmyEconomy.LevelRange(s,high,out int min,out int max);
                        Require(min==(s<=10?1:nodes[index]) && max==(s<=10?1:nodes[index+1]),"level range "+s);
                        int rolled=GunArmyEconomy.QuoteLevel(s,high);
                        Require(rolled>=min && rolled<=max,"rolled level");
                    }
                }
                var cap=new GunArmySaveData { CurrentWave=200, CoinMultiplier=1000 };
                Require(GunArmyEconomy.QuotePrice(cap,WeaponCatalog.All.Last(),WeaponQuality.Ultimate,16)==long.MaxValue,"price cap");
                foreach(bool ad in new[]{false,true})
                {
                    var d=GunArmySave.CreateNew();
                    d.CurrentWave=d.HighestWave=100;
                    d.HasPendingChestOffer=true;
                    d.PendingChestOfferType=WeaponType.Arkham;
                    d.PendingChestOfferQuality=WeaponQuality.Normal;
                    d.PendingChestOfferLevel=10;
                    d.PendingChestOfferPrice=12345;
                    d.Coins=ad?10:12345;
                    d=GunArmySave.Deserialize(GunArmySave.Serialize(d));
                    Require(!GunArmyEconomy.OpenOffer(d,false,out var w,out var q) &&
                        w.Type==WeaponType.Arkham && q==WeaponQuality.Normal &&
                        d.PendingChestOfferLevel==10 && d.PendingChestOfferPrice==12345,"locked level");
                    var tx=new GunArmyChestPurchase();
                    if(ad) tx.Simulate(d,cb=>cb(true),()=>true,(ok,up)=>Require(ok && up,"ad level"));
                    else Require(tx.Buy(d,out var up) && up,"cash level");
                    var p=d.WeaponCollection.Single(x=>x.Type==WeaponType.Arkham);
                    Require(p.Unlocked && p.Level==10 && p.Experience==0 && d.Coins==0 &&
                        d.PendingChestOfferLevel==1,"level settled");
                }
                for (int s=1;s<=200;s++)
                    for (int k=0;k<5;k++)
                    {
                        var pool = GunArmyEconomy.Pool(s,(GunArmyEconomy.OfferPool)k);
                        Require(pool.Count>0,"empty");
                        for(int j=1;j<pool.Count;j++)
                            Require(pool[j].BasePrice>pool[j-1].BasePrice,"price order");
                    }
                var sample=new GunArmySaveData {CurrentWave=1};
                var first=new WeaponProgressData {Type=WeaponType.Pistol,Unlocked=true};
                sample.WeaponCollection.Add(first);
                sample.WeaponCollection.Add(first);
                sample.Coins=95;
                Require(GunArmyEconomy.AssetBand(sample)==0,"duplicate value");
                first.Type=WeaponCatalog.All.Last().Type;
                sample.Coins=0;
                Require(GunArmyEconomy.AssetBand(sample)==1,"collection cap");
                for(int s=1;s<=200;s++)
                foreach(float mult in new[]{1f,1.5f,3f,10f,26.9f})
                {
                    sample.CurrentWave=s;
                    sample.CoinMultiplier=mult;
                    long last=0;
                    for(int k=0;k<5;k++)
                    {
                        var group=GunArmyEconomy.Pool(s,(GunArmyEconomy.OfferPool)k,sample);
                        Require(group.Count>0 && group[0].BasePrice>last,"overlap "+s);
                        last=group[group.Count-1].BasePrice;
                    }
                }
                int skips=0;
                foreach (int s in new[]{1,10,30,31,80,81,200})
                {
                    var d=GunArmySave.CreateNew();
                    d.CurrentWave=d.HighestWave=s;
                    d.CoinMultiplier=1.5f;
                    long threshold=(long)Math.Floor(GunArmyEconomy.Income(s)*1.5m);
                    d.Coins=threshold;
                    GunArmyEconomy.AfterPurchase(d);
                    Require(d.EnhancedDraws==0,"equal threshold");
                    d.Coins--;
                    GunArmyEconomy.AfterPurchase(d);
                    Require(d.EnhancedDraws==3,"below threshold");
                    d.Coins=0;
                    GunArmyEconomy.AfterPurchase(d);
                    Require(GunArmyEconomy.OpenOffer(d,false,out var w,out var q) && d.EnhancedDraws==2,"open");
                    long price=d.PendingChestOfferPrice;
                    d=GunArmySave.Deserialize(GunArmySave.Serialize(d));
                    Require(!GunArmyEconomy.OpenOffer(d,false,out var restored,out var quality) &&
                        restored.Type==w.Type && quality==q && d.PendingChestOfferPrice==price &&
                        d.EnhancedDraws==2 && d.Coins==0,"reopen");
                    for (int i=0;i<1000;i++)
                    {
                        if(i==500) d.Coins=12345678901L;
                        long balance=d.Coins;
                        Require(GunArmyEconomy.OpenOffer(d,true,out w,out q) && d.Coins==balance &&
                            d.EnhancedDraws==Math.Max(0,1-i) && d.HasPendingChestOffer &&
                            d.PendingChestOfferPrice==GunArmyEconomy.Price(d,w,q),"skip");
                        skips++;
                    }
                }
                return $"PASS 5000 disjoint pools, 40000 tickets, {skips} skips, 7 reopens, 7 thresholds";
            }
            finally { Random.state=saved; }
        }
    }
}
