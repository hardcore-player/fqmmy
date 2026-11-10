using UnityEngine;

namespace GunArmy
{
    public sealed class GunArmyUIReveal : MonoBehaviour
    {
        private RectTransform rectTransform;
        private CanvasGroup canvasGroup;
        private Vector3 targetScale = Vector3.one;
        private float delay;
        private float elapsed;
        private float duration = 0.24f;
        private bool playing;

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }

        public void Play(float startDelay = 0f, float revealDuration = 0.24f)
        {
            if (rectTransform == null)
            {
                Awake();
            }

            targetScale = Vector3.one;
            delay = startDelay;
            duration = Mathf.Max(0.05f, revealDuration);
            elapsed = 0f;
            playing = true;
            rectTransform.localScale = Vector3.one * 0.78f;
            canvasGroup.alpha = 0f;
        }

        private void Update()
        {
            if (!playing)
            {
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            if (elapsed < delay)
            {
                return;
            }

            var progress = Mathf.Clamp01((elapsed - delay) / duration);
            var eased = 1f - Mathf.Pow(1f - progress, 3f);
            var overshoot = Mathf.Sin(progress * Mathf.PI) * 0.06f;
            rectTransform.localScale = targetScale * (0.78f + 0.22f * eased + overshoot);
            canvasGroup.alpha = eased;
            if (progress >= 1f)
            {
                rectTransform.localScale = targetScale;
                canvasGroup.alpha = 1f;
                playing = false;
            }
        }
    }

    public sealed class GunArmyUIFloat : MonoBehaviour
    {
        public float Distance = 10f;
        public float Speed = 2.4f;

        private RectTransform rectTransform;
        private Vector2 basePosition;
        private float phase;

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            basePosition = rectTransform.anchoredPosition;
            phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            var wave = Mathf.Sin(Time.unscaledTime * Speed + phase);
            rectTransform.anchoredPosition = basePosition + Vector2.up * (wave * Distance);
            var scale = 1f + wave * 0.018f;
            rectTransform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
