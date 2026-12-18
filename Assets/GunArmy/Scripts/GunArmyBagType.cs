using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    // Share the lifetime of the bag layout, including prototype restarts.
    [DefaultExecutionOrder(950)]
    public sealed class GunArmyBagType : MonoBehaviour
    {
        private GunArmyGame owner;
        private Transform safe, collection;
        private bool ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var layout = Object.FindFirstObjectByType<GunArmyBagCells>();
            if (layout && !layout.GetComponent<GunArmyBagType>())
                layout.gameObject.AddComponent<GunArmyBagType>();
        }

        void OnEnable() => ready = false;

        void LateUpdate()
        {
            var game = GunArmyGame.Instance;
            if (!game) return;
            if (game != owner || !safe)
            {
                owner = game;
                safe = game.transform.Find("GunArmy Canvas/Safe Area");
                collection = null;
                if (!safe) return;
            }
            if (!collection)
            {
                collection = safe.Find("Weapon Collection");
                ready = false;
            }
            if (ready || !collection || !collection.gameObject.activeInHierarchy) return;
            var cells = collection.GetComponentsInChildren<GunArmyLabelPixels>(true);
            if (cells.Length == 0) return;
            foreach (var cell in cells)
            {
                // Keep the original 18-unit footprint and center. Rasterize at twice
                // the resolution so complex glyphs retain their counters and strokes.
                cell.enabled = false;
                var label = cell.GetComponent<Text>();
                label.resizeTextForBestFit = false;
                label.fontStyle = FontStyle.Bold;
                label.fontSize = 36;
                label.rectTransform.localScale = new Vector3(.5f,.5f,1f);
                var stroke = cell.GetComponent<GunArmyBagStroke>();
                if (!stroke) stroke = cell.gameObject.AddComponent<GunArmyBagStroke>();
                stroke.effectColor = new Color32(52,29,37,200);
                stroke.effectDistance = new Vector2(1.4f,-.4f);
            }
            ready = true;
        }
    }

    public sealed class GunArmyBagStroke : Shadow { }
}