using System;
using System.Collections.Generic;
using UnityEngine;

namespace GunArmy
{
    [Serializable]
    public sealed class GunArmyTurretPlacementData
    {
        public int SlotIndex = -1;
        public WeaponType Type = WeaponType.Pistol;
        public WeaponQuality Quality = WeaponQuality.Normal;
    }

    [Serializable]
    public sealed class GunArmySaveData
    {
        public int SaveVersion = 14;
        public int EnhancedDraws, TutorialDraws;
        public int PendingChestOfferLevel = 1;
        public int PermanentCoins;
        public long Coins;
        public int CurrentWave = 1;
        public int HighestWave = 1;
        public int Luck = 1;
        public float CoinMultiplier = 1f;
        public int RebirthCount;
        public int RebirthReferenceWave;
        public bool RebirthUnlocked;
        public GunArmyCharacter Character = GunArmyCharacter.Male;
        public bool CharacterChosen;
        public List<WeaponProgressData> WeaponCollection = new List<WeaponProgressData>();
        public bool KeepDeployedOrder;
        public List<GunArmyTurretPlacementData> Turrets = new List<GunArmyTurretPlacementData>();
        // 已停用的永久强化字段仅为兼容旧存档保留，不再影响游戏数值。
        public int HealthLevel;
        public int DamageLevel;
        public int CoinLevel;
        public int TotalRuns;
        public int BestKills;
        public bool MusicEnabled = true;
        public bool SoundEnabled = true;
        public float MusicVolume = 1f;
        public float SoundVolume = 1f;
        public bool VibrationEnabled = true;
        public bool DamageNumbersEnabled = true;
        public bool CampaignCompleted;
        public bool LowPerformanceMode;
        public long LastActiveUtcTicks;
        public long PendingOfflineReward;
        public int PendingOfflineMinutes;
        public long LastShareRewardUtcDay = -1L;
        public long OnlineRewardDay;
        public double OnlineRewardSeconds;
        public long OnlineRewardBasis;
        public int OnlineRewardClaimedMask;
        public List<string> FriendPlayerIds = new List<string>();
        public int ChestOpenChances;
        public bool HasPendingChestOffer;
        public long PendingChestOfferPrice;
        public WeaponType PendingChestOfferType = WeaponType.Pistol;
        public WeaponQuality PendingChestOfferQuality = WeaponQuality.Normal;
        public bool FirstChestOfferGenerated;
    }

    public static class GunArmySave
    {
        private const string SaveKey = "GunArmy.Save.v14";
        private const string VersionThirteenSaveKey = "GunArmy.Save.v13";
        private const string VersionTwelveSaveKey = "GunArmy.Save.v12";
        private const string VersionElevenSaveKey = "GunArmy.Save.v11";
        private const string VersionTenSaveKey = "GunArmy.Save.v10";
        private const string VersionNineSaveKey = "GunArmy.Save.v9";
        private const string VersionEightSaveKey = "GunArmy.Save.v8";
        private const string VersionSevenSaveKey = "GunArmy.Save.v7";
        private const string VersionSixSaveKey = "GunArmy.Save.v6";
        private const string VersionFiveSaveKey = "GunArmy.Save.v5";
        private const string VersionFourSaveKey = "GunArmy.Save.v4";
        private const string VersionThreeSaveKey = "GunArmy.Save.v3";
        private const string VersionTwoSaveKey = "GunArmy.Save.v2";
        private const string LegacySaveKey = "GunArmy.Save.v1";
        private const int CurrentSaveVersion = 14;
        public const int MaxUpgradeLevel = 10;

        public static GunArmySaveData Load()
        {
            var sourceKey = FindStoredSave(out var storedJson);
            // Only an absent key creates a new game. Never replace an unreadable save.
            var data = sourceKey == null ? CreateNew() : Deserialize(storedJson,
                int.Parse(sourceKey.Substring(sourceKey.LastIndexOf('v') + 1)));
            if (sourceKey != SaveKey) Save(data);
            return data;
        }

        public static GunArmySaveData CreateNew()
        {
            var data = new GunArmySaveData();
            data.Turrets.Add(new GunArmyTurretPlacementData
            {
                SlotIndex = WeaponCatalog.GetFixedSlotIndex(WeaponType.Pistol),
                Type = WeaponType.Pistol,
                Quality = WeaponQuality.Normal
            });
            Normalize(data);
            return data;
        }

