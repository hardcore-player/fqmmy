using UnityEngine;

namespace GunArmy
{
    public sealed class GunArmyRoadFlow : MonoBehaviour
    {
        private SpriteRenderer[] renderers;
        private Vector3 baseLocalPosition;
        private Color baseColor;
        private float phase;
        private float maximumAlpha;

        public void Configure(Color color, float animationPhase, float alpha)
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            baseLocalPosition = transform.localPosition;
            baseColor = color;
            phase = animationPhase;
            maximumAlpha = alpha;
        }

        public void SetAppearance(Color color, float alpha)
        {
            baseColor = color;
            maximumAlpha = alpha;
        }

        private void Update()
        {
            if (renderers == null || GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused)
            {
                return;
            }

            var progress = Mathf.Repeat(Time.time * 0.62f + phase, 1f);
            transform.localPosition = baseLocalPosition + Vector3.left * (progress * 0.22f);
            var alpha = maximumAlpha * Mathf.Lerp(0.32f, 1f, Mathf.Sin(progress * Mathf.PI));
            for (var index = 0; index < renderers.Length; index++)
            {
                var color = baseColor;
                color.a = alpha;
                renderers[index].color = color;
            }
        }
    }

    public sealed class GunArmyBaseThreatPulse : MonoBehaviour
    {
        private SpriteRenderer[] ringRenderers;
        private Vector3 baseScale;
        private readonly Color normalColor = new Color(0.15f, 0.78f, 0.92f, 0.9f);

        public void Configure()
        {
            ringRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            baseScale = transform.localScale;
        }

        private void Update()
        {
            var game = GunArmyGame.Instance;
            var warning = game != null && !game.IsPaused && game.IsBaseUnderThreat;
            var pulse = warning ? (Mathf.Sin(Time.time * 10f) + 1f) * 0.5f : 0f;
            transform.localScale = warning ? baseScale * Mathf.Lerp(1f, 1.08f, pulse) : baseScale;
            if (ringRenderers == null)
            {
                return;
            }

            var color = warning
                ? Color.Lerp(new Color(1f, 0.42f, 0.08f, 0.86f), new Color(1f, 0.08f, 0.12f, 1f), pulse)
                : normalColor;
            for (var index = 0; index < ringRenderers.Length; index++)
            {
                ringRenderers[index].color = color;
            }
        }
    }

    public sealed class GunArmyWarningLinePulse : MonoBehaviour
    {
        private SpriteRenderer[] lineRenderers;
        private readonly Color normalColor = new Color(1f, 0.74f, 0.12f, 0.9f);

        public void Configure()
        {
            lineRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        private void Update()
        {
            var game = GunArmyGame.Instance;
            var warning = game != null && !game.IsPaused && game.IsBaseUnderThreat;
            var pulse = warning ? (Mathf.Sin(Time.time * 12f) + 1f) * 0.5f : 0f;
            var color = warning
                ? Color.Lerp(new Color(1f, 0.56f, 0.08f, 0.92f), new Color(1f, 0.04f, 0.08f, 1f), pulse)
                : normalColor;
            if (lineRenderers == null)
            {
                return;
            }

            for (var index = 0; index < lineRenderers.Length; index++)
            {
                lineRenderers[index].color = color;
            }
        }
    }

    public sealed class GunArmyHomeChestIndicator : MonoBehaviour
    {
        private static readonly Color ReadyPink = new Color(1f, 0.34f, 0.82f, 0.95f);
        private static readonly Color ReadyGold = new Color(1f, 0.84f, 0.2f, 1f);

        private SpriteRenderer chestRenderer;
        private SpriteRenderer auraRenderer;
        private Vector3 baseScale;

        public void Configure()
        {
            chestRenderer = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale;

            var auraObject = GunArmyVisuals.CreateBlock("Home Chest Aura", transform.position,
                Vector2.one, ReadyPink, 4, transform);
            auraObject.transform.localPosition = Vector3.zero;
            auraRenderer = auraObject.GetComponent<SpriteRenderer>();
            auraRenderer.sprite = GunArmyVisuals.GetCircleSprite();

            RefreshNow();
        }

        public void RefreshNow()
        {
            var game = GunArmyGame.Instance;
            var ready = game != null;
            if (auraRenderer != null) auraRenderer.gameObject.SetActive(ready);
            if (chestRenderer != null) chestRenderer.color = Color.white;

            RefreshChildLayout();
            if (!ready || game == null || game.IsPaused)
            {
                transform.localScale = baseScale;
            }
        }

        private void RefreshChildLayout()
        {
            var parentScale = transform.lossyScale;
            var safeX = Mathf.Max(0.001f, Mathf.Abs(parentScale.x));
            var safeY = Mathf.Max(0.001f, Mathf.Abs(parentScale.y));
            if (auraRenderer != null)
            {
                auraRenderer.transform.localScale = new Vector3(1.5f / safeX, 1.5f / safeY, 1f);
            }
        }

        private void Update()
        {
            RefreshNow();
            var game = GunArmyGame.Instance;
            if (game == null || game.IsPaused)
            {
                return;
            }

            var pulse = (Mathf.Sin(Time.time * 4.6f) + 1f) * 0.5f;
            transform.localScale = baseScale * Mathf.Lerp(1f, 1.055f, pulse);
            if (auraRenderer != null)
            {
                auraRenderer.color = Color.Lerp(ReadyPink, ReadyGold, pulse);
            }
        }
    }

    public sealed class GunArmyTurretSlotIndicator : MonoBehaviour
    {
        private static readonly Color NormalEmptyColor = new Color(0.18f, 0.48f, 0.56f, 0.42f);
        private static readonly Color AvailableColor = new Color(0.2f, 0.95f, 0.72f, 0.78f);
        private static readonly Color PreviewColor = new Color(1f, 0.76f, 0.12f, 1f);
        private static readonly Color OccupiedColor = new Color(1f, 0.18f, 0.14f, 0.82f);
        private static readonly Color InvalidPreviewColor = new Color(1f, 0.08f, 0.1f, 1f);

        private SpriteRenderer slotRenderer;
        private Vector3 baseScale;
        private int slotIndex;
        private float phase;
        private bool configured;
        private Vector2 shapeScale = Vector2.one;

        public void Configure(int index)
        {
            slotIndex = index;
            slotRenderer = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale;
            phase = index * 0.47f;
            configured = true;
            RefreshNow();
        }

        public void RefreshNow()
        {
            if (!configured || slotRenderer == null)
            {
                return;
            }

            var game = GunArmyGame.Instance;
            var placing = game != null && game.IsPlacingTurret;
            var occupied = game != null && game.IsTurretSlotOccupied(slotIndex);
            var preview = placing && game.PlacementPreviewSlot == slotIndex;

            slotRenderer.enabled = !occupied || placing;
            if (!slotRenderer.enabled)
            {
                transform.localScale = baseScale;
                return;
            }

            if (!placing)
            {
                slotRenderer.color = NormalEmptyColor;
                transform.localScale = baseScale;
                return;
            }

            var pulse = (Mathf.Sin(Time.unscaledTime * (preview ? 7.2f : 4.6f) + phase) + 1f) * 0.5f;
            if (preview)
            {
                slotRenderer.color = occupied ? InvalidPreviewColor : PreviewColor;
                transform.localScale = baseScale * Mathf.Lerp(1.55f, 1.82f, pulse);
            }
            else if (occupied)
            {
                slotRenderer.color = OccupiedColor;
                transform.localScale = baseScale * Mathf.Lerp(1.04f, 1.14f, pulse);
            }
            else
            {
                slotRenderer.color = Color.Lerp(AvailableColor,
                    new Color(0.38f, 1f, 0.86f, 0.98f), pulse);
                transform.localScale = baseScale * Mathf.Lerp(1.04f, 1.22f, pulse);
            }
        }

        private void Update()
        {
            RefreshNow();
        }
    }

    public sealed class GunArmyVisualPulse : MonoBehaviour
    {
        private Vector3 baseScale;
        private float amplitude;
        private float speed;
        private float phase;
        private bool configured;
        private Vector2 shapeScale = Vector2.one;

        public void Configure(float pulseAmplitude, float pulseSpeed)
        {
            baseScale = transform.localScale;
            amplitude = pulseAmplitude;
            speed = pulseSpeed;
            phase = Random.value * Mathf.PI * 2f;
            configured = true;
            shapeScale = Vector2.one;
        }

        public void SetShape(float widthMultiplier, float heightMultiplier)
        {
            shapeScale = new Vector2(Mathf.Max(0.1f, widthMultiplier), Mathf.Max(0.1f, heightMultiplier));
        }

        private void Update()
        {
            if (!configured || GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused)
            {
                return;
            }

            var pulse = 1f + Mathf.Sin(Time.time * speed + phase) * amplitude;
            transform.localScale = new Vector3(
                baseScale.x * pulse * shapeScale.x,
                baseScale.y / pulse * shapeScale.y,
                baseScale.z);
        }

        private void OnDisable()
        {
            if (configured)
            {
                transform.localScale = baseScale;
            }
            shapeScale = Vector2.one;
        }
    }

    public sealed class GunArmyMuzzleFlash : MonoBehaviour
    {
        private const string PoolKey = "MuzzleFlash";
        private SpriteRenderer spriteRenderer;
        private float life;
        private Vector3 startScale;

        public static void Spawn(Vector2 position, Vector2 direction, Color color)
        {
            var flashObject = GunArmyPool.SpawnBlock(
                PoolKey,
                "Muzzle Flash",
                position,
                new Vector2(0.34f, 0.16f),
                color,
                13,
                GunArmyGame.Instance.transform);
            flashObject.transform.right = direction;
            var flash = flashObject.GetComponent<GunArmyMuzzleFlash>();
            if (flash == null)
            {
                flash = flashObject.AddComponent<GunArmyMuzzleFlash>();
            }

            flash.spriteRenderer = flashObject.GetComponent<SpriteRenderer>();
            flash.life = 0.09f;
            flash.startScale = flashObject.transform.localScale;
        }

        private void Update()
        {
            if (GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused)
            {
                return;
            }

            life -= Time.deltaTime;
            var progress = Mathf.Clamp01(1f - life / 0.09f);
            transform.localScale = Vector3.Lerp(startScale, startScale * 1.8f, progress);
            var color = spriteRenderer.color;
            color.a = 1f - progress;
            spriteRenderer.color = color;
            if (life <= 0f)
            {
                GunArmyPool.Despawn(gameObject);
            }
        }
    }

    public sealed class GunArmyDeathEcho : MonoBehaviour
    {
        private const string PoolKey = "DeathEcho";
        private SpriteRenderer spriteRenderer;
        private Vector3 startScale;
        private float life;

        public static void Spawn(SpriteRenderer source)
        {
            if (source == null || source.sprite == null)
            {
                return;
            }

            var echoObject = GunArmyPool.SpawnBlock(
                PoolKey,
                "Enemy Death Echo",
                source.transform.position,
                Vector2.one,
                Color.white,
                source.sortingOrder + 1,
                GunArmyGame.Instance.transform);
            var echo = echoObject.GetComponent<GunArmyDeathEcho>();
            if (echo == null)
            {
                echo = echoObject.AddComponent<GunArmyDeathEcho>();
            }

            echo.spriteRenderer = echoObject.GetComponent<SpriteRenderer>();
            echo.spriteRenderer.sprite = source.sprite;
            echo.spriteRenderer.flipX = source.flipX;
            echo.spriteRenderer.color = new Color(1f, 0.55f, 0.38f, 0.9f);
            echoObject.transform.rotation = source.transform.rotation;
            echoObject.transform.localScale = source.transform.lossyScale;
            echo.startScale = echoObject.transform.localScale;
            echo.life = 0.22f;
        }

        private void Update()
        {
            if (GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused)
            {
                return;
            }

            life -= Time.deltaTime;
            var progress = Mathf.Clamp01(1f - life / 0.22f);
            transform.localScale = Vector3.Lerp(startScale, startScale * 1.35f, progress);
            transform.Rotate(0f, 0f, Time.deltaTime * 80f);
            var color = spriteRenderer.color;
            color.a = 0.9f * (1f - progress);
            spriteRenderer.color = color;
            if (life <= 0f)
            {
                GunArmyPool.Despawn(gameObject);
            }
        }
    }
}
