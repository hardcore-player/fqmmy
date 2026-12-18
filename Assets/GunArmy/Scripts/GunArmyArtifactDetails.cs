using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    [DefaultExecutionOrder(920)]
    public sealed class GunArmyArtifactDetails : MonoBehaviour
    {
        private GunArmyGame owner;
        private Transform safe, bag, window;
        private Text[] labels;
        private Text heading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (Object.FindFirstObjectByType<GunArmyArtifactDetails>()) return;
            var host = new GameObject("GunArmy artifact details");
            DontDestroyOnLoad(host);
            host.AddComponent<GunArmyArtifactDetails>();
        }

        private static void MatchInk(Text label)
        {
            if (!label) return;
            bool extra = label.text == "玉箫" || label.text == "八卦镜";
            var ink = label.GetComponent<GunArmyInkWeight>();
            if (!extra)
            {
                if (ink) ink.enabled = false;
                return;
            }
            label.fontStyle = FontStyle.Bold;
            if (!ink) ink = label.gameObject.AddComponent<GunArmyInkWeight>();
            ink.effectColor = new Color32(52,29,37,230);
            ink.effectDistance = new Vector2(1.15f,-.6f);
            ink.enabled = true;
        }

        private void LateUpdate()
        {
            var game = GunArmyGame.Instance;
            if (!game) return;
            if (owner != game || !safe)
            {
                owner = game;
                safe = game.transform.Find("GunArmy Canvas/Safe Area");
                bag = window = null;
                if (!safe) return;
            }
            if (!bag)
            {
                bag = safe.Find("Weapon Collection");
                if (!bag) return;
                labels = System.Array.FindAll(bag.GetComponentsInChildren<Text>(true), t =>
                    t.name.StartsWith("Equipped Weapon Name ", System.StringComparison.Ordinal) ||
                    t.name.StartsWith("Backpack Catalog Name ", System.StringComparison.Ordinal));
            }
            if (!window)
            {
                var panel = safe.Find("Weapon Detail Panel");
                if (!panel) return;
                window = panel.Find("Weapon Detail Window");
                if (!window) return;
                heading = window.Find("Weapon Detail Title").GetComponent<Text>();
            }
            if (bag.gameObject.activeInHierarchy)
                foreach (var label in labels) MatchInk(label);
            if (window.gameObject.activeInHierarchy) MatchInk(heading);
        }
    }

    public sealed class GunArmyInkWeight : Shadow { }
}