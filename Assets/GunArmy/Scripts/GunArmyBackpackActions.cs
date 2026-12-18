using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    public sealed class GunArmyBackpackActions : MonoBehaviour
    {
        private RectTransform menu;
        private Image frame;
        private Text info, action;
        private Button equip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static async void Install()
        {
            await Awaitable.NextFrameAsync();
            var game = GunArmyGame.Instance;
            if (!Application.isPlaying || !game) return;
            var safe = game.transform.Find("GunArmy Canvas/Safe Area");
            if (safe && !safe.GetComponent<GunArmyBackpackActions>())
                safe.gameObject.AddComponent<GunArmyBackpackActions>();
        }

        private void LateUpdate()
        {
            if (!menu)
            {
                var collection = transform.Find("Weapon Collection");
                if (!collection || !collection.gameObject.activeInHierarchy) return;
                menu = collection.Find("Profile Design Area/Backpack Expanded Detail") as RectTransform;
                if (!menu) return;
                frame = menu.transform.Find("Backpack Action Artwork Bounds").GetComponent<Image>();
                info = frame.transform.Find("Backpack Expanded Detail Info Button").GetComponentInChildren<Text>(true);
                equip = frame.transform.Find("Backpack Expanded Detail Action").GetComponent<Button>();
                action = equip.GetComponentInChildren<Text>(true);
            }
            if (!menu.gameObject.activeInHierarchy) return;
            // The anchors retain the original cell bounds. Dock below, or above the bottom row.
            var h = menu.rect.height;
            var room = menu.anchorMin.y * ((RectTransform)menu.parent).rect.height;
            menu.anchoredPosition = new Vector2(0, (room >= h + 8 ? -1 : 1) * (h + 8));
            bool fallback = !frame.sprite;
            frame.color = fallback ? new Color32(66, 43, 75, 255) : Color.white;
            if (info) info.text = fallback ? "信息" : "";
            if (action) action.text = fallback ? (equip.interactable ? "操作" : "已满") : "";
        }
    }
}