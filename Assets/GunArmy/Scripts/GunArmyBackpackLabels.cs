using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    public sealed class GunArmyBackpackLabels : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static async void Install()
        {
            await Awaitable.NextFrameAsync();
            var game = GunArmyGame.Instance;
            if (!Application.isPlaying || !game) return;
            var safe = game.transform.Find("GunArmy Canvas/Safe Area");
            if (safe && !safe.GetComponent<GunArmyBackpackLabels>())
                safe.gameObject.AddComponent<GunArmyBackpackLabels>();
        }

        private void OnTransformChildrenChanged() => enabled = true;

        private void LateUpdate()
        {
            // Wait until the lazy collection builder has finished adding all cells.
            enabled = false;
            var panel = transform.Find("Weapon Collection");
            if (!panel) return;
            foreach (var label in panel.GetComponentsInChildren<Text>(true))
            {
                if (!label.name.StartsWith("Equipped Weapon Name ", System.StringComparison.Ordinal)
                    && !label.name.StartsWith("Backpack Catalog Name ", System.StringComparison.Ordinal)) continue;
                // 180 x 145 sprite: center on the inset plaque, compensating for the font baseline.
                label.alignByGeometry = true;
                var rect = label.rectTransform;
                rect.anchorMin = new Vector2(24f / 180f, 16.5f / 145f);
                rect.anchorMax = new Vector2(154f / 180f, 42.5f / 145f);
            }
        }
    }
}