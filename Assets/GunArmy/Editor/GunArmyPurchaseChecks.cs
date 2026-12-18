using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GunArmy
{
    public static class GunArmyPurchaseChecks
    {
        [MenuItem("GunArmy/Economy/Verify chest purchases")]
        public static void Verify() => Debug.Log(Check());

        static void Require(bool ok,string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }

        static GunArmySaveData Quote(long balance, WeaponQuality tier=WeaponQuality.Shiny)
        {
            var d=GunArmySave.CreateNew();
            d.Coins=balance;
            d.HasPendingChestOffer=true;
            d.PendingChestOfferType=WeaponType.Pistol;
            d.PendingChestOfferQuality=tier;
            d.PendingChestOfferPrice=GunArmyProgression.GetOfferPrice(WeaponCatalog.Pistol,tier);
            return d;
        }

        public static string Check()
        {
            var tx=new GunArmyChestPurchase();
            var d=Quote(300);
            Require(tx.Buy(d,out _) && d.Coins==60 && !tx.Buy(d,out _),"cash");
            d=Quote(240);
            Require(tx.Buy(d,out _) && d.Coins==0 && d.EnhancedDraws==3,"exact");
            d=Quote(239);
            Require(!tx.Buy(d,out _) && d.Coins==239 && d.HasPendingChestOffer,"insufficient");

            int shown=0, wins=0, failures=0;
            Action<bool> callback=null;
            void Show(Action<bool> cb) { shown++; callback=cb; }
            void Done(bool ok,bool leveled) { if(ok) wins++; else failures++; }
            bool open=true;
            void Start() => tx.Simulate(d,Show,()=>open,Done);
            Start();
            Start();
            Require(tx.Pending && shown==1 && !tx.Buy(d,out _),"pending");
            callback(false);
            callback(true);
            Require(!tx.Pending && failures==1 && wins==0 && d.Coins==239 &&
                d.WeaponCollection.Single(p=>p.Unlocked).Level==1,"cancel then success");
            Start();
            var stale=callback;
            tx.Cancel();
            d=GunArmySave.Deserialize(GunArmySave.Serialize(d));
            Start();
            stale(true);
            Require(tx.Pending && wins==0 && d.Coins==239,"old callback on identical offer");
            callback(true);
            callback(true);
            Require(wins==1 && d.Coins==0 && !d.HasPendingChestOffer &&
                d.Turrets.Single().Quality==WeaponQuality.Shiny &&
                d.WeaponCollection.Single(p=>p.Unlocked).Experience==1,"one coin gap, duplicate result");
            d=Quote(10);
            Start();
            open=false;
            callback(true);
            open=true;
            Require(d.Coins==10 && d.HasPendingChestOffer && wins==1,"closed");
            Start();
            d.PendingChestOfferPrice++;
            callback(true);
            Require(d.Coins==10 && wins==1,"price changed");
            Start();
            d.PendingChestOfferQuality=WeaponQuality.Normal;
            callback(true);
            Require(d.Coins==10 && wins==1,"quality changed");
            d=Quote(7);
            Start();
            d.Coins=245;
            callback(true);
            callback(true);
            Require(d.Coins==5 && !d.HasPendingChestOffer && wins==2,"balance crossed price");
            d=Quote(240);
            int before=shown;
            Start();
            Require(shown==before && !tx.Pending,"cash only");

            var highest=WeaponCatalog.All.OrderByDescending(w=>w.BasePrice).First();
            for(int i=0;i<7;i++)
            {
                d=Quote(0,(WeaponQuality)i);
                d.PendingChestOfferType=highest.Type;
                d.PendingChestOfferPrice=GunArmyProgression.GetOfferPrice(highest,(WeaponQuality)i);
                long amount=GunArmyProgression.ChestMakeupAmount(0,d.PendingChestOfferPrice,long.MaxValue);
                Require(amount==d.PendingChestOfferPrice && (i!=6 || amount==1120000000000000000L),"gap");
                Start();
                callback(true);
                Require(d.Coins==0 && !d.HasPendingChestOffer && d.EnhancedDraws==3 &&
                    d.WeaponCollection.Single(p=>p.Type==highest.Type).AcquiredQualities==(1<<i),"zero wallet");
            }
            for(int i=0;i<100;i++)
            {
                d=Quote(1);
                tx.Simulate(d,cb=>cb(true),()=>true,Done);
                Require(!tx.Pending && d.Coins==0 && !d.HasPendingChestOffer,"synchronous");
            }
            d=Quote(963,WeaponQuality.Normal);
            var mirror=WeaponCatalog.All.Single(w=>w.DisplayName=="八卦镜");
            d.PendingChestOfferType=mirror.Type;
            d.PendingChestOfferPrice=mirror.BasePrice;
            Require(mirror.BasePrice==1800,"mirror price");
            Start();
            callback(true);
            callback(true);
            d=GunArmySave.Deserialize(GunArmySave.Serialize(d));
            var item=d.WeaponCollection.Single(p=>p.Type==mirror.Type);
            Require(item.Unlocked && item.Level==1 && item.Experience==0 && d.Coins==0 &&
                !d.HasPendingChestOffer,"mirror persisted exactly once");
            Require(wins==110 && failures==4,"completion count");
            var state = UnityEngine.Random.state;
            try
            {
                foreach (bool ad in new[]{false,true})
                {
                    var wallet = Quote(ad ? 10L : 250L);
                    wallet.CurrentWave = wallet.HighestWave = 5;
                    if (ad) tx.Simulate(wallet, cb=>cb(true), ()=>true, (ok,up)=>Require(ok,"ad"));
                    else Require(tx.Buy(wallet,out _),"cash");
                    Require(GunArmyEconomy.OpenOffer(wallet,false,out var next,out var tier) &&
                        tier==WeaponQuality.Electric && wallet.EnhancedDraws==2,"single auto draw");
                    wallet = GunArmySave.Deserialize(GunArmySave.Serialize(wallet));
                    Require(!GunArmyEconomy.OpenOffer(wallet,false,out var again,out var restored) &&
                        again.Type==next.Type && tier==restored && wallet.PendingChestOfferPrice==3600 &&
                        wallet.EnhancedDraws==2 && wallet.Coins==(ad?0:10) &&
                        wallet.Turrets.Single().Quality==WeaponQuality.Shiny,"auto draw reopen");
                }
            }
            finally { UnityEngine.Random.state=state; }
            return $"PASS auto draw, cash, gap=1, all 7 tiers, stale+duplicate, 100 synchronous, wins={wins}, rejected={failures}";
        }
    }
}
