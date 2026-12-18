using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GunArmy
{
    public static class GunArmySaveChecks
    {
        [MenuItem("GunArmy/Economy/Verify isolated saves")]
        public static void Verify() => Debug.Log(Check());

        static void Require(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }

        // Never call the platform-backed Load or Save from this check.
        public static string Check()
        {
            var fresh = GunArmySave.CreateNew();
            var first = fresh.WeaponCollection.Single(p => p.Unlocked);
            Require(fresh.Coins == 0 && fresh.CurrentWave == 1 && fresh.HighestWave == 1 &&
                fresh.CoinMultiplier == 1 && fresh.Luck == 1 && fresh.RebirthCount == 0 &&
                first.Type == WeaponType.Pistol && first.Level == 1 && first.Experience == 0 &&
                first.Quality == WeaponQuality.Normal && first.AcquiredQualities == 1 &&
                fresh.Turrets.Single().Type == first.Type, "new game");
            var old = GunArmySave.Deserialize(@"{""PermanentCoins"":87}", 1);
            Require(old.Coins == 87 && old.SaveVersion == 14, "legacy balance");
            var migrated = GunArmySave.Deserialize(@"{
                ""SaveVersion"":13,""CurrentWave"":28,""HighestWave"":73,""Coins"":9876543210,
                ""RebirthCount"":2,""CoinMultiplier"":4.5,""Luck"":9,
                ""MusicEnabled"":false,""SoundEnabled"":false,""VibrationEnabled"":false,
                ""SoundVolume"":0.25,""WeaponCollection"":[
                {""Type"":5,""Unlocked"":true,""Quality"":4,""Level"":7,""Experience"":2}],
                ""Turrets"":[{""Type"":5,""SlotIndex"":17,""Quality"":4}],
                ""HasPendingChestOffer"":true,""PendingChestOfferType"":5,""PendingChestOfferQuality"":3}");
            var item = migrated.WeaponCollection.Single(p=>p.Type==WeaponType.MachinePistol);
            Require(item.AcquiredQualities == 16 && item.Level == 7 && item.Experience == 2 &&
                migrated.Turrets.Single().SlotIndex == 17 && migrated.Turrets.Single().Type == item.Type &&
                migrated.Coins == 9876543210L && migrated.CurrentWave == 28 && migrated.HighestWave == 73 &&
                migrated.RebirthCount == 2 && migrated.CoinMultiplier == 4.5f && migrated.Luck == 9 &&
                !migrated.MusicEnabled && !migrated.SoundEnabled && !migrated.VibrationEnabled &&
                migrated.SoundVolume == .25f && migrated.HasPendingChestOffer &&
                migrated.PendingChestOfferType == item.Type && migrated.PendingChestOfferQuality == WeaponQuality.Cosmic &&
                migrated.PendingChestOfferPrice == 29L*1800, "v13 progress and offer");
            var offer = GunArmySave.Deserialize(@"{""SaveVersion"":14,""CurrentWave"":4,""HighestWave"":4,
                ""HasPendingChestOffer"":true,""PendingChestOfferType"":0,""PendingChestOfferQuality"":1,
                ""TutorialDraws"":20,""EnhancedDraws"":2}");
            Require(offer.PendingChestOfferPrice == 60, "legacy discount");
            offer.CurrentWave = offer.HighestWave = 5;
            migrated.EnhancedDraws = 2;
            migrated.TutorialDraws = 52;
            item.AcquiredQualities |= 2;
            var path = Path.GetTempFileName();
            try
            {
                foreach (var sample in new[]{fresh,old,migrated,offer})
                {
                    var expected = GunArmySave.Serialize(sample);
                    File.WriteAllText(path, expected);
                    for (int i=0;i<5;i++)
                    {
                        var restored = GunArmySave.Deserialize(File.ReadAllText(path));
                        string actual = GunArmySave.Serialize(restored);
                        Require(actual == expected, "save drift at cycle " + i);
                        if (sample == offer) Require(restored.PendingChestOfferPrice == 60 &&
                            restored.TutorialDraws == 20 && restored.EnhancedDraws == 2, "offer drift");
                        if (sample == migrated) Require(restored.WeaponCollection.Single(p=>p.Type==item.Type)
                            .AcquiredQualities == 18, "sparse qualities");
                        File.WriteAllText(path, actual);
                    }
                }
            }
            finally { File.Delete(path); }
            return "PASS fresh, v1, v13, v14, 20 disk reloads, sparse mask 18, pending price 60";
        }
    }
}
