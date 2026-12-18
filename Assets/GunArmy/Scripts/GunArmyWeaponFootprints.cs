using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    [DefaultExecutionOrder(500)]
    public sealed class GunArmyWeaponFootprints : MonoBehaviour
    {
        const int Count = GunArmyGame.DefenseSegmentCount;
        readonly RawImage[] shadows = new RawImage[Count];
        readonly GunArmyTurret[] slots = new GunArmyTurret[Count];
        readonly List<GunArmyTurret> deployed = new List<GunArmyTurret>(Count);
        readonly List<Image> artwork = new List<Image>();
        readonly Vector2[] sizes = new Vector2[Count];
        GunArmyGame owner;
        Texture2D mask;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (Object.FindFirstObjectByType<GunArmyWeaponFootprints>()) return;
            var host = new GameObject("GunArmy weapon footprints");
            DontDestroyOnLoad(host);
            host.AddComponent<GunArmyWeaponFootprints>();
        }

        void Bind(GunArmyGame game)
        {
            owner = game;
            System.Array.Clear(shadows, 0, Count);
            var canvas = game.transform.Find("Battlefield Background Canvas");
            if (!canvas) return;
            canvas.GetComponentsInChildren<Image>(true, artwork);
            foreach (var image in artwork)
            {
                const string prefix = "Artifact Base ";
                if (!image.name.StartsWith(prefix, System.StringComparison.Ordinal) ||
                    !int.TryParse(image.name.Substring(prefix.Length), out int i) || i < 0 || i >= Count) continue;
                var child = image.transform.Find("Weapon contact shadow");
                if (!child)
                {
                    var go = new GameObject("Weapon contact shadow", typeof(RectTransform), typeof(RawImage));
                    child = go.transform;
                    child.SetParent(image.transform, false);
                }
                var shadow = child.GetComponent<RawImage>();
                shadow.raycastTarget = false;
                shadow.texture = mask;
                shadows[i] = shadow;
            }
            artwork.Clear();
        }

        void Awake()
        {
            const int n = 64;
            mask = new Texture2D(n,n,TextureFormat.RGBA32,false) {
                name = "Weapon footprint", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y=0;y<n;y++)
            for (int x=0;x<n;x++)
            {
                float u=(x+.5f)*2/n-1, v=(y+.5f)*2/n-1;
                float a=Mathf.Clamp01(1-u*u-v*v);
                mask.SetPixel(x,y,new Color(0,0,0,.74f*a*a));
            }
            mask.Apply(false,true);
        }

        void LateUpdate()
        {
            var game = GunArmyGame.Instance;
            if (!game) return;
            // Allow the initial HUD and its slot images to finish constructing.
            if (owner != game) { owner = game; System.Array.Clear(shadows,0,Count); return; }
            if (!shadows[0]) Bind(game);
            bool changed = deployed.Count != game.DeployedTurretCount;
            for (int i=0;i<deployed.Count && !changed;i++)
                changed = !deployed[i] || !deployed[i].isActiveAndEnabled;
            if (changed) game.GetComponentsInChildren<GunArmyTurret>(false, deployed);
            var camera = Camera.main;
            if (!camera || !camera.orthographic || camera.orthographicSize <= 0) return;
            float pixels = camera.pixelHeight / (2f * camera.orthographicSize);
            for (int i=0;i<Count;i++)
            {
                var shadow = shadows[i];
                if (!shadow) continue;
                GunArmyTurret turret = null;
                foreach (var t in deployed)
                    if (t && t.DefenseSegmentIndex == i) { turret = t; break; }
                shadow.enabled = turret != null;
                if (!turret) { slots[i] = null; continue; }
                if (slots[i] != turret)
                {
                    slots[i] = turret;
                    var type = turret.Weapon.Type;
                    var sprite = GunArmyArt.GetWeaponFrame(type,0);
                    var span = GunArmyArt.TryGetWeaponVisibleBounds(type,sprite,out var lo,out var hi)
                        ? hi-lo : Vector2.one;
                    var renderer = turret.GetComponentInChildren<SpriteRenderer>();
                    var scale = renderer.transform.lossyScale;
                    var w = Mathf.Abs(span.x*scale.x);
                    var h = Mathf.Abs(span.y*scale.y);
                    var rad = renderer.transform.eulerAngles.z * Mathf.Deg2Rad;
                    float c = Mathf.Abs(Mathf.Cos(rad)), s = Mathf.Abs(Mathf.Sin(rad));
                    sizes[i] = new Vector2(w*c+h*s,h*c+w*s);
                }

                var rect = shadow.rectTransform;
                var slot = (RectTransform)rect.parent;
                float width = slot.rect.width;
                float height = slot.rect.height;
                if (width <= 0 || height <= 0) continue;
                float artWidth = Mathf.Min(width,height*400f/235f);
                float px = Mathf.Max(1,artWidth*slot.GetComponent<Image>().canvas.scaleFactor);
                Vector2 spanPx = sizes[i]*pixels;
                float diameter = Mathf.Clamp((spanPx.x*.95f + spanPx.y*.18f)/px,.43f,.74f);
                float depth = Mathf.Clamp((spanPx.x*.21f + spanPx.y*.14f)/px,.14f,.23f);
                // The top surface is centered at (200,100) in the 400x235 base sprite.
                Vector2 center = new Vector2(.5f,.5f+17.5f/400f*artWidth/height);
                Vector2 extent = new Vector2(diameter/width,depth/height)*(.5f*artWidth);
                if ((rect.anchorMin-(center-extent)).sqrMagnitude < 1e-10f &&
                    (rect.anchorMax-(center+extent)).sqrMagnitude < 1e-10f) continue;
                rect.anchorMin = center-extent;
                rect.anchorMax = center+extent;
                rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
            }
        }

        void OnDestroy() { if (mask) Destroy(mask); }
    }
}