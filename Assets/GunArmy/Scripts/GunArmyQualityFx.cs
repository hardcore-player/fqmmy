using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    // One overlay per visible item. The original sprite, masks, hit area and shadow stay intact.
    [DisallowMultipleComponent, DefaultExecutionOrder(550)]
    public sealed class GunArmyQualityFx : MonoBehaviour
    {
        Image icon;
        SpriteRenderer mounted;
        WeaponType type;
        WeaponQuality quality;
        Material effect;
        Transform layer;
        RawImage graphic;
        Sprite last;
        Vector2 lastSize;
        bool flipped;
        static Mesh quad;

        public static void Bind(Component source, WeaponType weapon, WeaponQuality tier)
        {
            if (!source) return;
            var fx = source.GetComponent<GunArmyQualityFx>();
            if (tier == WeaponQuality.Normal)
            {
                if (fx) fx.enabled = false;
                return;
            }
            if (!fx) fx = source.gameObject.AddComponent<GunArmyQualityFx>();
            fx.icon = source as Image;
            fx.mounted = source as SpriteRenderer;
            if (fx.type != weapon) fx.last = null;
            fx.type = weapon;
            fx.quality = tier;
            fx.enabled = true;
            if (!fx.effect) fx.Build();
            if (!fx.effect) return;
            fx.effect.SetFloat("_Tier", (int)tier);
            fx.effect.SetColor("_Tint", GunArmyProgression.QualityColor(tier));
        }

        void Build()
        {
            var shader = Resources.Load<Shader>("GunArmyArt/QualityAura");
            if (!shader) { enabled = false; return; }
            effect = new Material(shader) { hideFlags = HideFlags.DontSave };
            effect.SetFloat("_Phase", (int)type * .73f);
            if (icon)
            {
                var go = new GameObject("Quality aura", typeof(RectTransform), typeof(RawImage));
                graphic = go.GetComponent<RawImage>();
                graphic.raycastTarget = false;
                graphic.material = effect;
                layer = go.transform;
            }
            else
            {
                if (!quad)
                {
                    quad = new Mesh { name = "Quality quad", hideFlags = HideFlags.DontSave };
                    quad.vertices = new [] {new Vector3(-.5f,-.5f),new Vector3(-.5f,.5f),
                        new Vector3(.5f,.5f),new Vector3(.5f,-.5f)};
                    quad.uv = new [] {Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
                    quad.triangles = new [] {0,1,2,0,2,3};
                }
                var go = new GameObject("Quality aura", typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = quad;
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = effect;
                renderer.sortingLayerID = mounted.sortingLayerID;
                renderer.sortingOrder = mounted.sortingOrder + 1;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                layer = go.transform;
            }
            layer.gameObject.layer = gameObject.layer;
            layer.SetParent(transform,false);
            layer.gameObject.SetActive(false);
            last = null;
        }

        void OnDisable() { if (layer) layer.gameObject.SetActive(false); }
        void OnDestroy() { if (effect) Destroy(effect); }

        // Three top contours and one low point per source frame, alpha >= 190.
        // The CSV includes original pixel dimensions so import scaling does not shift effects.
        static System.Collections.Generic.Dictionary<Sprite, Vector2[]> anchors;
        static void LoadAnchors()
        {
            anchors = new System.Collections.Generic.Dictionary<Sprite, Vector2[]>();
            var data = Resources.Load<TextAsset>("GunArmyArt/QualityAnchors");
            if (!data) return;
            foreach (var row in data.text.Split('\n'))
            {
                var cells = row.Trim().Split(',');
                if (cells.Length != 11) continue;
                var sprite = GunArmyArtifactArt.Load("Weapons/Artifacts/" + cells[0]);
                if (!sprite) continue;
                float w = int.Parse(cells[9]), h = int.Parse(cells[10]);
                var points = new Vector2[4];
                for (int k=0; k<4; k++)
                    points[k] = new Vector2((int.Parse(cells[1+2*k])+.5f)/w,
                        1-(int.Parse(cells[2+2*k])+.5f)/h);
                anchors[sprite] = points;
            }
        }

        void LateUpdate()
        {
            if (!effect || !layer) return;
            var sprite = icon ? icon.sprite : mounted.sprite;
            bool visible = sprite && (icon ? icon.enabled : mounted.enabled);
            if (layer.gameObject.activeSelf != visible) layer.gameObject.SetActive(visible);
            if (!visible) return;
            effect.SetFloat("_Clock",Time.unscaledTime % 4096f);
            var size = icon ? icon.rectTransform.rect.size : Vector2.zero;
            bool flip = mounted && mounted.flipX;
            if (sprite == last && lastSize == size && flip == flipped) return;
            last = sprite;
            lastSize = size;
            flipped = flip;
            if (!GunArmyArt.TryGetWeaponVisibleBounds(type,sprite,out var lo,out var hi))
            {
                lo = sprite.bounds.min;
                hi = sprite.bounds.max;
            }
            var center = (lo+hi)*.5f;
            var span = hi-lo;
            float side = Mathf.Max(span.x,span.y);
            var pixels = sprite.rect.size;
            float ppu = sprite.pixelsPerUnit;
            var origin = (center*ppu + sprite.pivot);
            if (anchors == null) LoadAnchors();
            if (anchors.TryGetValue(sprite,out var points))
            {
                Vector2 Point(int k)
                {
                    var p = (Vector2.Scale(points[k],pixels)-origin)/(side*ppu);
                    if (flip) p.x = -p.x;
                    return p;
                }
                var a=Point(0); var b=Point(1); var c=Point(2); var bottom=Point(3);
                effect.SetVector("_Roots",new Vector4(a.x,a.y,b.x,b.y));
                effect.SetVector("_Tips",new Vector4(c.x,c.y,bottom.x,bottom.y));
            }
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            Vector2 unit = new Vector2((uv.z-uv.x)/pixels.x,(uv.w-uv.y)/pixels.y);
            effect.SetTexture("_Art",sprite.texture);
            effect.SetVector("_Map",new Vector4(uv.x+origin.x*unit.x,uv.y+origin.y*unit.y,
                side*ppu*unit.x*(flip ? -1 : 1),side*ppu*unit.y));
            effect.SetVector("_Limits",uv);
            effect.SetVector("_Span",new Vector4(span.x/side,span.y/side,0,0));
            if (icon)
            {
                float fit = Mathf.Min(size.x/pixels.x,size.y/pixels.y);
                graphic.rectTransform.sizeDelta = Vector2.one*(side*ppu*fit*1.5f);
                graphic.rectTransform.anchoredPosition = (origin-pixels*.5f)*fit;
            }
            else
            {
                layer.localPosition = new Vector3(flip ? -center.x : center.x,center.y,0);
                layer.localScale = Vector3.one*(side*1.5f);
            }
        }
    }
}
