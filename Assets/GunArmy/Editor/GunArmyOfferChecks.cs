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
                foreach (bool boost in new[]{false,true})
                {
                    int[] counts = new int[5];
                    for (int i=0;i<GunArmyEconomy.TicketCount;i++)
                        counts[(int)GunArmyEconomy.SelectPool(boost,i)]++;
                    Require(counts.SequenceEqual(boost ? new[]{1900,900,1200,960,40} :
                        new[]{2100,1300,1000,576,24}), "ticket weights");
                }
                for (int s=1;s<=200;s++)
                    for (int k=0;k<5;k++)
                    {
                        var pool = GunArmyEconomy.Pool(s,(GunArmyEconomy.OfferPool)k);
                        Require(pool.Count>0,"empty");
                        for(int j=1;j<pool.Count;j++)
                            Require(pool[j].BasePrice>pool[j-1].BasePrice,"price order");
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
                            d.PendingChestOfferPrice==GunArmyProgression.GetOfferPrice(w,q),"skip");
                        skips++;
                    }
                }
                return $"PASS 1000 pools, 10000 tickets, {skips} skips, 7 reopens, 7 thresholds";
            }
            finally { Random.state=saved; }
        }
    }
}
