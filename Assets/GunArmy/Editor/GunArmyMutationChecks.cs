using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GunArmy
{
    public static class GunArmyMutationChecks
    {
        [MenuItem("GunArmy/Economy/Verify isolated mutations")]
        public static void Verify() => Debug.Log(Check());

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        public static string Check()
        {
            int cases = 0, changes = 0;
            foreach (var weapon in WeaponCatalog.All)
            for (int from = -1; from < 7; from++)
            for (int to = 0; to < 7; to++)
            {
                var q = (WeaponQuality)to;
                var data = new GunArmySaveData
                {
                    HasPendingChestOffer = true, PendingChestOfferType = weapon.Type,
                    PendingChestOfferPrice = 123, Coins = 123, PendingChestOfferQuality = q,
                    PendingChestOfferLevel = to % 2 == 0 ? 1 : 13
                };
                var p = GunArmyProgression.FindOrCreate(data.WeaponCollection, weapon.Type);
                bool owned = from >= 0;
                int beforeMask = owned ? 1 << from : 0;
                if (owned)
                {
                    GunArmyProgression.Acquire(data, p, (WeaponQuality)from);
                    p.Level = 10;
                    p.Experience = 18;
                    data.Turrets.Add(new GunArmyTurretPlacementData { Type = weapon.Type, Quality = p.Quality, SlotIndex = 4 });
                }

                var label = $"{weapon.DisplayName} {from} -> {to}";
                var expected = (WeaponQuality)Math.Max(from, to);
                var change = owned && to > from;
                var note = GunArmyEconomy.AcquisitionNote(weapon, q, p);
                var preview = GunArmyProgression.PreviewOffer(p, q, data.PendingChestOfferLevel);
                Require(GunArmyProgression.WillMutate(p,q) == change &&
                    note.Contains("替换") == change && note.Contains("经验") == (owned && !change) &&
                    preview.Quality == expected && p.AcquiredQualities == beforeMask &&
                    p.Experience == (owned ? 18 : 0) && p.Unlocked == owned && data.Coins == 123, "preview " + label);

                int level = Math.Max(p.Level, data.PendingChestOfferLevel);
                int total = (level-1)*(level-1) + p.Experience + (owned ? GunArmyProgression.QualityExperience(q) : 0);
                var tx = new GunArmyChestPurchase();
                Require(tx.Buy(data, out _) && !tx.Buy(data, out _) && data.Coins == 0, "settle " + label);
                Require(p.Quality == expected && p.Level == preview.Level && p.Experience == preview.Experience &&
                    (p.Level-1)*(p.Level-1) + p.Experience == total &&
                    p.AcquiredQualities == (beforeMask | (1 << to)) &&
                    data.WeaponCollection.Single() == p && p.Unlocked, "inherit " + label);
                if (owned)
                    Require(data.Turrets.Single().Quality == expected && data.Turrets[0].SlotIndex == 4, "slot " + label);
                Require(tx.Receipt.Contains("变异成功") == change && tx.Receipt.Contains(weapon.DisplayName) &&
                    (!owned || change || tx.Receipt.Contains("+" + GunArmyProgression.QualityExperience(q))), "receipt " + label);
                Require(GunArmyProgression.GetDps(weapon, p) == GunArmyProgression.GetDps(weapon, preview), "DPS " + label);
                if (change) changes++;
                cases++;
            }
            Require(cases == 2240 && changes == 840, "coverage");

            var run = GunArmySave.CreateNew();
            var item = run.WeaponCollection.Single(p => p.Unlocked);
            var band = GunArmyEconomy.AssetBand(run);
            for (int i = 1; i <= 6; i++)
            {
                GunArmyProgression.Acquire(run,item,(WeaponQuality)i);
                Require(item.AcquiredQualities == (1 << (i+1))-1 &&
                    GunArmyEconomy.AssetBand(run) == band && run.WeaponCollection.Count(p => p.Unlocked) == 1,
                    "chain history/assets");
            }
            Require(Math.Abs(GunArmyEconomy.Weight(run,item,2)-GunArmyEconomy.QualityOdds(band,2)) < 1e-10,
                "replaced form still counts toward odds");
            CheckPersistence();
            return $"PASS duplicate migration, ad, slots, rebirth, {cases} offers, {changes} mutations, 6 successive upgrades, history and asset band";
        }
        static void CheckPersistence()
        {
            var data = GunArmySave.CreateNew();
            var sword = data.WeaponCollection.Single(p => p.Unlocked);
            var mirror = data.WeaponCollection.Single(p => p.Type == WeaponType.Arkham);
            GunArmyProgression.Acquire(data, mirror, WeaponQuality.Normal);
            data.Turrets.Add(new GunArmyTurretPlacementData { Type = mirror.Type, SlotIndex = 8 });
            data.HasPendingChestOffer = true;
            data.PendingChestOfferType = sword.Type;
            data.PendingChestOfferPrice = 12345;
            data.PendingChestOfferQuality = WeaponQuality.Mystic;
            data.PendingChestOfferLevel = 13;
            data.CurrentWave = data.HighestWave = 23;
            var original = GunArmySave.Serialize(data);
            var tx = new GunArmyChestPurchase();
            Action<bool> finish = null;
            int wins = 0;
            void Start() => tx.Simulate(data, callback => finish = callback,
                () => true, (ok,up) => { if (ok) wins++; });
            Start();
            finish(false);
            finish(true);
            Require(wins == 0 && GunArmySave.Serialize(data) == original, "cancel rollback");
            data = GunArmySave.Deserialize(original);
            data.CurrentWave = data.HighestWave = 24;
            Require(!GunArmyEconomy.OpenOffer(data,false,out var offer,out var q) &&
                offer.Type == sword.Type && q == WeaponQuality.Mystic &&
                data.PendingChestOfferLevel == 13 && data.PendingChestOfferPrice == 12345, "cross-wave quote");
            Start();
            finish(true);
            finish(true);
            Require(wins == 1 && data.KeepDeployedOrder && data.Turrets[0].Type == mirror.Type &&
                data.Turrets[1].Quality == q && tx.Receipt.Contains("变异成功"), "ad in place");
            var rolled = GunArmyEconomy.OpenOffer(data,false,out _,out _,new System.Random(42));
            Require(rolled && tx.Receipt.Contains("桃木剑"), "next quote overwrote receipt");
            data = GunArmySave.Deserialize(GunArmySave.Serialize(data));
            sword = data.WeaponCollection.Single(p => p.Type == WeaponType.Pistol);
            Require(sword.AcquiredQualities == 17 && data.KeepDeployedOrder &&
                data.Turrets[1].Type == sword.Type && sword.Level >= 13, "slot reload");
            GunArmyProgression.RecordFailure(data);
            Require(GunArmyProgression.TryRebirth(data) && sword.Quality == q &&
                data.WeaponCollection.Contains(sword) && sword.AcquiredQualities == 17, "rebirth");
            data.WeaponCollection.Add(new WeaponProgressData { Type = sword.Type, Unlocked = true,
                Level = 18, Experience = 9, Quality = WeaponQuality.Shiny });
            var legacy = GunArmySave.Deserialize(JsonUtility.ToJson(data));
            var merged = legacy.WeaponCollection.Single(p => p.Type == sword.Type);
            Require(merged.Level == 18 && merged.Experience == 9 && merged.Quality == q &&
                merged.AcquiredQualities == 19 && legacy.WeaponCollection.Count == 40, "merge legacy");
            string once = GunArmySave.Serialize(legacy);
            Require(GunArmySave.Serialize(GunArmySave.Deserialize(once)) == once, "migration idempotence");
        }
    }
}
