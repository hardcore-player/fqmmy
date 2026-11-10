using UnityEngine;

namespace GunArmy
{
    // Weapon IDs are persisted by v13 and older saves; do not renumber them.
    public enum WeaponType
    {
        Pistol = 0, Shotgun = 1, SubmachineGun = 2, Rifle = 3, SniperRifle = 4,
        MachinePistol = 5, Revolver = 6, SilencedPistol = 7, Arkham = 8, TacticalSmg = 9,
        SawedOff = 10, AutoSniper = 11, CombatSmg = 12, Crossbow = 13, BurstRifle = 14,
        HeavyPistol = 15, RpdRifle = 16, RiotShotgun = 17, CombatRifle = 18, M4 = 19,
        Pdw = 20, CombatShotgun = 21, PrecisionSniper = 22, ShortRifle = 23, VectorSmg = 24,
        SquadLmg = 25, CompoundBow = 26, ArcticSniper = 27, AutoShotgun = 28, AdvancedRifle = 29,
        Magnum500 = 30, DmrRifle = 31, Minigun = 32, RockDrill = 33, AntiMaterielRifle = 34,
        PrototypeRifle = 35, AtomicBlaster = 36, M2Browning = 37, Railgun = 38, PlasmaRifle = 39
    }

    public readonly struct WeaponData
    {
        public readonly WeaponType Type;
        public readonly string DisplayName;
        public readonly string Description;
        public readonly long Price;
        public readonly long BasePrice;
        public readonly float Damage;
        public readonly float BaseDps;
        public readonly float FireInterval;
        public readonly int ProjectileCount;
        public readonly float SpreadAngle;
        public readonly float ProjectileSpeed;
        public readonly Color Color;
        public readonly WeaponRarity Rarity;
        public readonly WeaponTrait Trait;
        public readonly string ReferenceImageName;

        public WeaponData(WeaponType type, string displayName, string description, long price,
            float damage, float fireInterval, int projectileCount, float spreadAngle,
            float projectileSpeed, Color color, WeaponRarity rarity = WeaponRarity.Common,
            WeaponTrait trait = WeaponTrait.Standard, string referenceImageName = null)
        {
            Type = type;
            DisplayName = displayName;
            Description = description;
            Price = price;
            BasePrice = price;
            Damage = damage;
            BaseDps = damage * projectileCount / Mathf.Max(0.01f, fireInterval);
            FireInterval = fireInterval;
            ProjectileCount = projectileCount;
            SpreadAngle = spreadAngle;
            ProjectileSpeed = projectileSpeed;
            Color = color;
            Rarity = rarity;
            Trait = trait;
            ReferenceImageName = referenceImageName ?? displayName;
        }
    }

