using System.Collections.Generic;
using UnityEngine;

namespace GunArmy
{
    public static class GunArmyVisuals
    {
        public const float WeaponVisibleHeightRatio = 0.66f;
        public const float WeaponMaximumWidthRatio = 0.82f;

        private static Sprite squareSprite;
        private static Sprite shadowSprite;
        private static Sprite circleSprite;
        private static Sprite roundedRectSprite;

        public static GameObject CreateBlock(
            string name,
            Vector3 position,
            Vector2 size,
            Color color,
            int sortingOrder = 0,
            Transform parent = null)
        {
            var block = new GameObject(name);
            block.transform.SetParent(parent);
            block.transform.position = position;
            block.transform.localScale = new Vector3(size.x, size.y, 1f);

            var renderer = block.AddComponent<SpriteRenderer>();
            renderer.sprite = GetSquareSprite();
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return block;
        }

        public static void SetColor(GameObject target, Color color)
        {
            var renderer = target.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = color;
            }
        }

        public static bool ApplyArtwork(GameObject target, Sprite sprite, float targetWorldSize, Color tint)
        {
            if (target == null || sprite == null)
            {
                return false;
            }

            var renderer = target.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                return false;
            }

            renderer.sprite = sprite;
            renderer.color = tint;
            var boundsSize = sprite.bounds.size;
            var largestSide = Mathf.Max(boundsSize.x, boundsSize.y);
            if (largestSide > 0.001f)
            {
                var scale = targetWorldSize / largestSide;
                target.transform.localScale = new Vector3(scale, scale, 1f);
            }

