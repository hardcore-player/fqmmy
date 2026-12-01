using System.Collections.Generic;
using UnityEngine;

namespace GunArmy
{
    public enum GunArmyWeaponEffectShape { Slender, Ring }

    public static class GunArmyWeaponEffectData
    {
        public static readonly string[] StarNames = { "厚土", "御风", "玄冰", "幽冥", "烈焰", "雷霆", "纯阳" };
        private static readonly bool[] SlenderByCatalog = { true, false, true, false, false, true, true, false, false, true, true, false, true, true, true, false, false, false, true, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false };
        private static readonly Color32[] StarColors =
        {
            new Color32(255, 157, 81, 255),
            new Color32(71, 210, 194, 255),
            new Color32(138, 200, 255, 255),
            new Color32(159, 208, 91, 255),
            new Color32(255, 91, 70, 255),
            new Color32(192, 120, 255, 255),
            new Color32(255, 223, 105, 255)
        };

        private static readonly string[] TemplateFolders =
        {
            "桃木剑-剑气", "定风珠-逸散气流", "天雷鼓-震荡气劲"
        };
        private static readonly float[][] Durations =
        {
            new[] { .42f, .10f, .07f, .12f, .19f },
            new[] { .35f, .10f, .12f, .07f, .08f },
            new[] { .35f, .05f, .05f, .05f, .10f }
        };
        private static readonly Sprite[][] CachedFrames = new Sprite[TemplateFolders.Length][];

        // Visible center relative to the delivered square canvas and visible width.
        private static readonly Vector4[] Footprints =
        {
            new Vector4(-.00333f, .21667f, 0f, .82f),
            new Vector4(-.01333f, -.07667f, 0f, .72f),
            new Vector4(.00333f, -.12333f, 0f, .87333f)
        };

        public static GunArmyWeaponEffectShape Shape(WeaponType type) =>
            SlenderByCatalog[GunArmyArtifactArt.CatalogIndex(type)]
                ? GunArmyWeaponEffectShape.Slender : GunArmyWeaponEffectShape.Ring;

        public static int StarIndex(WeaponType type) => Mathf.Clamp((int)WeaponCatalog.Get(type).Rarity, 0, 6);
        public static Color StarColor(WeaponType type) => StarColors[StarIndex(type)];
        public static Vector4 Footprint(WeaponType type) => Footprints[TemplateIndex(type)];

        private static int TemplateIndex(WeaponType type)
        {
            const int thunderDrumCatalogIndex = 20;
            if (GunArmyArtifactArt.CatalogIndex(type) == thunderDrumCatalogIndex) return 2;
            return Shape(type) == GunArmyWeaponEffectShape.Slender ? 0 : 1;
        }

        private static string FramePath(int template, int frame) =>
            $"WeaponEffects/Attack/{TemplateFolders[template]}/frames/frame_{frame + 1:00}";

        public static Sprite[] Frames(WeaponType type)
        {
            var template = TemplateIndex(type);
            if (CachedFrames[template] == null)
            {
                var frames = new Sprite[Durations[template].Length];
                for (var frame = 0; frame < frames.Length; frame++)
                    frames[frame] = GunArmyArtifactArt.Load(FramePath(template, frame));
                CachedFrames[template] = frames;
            }
            return CachedFrames[template];
        }

        public static float[] FrameDurations(WeaponType type) => Durations[TemplateIndex(type)];

        public static IEnumerable<string> RequiredPaths()
        {
            for (var template = 0; template < TemplateFolders.Length; template++)
                for (var frame = 0; frame < Durations[template].Length; frame++)
                    yield return FramePath(template, frame);
        }
    }
}
