using UnityEngine;

namespace GunArmy
{
    internal static class GunArmyDepthSort
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static async void ConfigureBattleCamera()
        {
            // GunArmyBootstrap also runs after scene load and may create the camera.
            await Awaitable.NextFrameAsync();
            if (!Application.isPlaying || GunArmyGame.Instance == null) return;
            var camera = Camera.main;
            if (camera == null || !camera.orthographic) return;

            // Enemy frames share a centered pivot. Draw lower rows last, regardless of pool order.
            camera.transparencySortMode = TransparencySortMode.CustomAxis;
            camera.transparencySortAxis = Vector3.up;
        }
    }
}
