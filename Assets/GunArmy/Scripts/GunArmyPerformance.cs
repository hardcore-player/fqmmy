using UnityEngine;

namespace GunArmy
{
    public static class GunArmyPerformance
    {
        public static bool LowMode { get; private set; }
        public static float EffectDensity => LowMode ? 0.55f : 1f;

        public static void Apply(bool lowMode)
        {
            LowMode = lowMode;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            Application.targetFrameRate = lowMode ? 30 : 60;
        }
    }
}
