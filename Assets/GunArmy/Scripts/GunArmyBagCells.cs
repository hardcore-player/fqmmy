using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    // A new prototype can be created without a scene load.
    [DefaultExecutionOrder(850)]
    public sealed class GunArmyBagCells : MonoBehaviour
    {
        Transform safe;
        GunArmyGame game;
        RectTransform menu;
        RectTransform[] cells;
        Image artwork;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (Object.FindFirstObjectByType<GunArmyBagCells>()) return;
            var host = new GameObject("GunArmy backpack cell layout");
            DontDestroyOnLoad(host);
            host.AddComponent<GunArmyBagCells>();
        }

        void Bind(Transform design)
        {
            var labels = design.GetComponentsInChildren<Text>(true);
            var frames = new System.Collections.Generic.List<RectTransform>();
            foreach (var t in labels)
            {
                if (!t.name.StartsWith("Equipped Weapon Name ", System.StringComparison.Ordinal) &&
                    !t.name.StartsWith("Backpack Catalog Name ", System.StringComparison.Ordinal)) continue;
                frames.Add((RectTransform)t.transform.parent.parent);
                t.resizeTextForBestFit = false;
                t.fontSize = 18;
                t.fontStyle = FontStyle.Bold;
                t.alignByGeometry = true;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                if (!t.GetComponent<GunArmyLabelPixels>()) t.gameObject.AddComponent<GunArmyLabelPixels>();
            }
            cells = frames.ToArray();
            artwork = menu.Find("Backpack Action Artwork Bounds").GetComponent<Image>();
        }

        void LateUpdate()
        {
            var current = GunArmyGame.Instance;
            if (!current) return;
            if (!safe || current != game)
            {
                game = current;
                safe = current.transform.Find("GunArmy Canvas/Safe Area");
                menu = null;
                if (!safe) return;
            }
            if (!menu)
            {
                var panel = safe.Find("Weapon Collection");
                if (!panel || !panel.gameObject.activeInHierarchy) return;
                var design = panel.Find("Profile Design Area");
                if (!design) return;
                menu = design.Find("Backpack Expanded Detail") as RectTransform;
                if (!menu) return;
                Bind(design);
            }
            if (!menu.gameObject.activeInHierarchy) return;
            // Keep the original fallback labels if an action sprite is unavailable.
            var legacy = safe.GetComponent<GunArmyBackpackActions>();
            if (legacy) legacy.enabled = !artwork.sprite;
            var center = (menu.anchorMin + menu.anchorMax) * .5f;
            RectTransform target = null;
            float best = float.MaxValue;
            foreach (var cell in cells)
            {
                if (!cell) continue;
                var d = ((cell.anchorMin + cell.anchorMax) * .5f - center).sqrMagnitude;
                if (d < best) { best = d; target = cell; }
            }
            if (!target) return;
            menu.anchorMin = target.anchorMin;
            menu.anchorMax = target.anchorMax;
            menu.offsetMin = target.offsetMin;
            menu.offsetMax = target.offsetMax;
        }
    }

    public sealed class GunArmyLabelPixels : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            // Snap each glyph as a unit, preserving its size and texture coordinates.
            var vertex = new UIVertex();
            for (int i = 0; i + 3 < vh.currentVertCount; i += 4)
            {
                vh.PopulateUIVertex(ref vertex,i);
                var p = transform.TransformPoint(vertex.position);
                var delta = transform.InverseTransformVector(new Vector3(
                    Mathf.Round(p.x)-p.x, Mathf.Round(p.y)-p.y, 0));
                for (int j=0;j<4;j++)
                {
                    vh.PopulateUIVertex(ref vertex,i+j);
                    vertex.position += delta;
                    vh.SetUIVertex(vertex,i+j);
                }
            }
        }
    }
}