    public static class WeaponCatalog
    {
        // Spreadsheet order is fixed-slot order; prices use its 换算售价 column.
        public static readonly WeaponData[] All =
        {
            Make(WeaponType.Pistol, "手枪", 20L, 3f, 5f, 1, WeaponRarity.Common),
            Make(WeaponType.MachinePistol, "机器手枪", 29L, 3f, 6f, 1, WeaponRarity.Common),
            Make(WeaponType.SubmachineGun, "紧凑型冲锋枪", 43L, 7f, 3f, 1, WeaponRarity.Common),
            Make(WeaponType.Rifle, "M16", 62L, 5f, 5f, 1, WeaponRarity.Common),
            Make(WeaponType.Shotgun, "泵式霰弹枪", 91L, 0.9f, 4f, 7, WeaponRarity.Common, WeaponTrait.Cone),
            Make(WeaponType.SniperRifle, "狩猎步枪", 133L, 0.6f, 28f, 2, WeaponRarity.Common, WeaponTrait.Piercing),
            Make(WeaponType.Revolver, "左轮手枪", 840L, 1.8f, 36f, 1, WeaponRarity.Uncommon),
            Make(WeaponType.SilencedPistol, "消音手枪", 1200L, 3.5f, 22f, 1, WeaponRarity.Uncommon),
            Make(WeaponType.Arkham, "阿卡姆", 1800L, 4f, 22f, 1, WeaponRarity.Uncommon),
            Make(WeaponType.TacticalSmg, "战术冲锋枪", 2600L, 8f, 12f, 1, WeaponRarity.Uncommon),
            Make(WeaponType.SawedOff, "短管霰弹", 3800L, 0.6f, 17f, 12, WeaponRarity.Uncommon, WeaponTrait.Cone, "锯掉的"),
            Make(WeaponType.AutoSniper, "自动狙击枪", 5600L, 2.4f, 32f, 2, WeaponRarity.Uncommon, WeaponTrait.Piercing),
            Make(WeaponType.CombatSmg, "战斗冲锋枪", 28600L, 5f, 54f, 1, WeaponRarity.Rare),
            Make(WeaponType.Crossbow, "十字弓", 41700L, 0.5f, 600f, 1, WeaponRarity.Rare),
            Make(WeaponType.BurstRifle, "连发步枪", 60900L, 5.5f, 61f, 1, WeaponRarity.Rare),
            Make(WeaponType.HeavyPistol, "重型手枪", 88900L, 2f, 185f, 1, WeaponRarity.Rare),
            Make(WeaponType.RpdRifle, "RPD步枪", 130000L, 7f, 65f, 1, WeaponRarity.Rare),
            Make(WeaponType.RiotShotgun, "防暴霰弹枪", 189000L, 2.4f, 42f, 6, WeaponRarity.Rare, WeaponTrait.Cone),
            Make(WeaponType.CombatRifle, "战斗步枪", 942000L, 3.2f, 359f, 1, WeaponRarity.Epic),
            Make(WeaponType.M4, "M4", 1400000L, 6.5f, 242f, 1, WeaponRarity.Epic),
            Make(WeaponType.Pdw, "PDW", 2000000L, 10f, 194f, 1, WeaponRarity.Epic),
            Make(WeaponType.CombatShotgun, "战斗霰弹枪", 2900000L, 1.8f, 155f, 8, WeaponRarity.Epic, WeaponTrait.Cone),
            Make(WeaponType.PrecisionSniper, "精确射击狙击枪", 6300000L, 0.7f, 1100f, 3, WeaponRarity.Epic, WeaponTrait.Piercing),
            Make(WeaponType.ShortRifle, "短管步枪", 30200000L, 6f, 813f, 1, WeaponRarity.Legendary),
            Make(WeaponType.VectorSmg, "矢量冲锋枪", 44000000L, 12f, 501f, 1, WeaponRarity.Legendary),
            Make(WeaponType.SquadLmg, "小队轻机枪", 64300000L, 8f, 834f, 1, WeaponRarity.Legendary),
            Make(WeaponType.CompoundBow, "复合弓", 93900000L, 1.2f, 6170f, 1, WeaponRarity.Legendary),
            Make(WeaponType.ArcticSniper, "北极狙击手", 137000000L, 0.7f, 4090f, 4, WeaponRarity.Legendary, WeaponTrait.Piercing),
            Make(WeaponType.AutoShotgun, "自动霰弹枪", 200000000L, 5f, 468f, 5, WeaponRarity.Legendary, WeaponTrait.Cone),
            Make(WeaponType.AdvancedRifle, "高级步枪", 995000000L, 4.5f, 5110f, 1, WeaponRarity.Mythic),
            Make(WeaponType.Magnum500, "500马格纳姆", 1500000000L, 1.4f, 20200f, 1, WeaponRarity.Mythic),
            Make(WeaponType.DmrRifle, "DMR步枪", 2100000000L, 3f, 5020f, 2, WeaponRarity.Mythic, WeaponTrait.Piercing),
            Make(WeaponType.Minigun, "迷你枪", 3100000000L, 18f, 1940f, 1, WeaponRarity.Mythic),
            Make(WeaponType.RockDrill, "钻岩机", 4500000000L, 3.5f, 1440f, 8, WeaponRarity.Mythic, WeaponTrait.Cone),
            Make(WeaponType.AntiMaterielRifle, "反物质步枪", 6600000000L, 1f, 16600f, 4, WeaponRarity.Mythic, WeaponTrait.Piercing),
            Make(WeaponType.PrototypeRifle, "原型步枪", 33800000000L, 5f, 17600f, 1, WeaponRarity.Ultimate),
            Make(WeaponType.AtomicBlaster, "原子爆能枪", 49400000000L, 1.8f, 66800f, 1, WeaponRarity.Ultimate),
            Make(WeaponType.M2Browning, "M2布朗宁", 105000000000L, 5.5f, 17600f, 2, WeaponRarity.Ultimate, WeaponTrait.Piercing),
            Make(WeaponType.Railgun, "轨道炮", 154000000000L, 0.7f, 61200f, 6, WeaponRarity.Ultimate, WeaponTrait.Piercing),
            Make(WeaponType.PlasmaRifle, "等离子步枪", 224000000000L, 2.5f, 20300f, 8, WeaponRarity.Ultimate, WeaponTrait.Piercing)
        };

        public static WeaponData Pistol => Get(WeaponType.Pistol);
        public static WeaponData Shotgun => Get(WeaponType.Shotgun);
        public static WeaponData SubmachineGun => Get(WeaponType.SubmachineGun);
        public static WeaponData Rifle => Get(WeaponType.Rifle);
        public static WeaponData SniperRifle => Get(WeaponType.SniperRifle);

        public static WeaponData Get(WeaponType type)
        {
            for (var index = 0; index < All.Length; index++)
                if (All[index].Type == type) return All[index];
            return All[0];
        }

        public static int GetFixedSlotIndex(WeaponType type)
        {
            for (var index = 0; index < All.Length; index++)
                if (All[index].Type == type) return index % 4 * 10 + index / 4;
            return -1;
        }

        private static WeaponData Make(WeaponType type, string name, long price, float shotsPerSecond,
            float damagePerProjectile, int projectiles, WeaponRarity rarity,
            WeaponTrait trait = WeaponTrait.Standard, string referenceImageName = null)
        {
            var spread = trait == WeaponTrait.Cone ? 36f : projectiles > 1 ? 4f : 0f;
            var speed = trait == WeaponTrait.Piercing ? 17f : trait == WeaponTrait.Cone ? 11f : 14f;
            return new WeaponData(type, name, GunArmyProgression.TraitName(trait), price,
                damagePerProjectile, 1f / shotsPerSecond, projectiles, spread, speed,
                GunArmyProgression.RarityColor(rarity), rarity, trait, referenceImageName);
        }
    }
}
