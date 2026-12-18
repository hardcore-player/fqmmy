using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    // RestartCurrentWave replaces the prototype without loading another scene.
    // Keep only the binding lifetime outside that prototype.
    [DefaultExecutionOrder(-500)]
    public sealed class GunArmyBackpackLifetime : MonoBehaviour
    {
        private Transform safe;
        private GunArmyGame owner;
        private GunArmyBackpackBackdrop backdrop;
        private GunArmyBackpackLabels labels;
        private GunArmyBackpackActions actions;
        private int retryAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Object.FindFirstObjectByType<GunArmyBackpackLifetime>()) return;
            var host = new GameObject("GunArmy backpack lifetime");
            DontDestroyOnLoad(host);
            host.AddComponent<GunArmyBackpackLifetime>();
        }

        private void OnEnable()
        {
            owner = null;
            retryAt = 0;
        }

        private void Update()
        {
            var current = GunArmyGame.Instance;
            if (!current) return;
            if (owner == current && safe && backdrop && labels && actions) return;
            if (owner != current || !safe)
            {
                safe = current.transform.Find("GunArmy Canvas/Safe Area");
                if (!safe || !safe.Find("HUD")) return;
                owner = current;
                retryAt = 0;
            }
            if (!safe.TryGetComponent(out labels))
                labels = safe.gameObject.AddComponent<GunArmyBackpackLabels>();
            if (!safe.TryGetComponent(out actions))
                actions = safe.gameObject.AddComponent<GunArmyBackpackActions>();
            if (safe.TryGetComponent(out backdrop) || Time.frameCount < retryAt) return;

            // Reuse the original initializer: it binds the canvas and HUD after layout.
            // RuntimeInitializeOnLoadMethod keeps this entry point in player builds.
            retryAt = Time.frameCount + 3;
            var install = typeof(GunArmyBackpackBackdrop).GetMethod("Install",
                BindingFlags.NonPublic | BindingFlags.Static);
            if (install != null) install.Invoke(null, null);
            else Debug.LogError("Missing backpack backdrop initializer.", current);
        }
    }
}