        // Pure codec shared by local storage and isolated migration checks.
        public static GunArmySaveData Deserialize(string json, int sourceVersion = CurrentSaveVersion)
        {
            if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{"))
                throw new FormatException("Invalid GunArmy save");
            var data = new GunArmySaveData { SaveVersion = sourceVersion };
            JsonUtility.FromJsonOverwrite(json, data);
            if (data.SaveVersion > CurrentSaveVersion)
                throw new NotSupportedException("Newer GunArmy save version");
            data.WeaponCollection?.RemoveAll(p => p == null);
            if (data.SaveVersion < 1)
            {
                data.SaveVersion = 1;
                data.SoundEnabled = true;
                data.VibrationEnabled = true;
            }
            if (data.SaveVersion < 2)
            {
                data.LowPerformanceMode = false;
            }
            if (data.SaveVersion < 3)
            {
                data.Coins = Mathf.Max(0, data.PermanentCoins);
                data.CurrentWave = 1;
                data.HighestWave = 1;
                data.CoinMultiplier = 1f;
            }
            if (data.SaveVersion < 4)
            {
                data.LastActiveUtcTicks = DateTime.UtcNow.Ticks;
            }
            if (data.SaveVersion < 5 && (data.Turrets == null || data.Turrets.Count == 0))
            {
                MigrateTurrets(data);
            }
            if (data.SaveVersion < 6)
            {
                data.Luck = Mathf.Max(1, data.Luck);
                data.PendingOfflineReward = 0L;
                data.PendingOfflineMinutes = 0;
            }
            if (data.SaveVersion < 7)
            {
                data.FriendPlayerIds = new List<string>();
            }
            if (data.SaveVersion < 8)
            {
                data.ChestOpenChances = 0;
            }
            if (data.SaveVersion < 9)
            {
                data.MusicEnabled = true;
            }
            if (data.SaveVersion < 10)
            {
                data.CampaignCompleted = false;
            }
            if (data.SaveVersion < 11)
            {
                data.DamageNumbersEnabled = true;
            }
            if (data.SaveVersion < 12)
            {
                data.HasPendingChestOffer = false;
                data.PendingChestOfferType = WeaponType.Pistol;
                data.PendingChestOfferQuality = WeaponQuality.Normal;
            }
            if (data.SaveVersion < 13)
            {
                data.MusicVolume = 1f;
                data.SoundVolume = 1f;
            }
            if (data.SaveVersion < 14)
            {
                data.FirstChestOfferGenerated = true;
            }
            Normalize(data);
            return data;
        }

        public static string Serialize(GunArmySaveData data)
        {
            Normalize(data);
            return JsonUtility.ToJson(data);
        }

        public static void Save(GunArmySaveData data)
        {
            data.LastActiveUtcTicks = DateTime.UtcNow.Ticks;
            var json = Serialize(data);
            GunArmyPlatformService.SetLocalString(SaveKey, json);
            GunArmyPlatformService.Current?.SaveCloud(json, _ => { });
        }

        private static string FindStoredSave(out string json)
        {
            var keys = new[]
            {
                SaveKey, VersionThirteenSaveKey, VersionTwelveSaveKey, VersionElevenSaveKey, VersionTenSaveKey,
                VersionNineSaveKey, VersionEightSaveKey, VersionSevenSaveKey, VersionSixSaveKey,
                VersionFiveSaveKey, VersionFourSaveKey, VersionThreeSaveKey, VersionTwoSaveKey,
                LegacySaveKey
            };
            for (var index = 0; index < keys.Length; index++)
            {
                if (GunArmyPlatformService.TryGetLocalString(keys[index], out json))
                {
                    return keys[index];
                }
            }
            json = null;
            return null;
        }

        private static void Normalize(GunArmySaveData data)
        {
            data.PendingChestOfferLevel = Mathf.Clamp(data.PendingChestOfferLevel, 1, 16);
            data.SaveVersion = CurrentSaveVersion;
            data.Coins = Math.Max(0L, data.Coins);
            data.PermanentCoins = (int)Math.Min(int.MaxValue, data.Coins);
            data.CurrentWave = Mathf.Clamp(data.CurrentWave, 1, GunArmyLevelDesign.MaximumLevel);
            data.HighestWave = Mathf.Clamp(Mathf.Max(data.CurrentWave, data.HighestWave), 1,
                GunArmyLevelDesign.MaximumLevel);
            data.Luck = Mathf.Max(1, data.Luck);
            data.CoinMultiplier = Mathf.Max(1f, data.CoinMultiplier);
            data.MusicVolume = Mathf.Clamp01(data.MusicVolume);
            data.SoundVolume = Mathf.Clamp01(data.SoundVolume);
            data.RebirthCount = Mathf.Max(0, data.RebirthCount);
            // Legacy runs have no snapshot. Adopt the best known wave only once.
            if (data.RebirthCount == 0) data.RebirthReferenceWave = 0;
            else if (data.RebirthReferenceWave < 1 || data.RebirthReferenceWave > data.HighestWave)
                data.RebirthReferenceWave = data.HighestWave;
            data.HealthLevel = Mathf.Clamp(data.HealthLevel, 0, MaxUpgradeLevel);
            data.DamageLevel = Mathf.Clamp(data.DamageLevel, 0, MaxUpgradeLevel);
            data.CoinLevel = Mathf.Clamp(data.CoinLevel, 0, MaxUpgradeLevel);
            data.TotalRuns = Mathf.Max(0, data.TotalRuns);
            data.BestKills = Mathf.Max(0, data.BestKills);
            data.PendingOfflineReward = Math.Max(0L, data.PendingOfflineReward);
            data.PendingOfflineMinutes = Mathf.Clamp(data.PendingOfflineMinutes, 0,
                GunArmyProgression.MaximumOfflineHours * 60);
            data.LastShareRewardUtcDay = Math.Max(-1L, data.LastShareRewardUtcDay);
            data.ChestOpenChances = Mathf.Max(0, data.ChestOpenChances);
            data.PendingChestOfferType = (WeaponType)Mathf.Clamp((int)data.PendingChestOfferType,
                0, WeaponCatalog.All.Length - 1);
            data.PendingChestOfferQuality = (WeaponQuality)Mathf.Clamp((int)data.PendingChestOfferQuality,
                (int)WeaponQuality.Normal, (int)WeaponQuality.Ultimate);
            data.EnhancedDraws = Mathf.Clamp(data.EnhancedDraws, 0, GunArmyEconomy.BoostDrawCount);
            if (!data.HasPendingChestOffer) data.PendingChestOfferPrice = 0;
            if (data.FriendPlayerIds == null) data.FriendPlayerIds = new List<string>();
            var friendIds = new HashSet<string>();
            for (var index = data.FriendPlayerIds.Count - 1; index >= 0; index--)
            {
                var playerId = data.FriendPlayerIds[index];
                if (string.IsNullOrEmpty(playerId) || !friendIds.Add(playerId))
                {
                    data.FriendPlayerIds.RemoveAt(index);
                }
            }
            if (data.LastActiveUtcTicks <= 0L || data.LastActiveUtcTicks > DateTime.MaxValue.Ticks)
            {
                data.LastActiveUtcTicks = DateTime.UtcNow.Ticks;
            }
            if (data.WeaponCollection == null) data.WeaponCollection = new List<WeaponProgressData>();
            // Legacy duplicates must not become extra items or farmable XP on reload.
            var unique = new Dictionary<WeaponType, WeaponProgressData>();
            data.WeaponCollection.RemoveAll(p =>
            {
                if (p == null || (uint)p.Type >= WeaponCatalog.All.Length) return true;
                p.Quality = (WeaponQuality)Mathf.Clamp((int)p.Quality, 0, (int)WeaponQuality.Ultimate);
                p.AcquiredQualities &= 0x7f;
                if (p.Unlocked) p.AcquiredQualities |= 1 << (int)p.Quality;
                if (!unique.TryGetValue(p.Type, out var current))
                {
                    unique.Add(p.Type, p);
                    return false;
                }

                current.AcquiredQualities |= p.AcquiredQualities;
                if (!p.Unlocked) return true;
                if (!current.Unlocked || p.Quality > current.Quality) current.Quality = p.Quality;
                if (!current.Unlocked || p.Level > current.Level ||
                    (p.Level == current.Level && p.Experience > current.Experience))
                {
                    current.Level = p.Level;
                    current.Experience = p.Experience;
                }
                current.Unlocked = true;
                return true;
            });
            foreach (var weapon in WeaponCatalog.All)
            {
                var progress = GunArmyProgression.FindOrCreate(data.WeaponCollection, weapon.Type);
                progress.Level = Mathf.Max(1, progress.Level);
                progress.Experience = Mathf.Max(0, progress.Experience);
            }
            var starter = GunArmyProgression.FindOrCreate(data.WeaponCollection, WeaponType.Pistol);
            starter.Unlocked = true;
            starter.AcquiredQualities |= 1 << (int)starter.Quality;
            NormalizeTurrets(data);
            // Older offers stored only type and quality. Recover the price once.
            if (data.HasPendingChestOffer && data.PendingChestOfferPrice <= 0)
                data.PendingChestOfferPrice = GunArmyEconomy.Price(data,
                    WeaponCatalog.Get(data.PendingChestOfferType), data.PendingChestOfferQuality, true);
        }

        private static void MigrateTurrets(GunArmySaveData data)
        {
            data.Turrets = new List<GunArmyTurretPlacementData>();
            if (data.WeaponCollection != null)
            {
                foreach (var weapon in WeaponCatalog.All)
                {
                    var progress = GunArmyProgression.FindOrCreate(data.WeaponCollection, weapon.Type);
                    if (!progress.Unlocked || data.Turrets.Count >= GunArmyGame.TurretSlotCount)
                    {
                        continue;
                    }
                    data.Turrets.Add(new GunArmyTurretPlacementData
                    {
                        SlotIndex = data.Turrets.Count,
                        Type = weapon.Type,
                        Quality = progress.Quality
                    });
                }
            }
        }

        private static void NormalizeTurrets(GunArmySaveData data)
        {
            if (data.Turrets == null)
            {
                data.Turrets = new List<GunArmyTurretPlacementData>();
            }

            var normalized = new List<GunArmyTurretPlacementData>(data.Turrets.Count);
            var seenTypes = new HashSet<WeaponType>();
            for (var index = 0; index < data.Turrets.Count; index++)
            {
                var turret = data.Turrets[index];
                if (turret == null || (int)turret.Type < 0 || (int)turret.Type >= WeaponCatalog.All.Length ||
                    !seenTypes.Add(turret.Type))
                {
                    continue;
                }

                var progress = GunArmyProgression.FindOrCreate(data.WeaponCollection, turret.Type);
                if (!progress.Unlocked) continue;
                var turretQuality = (WeaponQuality)Mathf.Clamp((int)turret.Quality,
                    (int)WeaponQuality.Normal, (int)WeaponQuality.Ultimate);
                if (turretQuality > progress.Quality) progress.Quality = turretQuality;
                progress.AcquiredQualities |= 1 << (int)progress.Quality;
                turret.Quality = progress.Quality;
                normalized.Add(turret);
            }

            // Reserve valid positions before repairing duplicate or obsolete slots.
            var occupied = new bool[GunArmyGame.TurretSlotCount];
            foreach (var turret in normalized)
            {
                int slot = turret.SlotIndex;
                if (slot < 0 || slot >= occupied.Length || occupied[slot]) turret.SlotIndex = -1;
                else occupied[slot] = true;
            }
            foreach (var turret in normalized)
            {
                if (turret.SlotIndex >= 0) continue;
                int preferred = WeaponCatalog.GetFixedSlotIndex(turret.Type);
                turret.SlotIndex = occupied[preferred] ? Array.IndexOf(occupied, false) : preferred;
                occupied[turret.SlotIndex] = true;
            }
            data.Turrets.Clear();
            data.Turrets.AddRange(normalized);
        }

        public static void AddCoins(GunArmySaveData data, long amount)
        {
            if (amount <= 0L) return;
            data.Coins = data.Coins > long.MaxValue - amount ? long.MaxValue : data.Coins + amount;
            data.PermanentCoins = (int)Math.Min(int.MaxValue, data.Coins);
        }

        public static bool TrySpendCoins(GunArmySaveData data, long amount)
        {
            if (amount < 0L || data.Coins < amount)
            {
                return false;
            }

            data.Coins -= amount;
            data.PermanentCoins = (int)Math.Min(int.MaxValue, data.Coins);
            return true;
        }

        public static void SelectCharacter(GunArmySaveData data, GunArmyCharacter character)
        {
            data.Character = character;
            data.CharacterChosen = true;
            Save(data);
        }
    }
}

