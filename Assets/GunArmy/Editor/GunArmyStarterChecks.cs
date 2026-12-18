using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunArmy
{
    public static class GunArmyStarterChecks
    {
        [MenuItem("GunArmy/Economy/Verify starter offers")]
        public static void Verify() => Debug.Log(Check());

        static void Require(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
        }

        static GunArmySaveData At(int stage)
        {
            var d = GunArmySave.CreateNew();
            d.CurrentWave = d.HighestWave = stage;
            return d;
        }

        static GunArmySaveData Reload(GunArmySaveData d) =>
            GunArmySave.Deserialize(GunArmySave.Serialize(d));

        static void Offer(GunArmySaveData d, bool skip, bool fresh, WeaponQuality tier, long price)
        {
            long coins = d.Coins;
            Require(GunArmyEconomy.OpenOffer(d,skip,out var w,out var q)==fresh &&
                w.Type==WeaponType.Pistol && q==tier && d.PendingChestOfferPrice==price &&
                d.Coins==coins,"offer at "+d.CurrentWave);
        }

        public static string Check()
        {
            var saved = Random.state;
            try
            {
                Random.InitState(20261217);
                var w = WeaponCatalog.Pistol;
                const WeaponQuality shiny = WeaponQuality.Shiny;
                const WeaponQuality electric = WeaponQuality.Electric;
                var d = At(1);
                Require(d.Turrets.Single().Type==w.Type &&
                    d.WeaponCollection.Single(p=>p.Unlocked).Quality==WeaponQuality.Normal,"starter");
                d.CurrentWave=d.HighestWave=2;
                Offer(d,false,true,shiny,240);
                d=Reload(d);
                Offer(d,false,false,shiny,240);
                d.CurrentWave=d.HighestWave=4;
                Offer(d,false,false,shiny,240);
                Require(d.TutorialDraws==4,"preserve older offer");
                Offer(d,true,true,shiny,60);
                Require(d.TutorialDraws==20,"fourth wave");
                d=Reload(d);
                Offer(d,false,false,shiny,60);
                d.CurrentWave=d.HighestWave=5;
                d=Reload(d);
                Offer(d,false,false,shiny,60);
                Offer(d,true,true,electric,3600);
                Require(d.TutorialDraws==52,"fifth wave");
                var skipped=At(4);
                Offer(skipped,false,true,shiny,60);
                Require(GunArmyEconomy.OpenOffer(skipped,true,out _,out _) &&
                    skipped.TutorialDraws==16 && skipped.Coins==0 &&
                    GunArmyEconomy.Price(skipped,w,shiny)==60,"skip");
                var paid=At(4);
                paid.Coins=60;
                Offer(paid,false,true,shiny,60);
                var p=paid.WeaponCollection.Single(x=>x.Type==w.Type);
                Require(GunArmyEconomy.OfferNote(w,shiny,60,p).Contains("240") &&
                    GunArmyEconomy.OfferBenefit(shiny).Contains("2") &&
                    GunArmyEconomy.OfferBenefit(electric).Contains("5"),"labels");
                Require(GunArmySave.TrySpendCoins(paid,paid.PendingChestOfferPrice),"affordable");
                GunArmyProgression.Acquire(paid,p,paid.PendingChestOfferQuality);
                paid.HasPendingChestOffer=false;
                paid=Reload(paid);
                Require(paid.Coins==0 && GunArmyEconomy.Price(paid,w,shiny)==240 &&
                    paid.Turrets.Single().Quality==shiny,"first purchase only");
                for(int i=1;i<=6;i++)
                {
                    var owned=At(4);
                    GunArmyProgression.Acquire(owned,owned.WeaponCollection.Single(x=>x.Unlocked),(WeaponQuality)i);
                    Offer(owned,false,true,shiny,240);
                }
                var reborn=At(4);
                Offer(reborn,false,true,shiny,60);
                reborn.RebirthCount=1;
                GunArmyEconomy.EndStarterDiscount(reborn);
                reborn=Reload(reborn);
                Offer(reborn,false,false,shiny,240);
                Require(GunArmyEconomy.Price(reborn,w,shiny)==240,"rebirth");
                var missed=At(5);
                Offer(missed,false,true,electric,3600);
                Require(missed.TutorialDraws==32,"no catchup");
                return "PASS stages 1/2/4/5, restore, skip, price lock, first purchase, 6 owned tiers, rebirth";
            }
            finally { Random.state=saved; }
        }
    }
}
