using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    public sealed class GunArmySlotShadows : MonoBehaviour
    {
        private readonly RawImage[] shadows = new RawImage[GunArmyGame.DefenseSegmentCount];
        private Texture2D mask;
        private GunArmyGame game;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static async void Install()
        {
            await Awaitable.NextFrameAsync();
            var owner = GunArmyGame.Instance;
            if (!Application.isPlaying || !owner || owner.GetComponent<GunArmySlotShadows>()) return;
            owner.gameObject.AddComponent<GunArmySlotShadows>().game = owner;
        }

        private void Start()
        {
            const int n = 64;
            mask = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "Slot shadow falloff", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) * 2f / n - 1f;
                float v = (y + .5f) * 2f / n - 1f;
                float a = Mathf.Clamp01(1f - u*u - v*v);
                mask.SetPixel(x, y, new Color(0, 0, 0, .65f * a * a));
            }
            mask.Apply(false, true);
            foreach (var image in game.GetComponentsInChildren<Image>(true))
            {
                if (!image.name.StartsWith("Artifact Base ", System.StringComparison.Ordinal)) continue;
                if (!int.TryParse(image.name.Substring("Artifact Base ".Length), out int i)
                    || i < 0 || i >= shadows.Length || shadows[i]) continue;
                var go = new GameObject("Weapon contact shadow", typeof(RectTransform), typeof(RawImage));
                var shadow = go.GetComponent<RawImage>();
                shadow.texture = mask;
                shadow.raycastTarget = false;
                var rect = shadow.rectTransform;
                rect.SetParent(image.transform, false);
                // Top face center (200,100) on 400x235 art, fitted by width inside a 114x185 slot.
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f + 17.5f / 400f * 114f / 185f);
                rect.sizeDelta = Vector2.zero;
                rect.anchorMin -= new Vector2(.31f, .062f);
                rect.anchorMax += new Vector2(.31f, .062f);
                rect.anchoredPosition = Vector2.zero;
                shadows[i] = shadow;
            }
        }

        private void LateUpdate()
        {
            if (!game) return;
            for (int i = 0; i < shadows.Length; i++)
                if (shadows[i]) shadows[i].enabled = i < game.DeployedTurretCount;
        }

        private void OnDestroy()
        {
            if (mask) Destroy(mask);
        }
    }
}