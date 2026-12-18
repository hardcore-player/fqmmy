using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    // The collection is built lazily under Safe Area. Keep its controls inside
    // the safe area, extending only the non-interactive backdrop to the canvas.
    public sealed class GunArmyBackpackBackdrop : MonoBehaviour
    {
        private CanvasGroup hud;
        private RectTransform canvas;
        private RectTransform panel;
        private RawImage background;
        private Texture2D pattern;
        private float savedAlpha;
        private bool showing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static async void Install()
        {
            await Awaitable.NextFrameAsync();
            var owner = GunArmyGame.Instance;
            if (!Application.isPlaying || !owner) return;
            var root = owner.transform.Find("GunArmy Canvas/Safe Area");
            if (!root || root.GetComponent<GunArmyBackpackBackdrop>()) return;
            var view = root.gameObject.AddComponent<GunArmyBackpackBackdrop>();
            view.canvas = (RectTransform)root.parent;
            view.hud = root.Find("HUD").GetComponent<CanvasGroup>();
            view.OnTransformChildrenChanged();
        }

        private void OnTransformChildrenChanged()
        {
            if (!panel) panel = transform.Find("Weapon Collection") as RectTransform;
        }

        private void LateUpdate()
        {
            bool open = panel && panel.gameObject.activeInHierarchy;
            if (!open) { Restore(); return; }
            if (!background) BuildBackground();
            if (!showing)
            {
                savedAlpha = hud.alpha;
                hud.alpha = 0f;
                showing = true;
            }
            var area = canvas.rect;
            var rect = background.rectTransform;
            rect.position = canvas.TransformPoint(area.center);
            rect.sizeDelta = area.size;
            background.uvRect = new Rect(0, 0, area.width / 96f, area.height / 96f);
        }

        private void BuildBackground()
        {
            var go = new GameObject("Backpack purple brocade", typeof(RectTransform), typeof(RawImage));
            background = go.GetComponent<RawImage>();
            background.raycastTarget = false;
            var rect = background.rectTransform;
            rect.SetParent(panel, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            if (!pattern)
            {
                const int n = 96;
                pattern = new Texture2D(n, n, TextureFormat.RGBA32, true)
                {
                    name = "Backpack diamond weave", wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Trilinear
                };
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int u = Mathf.Abs(x - 48), v = Mathf.Abs(y - 48);
                    int d = u + v;
                    int r = Mathf.Min(d, n - d);
                    bool edge = r == 47 || r == 42 || r == 13 || r == 9;
                    bool petal = r < 7 || (r < 26 && Mathf.Min(u,v) < 2);
                    int k = edge ? 9 : petal ? 6 : r / 14;
                    pattern.SetPixel(x, y, new Color32((byte)(29+k), (byte)(22+k), (byte)(43+k), 255));
                }
                pattern.Apply(true, true);
            }
            background.texture = pattern;
        }

        private void Restore()
        {
            if (showing && hud) hud.alpha = savedAlpha;
            showing = false;
        }

        private void OnDisable() => Restore();
        private void OnDestroy() { if (pattern) Destroy(pattern); }
    }
}