            return true;
        }

        public static bool ApplyWeaponArtwork(GameObject target, Sprite sprite, float targetWorldSize, Color tint,
            bool sourceFacesLeft, WeaponType weaponType)
        {
            if (target == null || sprite == null)
            {
                return false;
            }

            var renderer = target.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                return false;
            }

            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.flipX = sourceFacesLeft;
            if (!GunArmyArt.TryGetWeaponVisibleBounds(weaponType, sprite, out var minimum, out var maximum) &&
                !TryGetVisibleSpriteBounds(sprite, out minimum, out maximum))
            {
                return ApplyArtwork(target, sprite, targetWorldSize, tint);
            }

            var visibleSize = maximum - minimum;
            var largestSide = Mathf.Max(visibleSize.x, visibleSize.y);
            if (largestSide <= 0.001f)
            {
                return false;
            }

            var logicalArea = new Vector2(targetWorldSize / WeaponMaximumWidthRatio,
                targetWorldSize / WeaponVisibleHeightRatio);
            var scale = CalculateWeaponScale(visibleSize, logicalArea);
            target.transform.localScale = new Vector3(scale, scale, 1f);
            var visibleCenter = (minimum + maximum) * 0.5f;
            if (sourceFacesLeft) visibleCenter.x = -visibleCenter.x;
            target.transform.localPosition = -(Vector3)(visibleCenter * scale);
            return true;
        }

        public static float CalculateWeaponScale(Vector2 visibleSize, Vector2 containerSize)
        {
            if (visibleSize.x <= 0.001f || visibleSize.y <= 0.001f ||
                containerSize.x <= 0.001f || containerSize.y <= 0.001f)
            {
                return 1f;
            }

            // Use the same visible longest-side rule everywhere. This keeps a pistol,
            // shotgun and rifle at one perceived scale instead of allowing wide source
            // artwork to occupy substantially more space than compact artwork.
            var targetLongestSide = Mathf.Min(
                containerSize.y * WeaponVisibleHeightRatio,
                containerSize.x * WeaponMaximumWidthRatio);
            return targetLongestSide / Mathf.Max(visibleSize.x, visibleSize.y);
        }

        public static bool TryGetVisibleSpriteBounds(Sprite sprite, out Vector2 minimum, out Vector2 maximum)
        {
            minimum = Vector2.zero;
            maximum = Vector2.zero;
            if (sprite == null) return false;
            var vertices = sprite.vertices;
            if (vertices == null || vertices.Length == 0) return false;
            minimum = vertices[0];
            maximum = vertices[0];
            for (var index = 1; index < vertices.Length; index++)
            {
                minimum = Vector2.Min(minimum, vertices[index]);
                maximum = Vector2.Max(maximum, vertices[index]);
            }
            return true;
        }

        public static bool ApplyArtworkToArea(GameObject target, Sprite sprite, Vector2 worldSize, Color tint)
        {
            if (target == null || sprite == null)
            {
                return false;
            }

            var renderer = target.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                return false;
            }

            renderer.sprite = sprite;
            renderer.color = tint;
            var bounds = sprite.bounds.size;
            if (bounds.x > 0.001f && bounds.y > 0.001f)
            {
                target.transform.localScale = new Vector3(worldSize.x / bounds.x, worldSize.y / bounds.y, 1f);
            }

            return true;
        }

        public static void EnsureShadow(Transform target, float width, float height, float worldOffsetY, int sortingOrder)
        {
            var shadow = target.Find("Ground Shadow");
            if (shadow == null)
            {
                var shadowObject = new GameObject("Ground Shadow");
                shadowObject.transform.SetParent(target, false);
                var renderer = shadowObject.AddComponent<SpriteRenderer>();
                renderer.sprite = GetShadowSprite();
                renderer.color = new Color(0f, 0f, 0f, 0.34f);
                shadow = shadowObject.transform;
            }

            var shadowRenderer = shadow.GetComponent<SpriteRenderer>();
            shadowRenderer.sortingOrder = sortingOrder;
            shadow.gameObject.SetActive(true);
            var scale = target.lossyScale;
            var safeX = Mathf.Max(0.001f, Mathf.Abs(scale.x));
            var safeY = Mathf.Max(0.001f, Mathf.Abs(scale.y));
            shadow.localPosition = new Vector3(0f, worldOffsetY / safeY, 0f);
            shadow.localScale = new Vector3(width / safeX, height / safeY, 1f);
        }

        private static Sprite GetShadowSprite()
        {
            if (shadowSprite != null)
            {
                return shadowSprite;
            }

            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GunArmy Runtime Shadow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var point = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    var alpha = Mathf.Clamp01(1f - point.sqrMagnitude);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
                }
            }
            texture.Apply();
            shadowSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            shadowSprite.name = "GunArmy Runtime Shadow";
            return shadowSprite;
        }

        private static Sprite GetSquareSprite()
        {
            if (squareSprite != null)
            {
                return squareSprite;
            }

            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "GunArmy Runtime Square",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();

            squareSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                1f);
            squareSprite.name = "GunArmy Runtime Square";
            return squareSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (circleSprite != null)
            {
                return circleSprite;
            }

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GunArmy Runtime Circle",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var point = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    var alpha = Mathf.Clamp01((1f - point.magnitude) * 12f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            circleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            circleSprite.name = "GunArmy Runtime Circle";
            return circleSprite;
        }

        // 9-sliced rounded rectangle used by the open-bag experience bar, stat boxes
        // and rarity pill. The sprite is tiny (64 px) and costs no package space
        // because it is generated at runtime.
        public static Sprite GetRoundedRectSprite()
        {
            if (roundedRectSprite != null)
            {
                return roundedRectSprite;
            }

            const int size = 64;
            const float radius = 20f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GunArmy Runtime Rounded Rect",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var dx = Mathf.Max(0f, Mathf.Max(radius - px, px - (size - radius)));
                    var dy = Mathf.Max(0f, Mathf.Max(radius - py, py - (size - radius)));
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            roundedRectSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                size,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
            roundedRectSprite.name = "GunArmy Runtime Rounded Rect";
            return roundedRectSprite;
        }
    }
}
