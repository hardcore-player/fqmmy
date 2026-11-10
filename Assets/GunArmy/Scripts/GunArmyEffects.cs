using System;
using System.Globalization;
using UnityEngine;

namespace GunArmy
{
    public sealed class GunArmyDamageText : MonoBehaviour
    {
        private const string PoolKey = "DamageTextMesh";
        private TextMesh textMesh;
        private TextMesh outlineTextMesh;
        private float life;

        public static void Spawn(Vector2 position, float damage, bool heavy)
        {
            var game = GunArmyGame.Instance;
            if (game == null || game.SaveData == null || !game.SaveData.DamageNumbersEnabled) return;

            var textObject = GunArmyPool.SpawnPlain(
                PoolKey,
                "Damage Number",
                position + Vector2.up * 0.45f,
                game.transform);

            var effect = textObject.GetComponent<GunArmyDamageText>();
            if (effect == null)
            {
                effect = textObject.AddComponent<GunArmyDamageText>();
            }

            effect.textMesh = textObject.GetComponent<TextMesh>();
            if (effect.textMesh == null)
            {
                effect.textMesh = textObject.AddComponent<TextMesh>();
            }

            effect.textMesh.text = FormatDamage(damage);
            effect.textMesh.anchor = TextAnchor.MiddleCenter;
            effect.textMesh.alignment = TextAlignment.Center;
            effect.textMesh.fontSize = 44;
            effect.textMesh.characterSize = heavy ? 0.075f : 0.06f;
            effect.textMesh.color = heavy ? new Color(1f, 0.35f, 0.1f) : Color.white;
            var meshRenderer = effect.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                meshRenderer.sortingOrder = 20;
            }

            effect.EnsureOutline();
            effect.outlineTextMesh.text = effect.textMesh.text;
            effect.outlineTextMesh.font = effect.textMesh.font;
            effect.outlineTextMesh.anchor = effect.textMesh.anchor;
            effect.outlineTextMesh.alignment = effect.textMesh.alignment;
            effect.outlineTextMesh.fontSize = effect.textMesh.fontSize;
            effect.outlineTextMesh.characterSize = effect.textMesh.characterSize * 1.12f;
            effect.outlineTextMesh.color = Color.black;
            effect.life = 0.62f;
        }

        private void EnsureOutline()
        {
            if (outlineTextMesh != null) return;

            var outlineTransform = transform.Find("Damage Number Outline");
            if (outlineTransform == null)
            {
                var outlineObject = new GameObject("Damage Number Outline");
                outlineTransform = outlineObject.transform;
                outlineTransform.SetParent(transform, false);
                outlineTransform.localPosition = Vector3.zero;
            }

            outlineTextMesh = outlineTransform.GetComponent<TextMesh>();
            if (outlineTextMesh == null)
            {
                outlineTextMesh = outlineTransform.gameObject.AddComponent<TextMesh>();
            }

            var outlineRenderer = outlineTransform.GetComponent<MeshRenderer>();
            if (outlineRenderer != null)
            {
                outlineRenderer.sortingOrder = 19;
            }
        }

        public static string FormatDamage(double value)
        {
            var rounded = Math.Max(0d, Math.Ceiling(value));
            if (rounded < 1000d) return rounded.ToString("0", CultureInfo.InvariantCulture);

            var suffixes = new[] { "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
            var suffixIndex = -1;
            while (rounded >= 1000d && suffixIndex < suffixes.Length - 1)
            {
                rounded /= 1000d;
                suffixIndex++;
            }
            if (rounded >= 1000d)
            {
                return value.ToString("0.#e+0", CultureInfo.InvariantCulture);
            }
            return rounded.ToString("0.#", CultureInfo.InvariantCulture) + suffixes[suffixIndex];
        }

        public static void HideAllActive()
        {
            var active = Resources.FindObjectsOfTypeAll<GunArmyDamageText>();
            for (var index = 0; index < active.Length; index++)
            {
                var item = active[index];
                if (item != null && item.gameObject.activeInHierarchy)
                {
                    GunArmyPool.Despawn(item.gameObject);
                }
            }
        }

        private void Update()
        {
            life -= Time.deltaTime;
            transform.position += Vector3.up * (1.1f * Time.deltaTime);
            if (textMesh != null)
            {
                var color = textMesh.color;
                color.a = Mathf.Clamp01(life / 0.3f);
                textMesh.color = color;

                if (outlineTextMesh != null)
                {
                    var outlineColor = outlineTextMesh.color;
                    outlineColor.a = color.a;
                    outlineTextMesh.color = outlineColor;
                }
            }

            if (life <= 0f)
            {
                GunArmyPool.Despawn(gameObject);
            }
        }
    }

}
