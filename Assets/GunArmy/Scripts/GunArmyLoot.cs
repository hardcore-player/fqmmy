using UnityEngine;

namespace GunArmy
{
    public abstract class GunArmyPickup : MonoBehaviour
    {
        private float life;

        public void Initialize()
        {
            life = 18f;
        }

        protected virtual void Update()
        {
            if (GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused)
            {
                return;
            }

            life -= Time.deltaTime;
            var delta = GunArmyGame.Instance.BasePosition - (Vector2)transform.position;
            transform.position += (Vector3)(delta.normalized * (4.8f * Time.deltaTime));

            if (delta.sqrMagnitude < 0.3f)
            {
                Collect();
            }
            else if (life <= 0f)
            {
                GunArmyPool.Despawn(gameObject);
            }
        }

        protected abstract void Collect();
    }

    public sealed class GunArmyCoin : GunArmyPickup
    {
        private long value;
        private SpriteRenderer coinRenderer;
        private float animationElapsed;
        private Vector3 dropPosition;
        private const float FlightDuration = 0.55f;

        public static void Spawn(Vector2 position, long value)
        {
            var coinObject = GunArmyPool.SpawnBlock(
                "Coin",
                "Coin",
                position,
                new Vector2(0.32f, 0.32f),
                new Color(1f, 0.78f, 0.05f),
                6,
                GunArmyGame.Instance.transform);
            var firstFrame = GunArmyArt.CoinDropFrame(0);
            var hasArtwork = GunArmyVisuals.ApplyArtwork(coinObject,
                firstFrame != null ? firstFrame : GunArmyArt.Coin, firstFrame != null ? 1.1f : .46f, Color.white);
            coinObject.transform.rotation = hasArtwork ? Quaternion.identity : Quaternion.Euler(0f, 0f, 45f);
            var coin = coinObject.GetComponent<GunArmyCoin>();
            if (coin == null)
            {
                coin = coinObject.AddComponent<GunArmyCoin>();
            }
            coin.value = value;
            coin.coinRenderer = coinObject.GetComponent<SpriteRenderer>();
            coin.animationElapsed = 0f;
            coin.dropPosition = coinObject.transform.position;
            coin.Initialize();
        }

        protected override void Update()
        {
            if (GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused) return;
            AdvanceDropAnimation(Time.deltaTime);
            var flightTime = animationElapsed - GunArmyArt.CoinDropFrameDuration * 8f;
            if (flightTime < 0f) return;
            var progress = Mathf.Clamp01(flightTime / FlightDuration);
            if (GunArmyGame.Instance.TryGetCoinCollectionTarget(dropPosition, out var target))
                transform.position = Vector3.Lerp(dropPosition, target, Mathf.SmoothStep(0f, 1f, progress));
            if (progress >= 1f) Collect();
        }

        private void AdvanceDropAnimation(float deltaTime)
        {
            animationElapsed += Mathf.Max(0f, deltaTime);
            var frame = Mathf.Min(7, Mathf.FloorToInt(animationElapsed / GunArmyArt.CoinDropFrameDuration));
            var sprite = GunArmyArt.CoinDropFrame(frame);
            if (sprite != null) coinRenderer.sprite = sprite;
        }

        protected override void Collect()
        {
            GunArmyGame.Instance.AddCoins(value);
            GunArmyGame.Instance.Feedback.Play(GunArmySound.Coin, 0.45f);

            GunArmyPool.Despawn(gameObject);
        }
    }

    public sealed class GunArmyChest : GunArmyPickup
    {
        public static void Spawn(Vector2 position)
        {
            var chestObject = GunArmyPool.SpawnBlock(
                "WeaponChest",
                "Weapon Chest",
                position,
                new Vector2(0.72f, 0.58f),
                new Color(0.95f, 0.42f, 0.9f),
                6,
                GunArmyGame.Instance.transform);
            var hasArtwork = GunArmyVisuals.ApplyArtwork(chestObject, GunArmyArt.Chest, 1.05f, Color.white);
            var existingLid = chestObject.transform.Find("Chest Lid");
            if (existingLid != null)
            {
                existingLid.gameObject.SetActive(!hasArtwork);
            }
            else if (!hasArtwork)
            {
                var lid = GunArmyVisuals.CreateBlock(
                    "Chest Lid",
                    position,
                    new Vector2(0.8f, 0.14f),
                    new Color(1f, 0.72f, 0.25f),
                    7,
                    chestObject.transform);
                lid.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            }

            var chest = chestObject.GetComponent<GunArmyChest>();
            if (chest == null)
            {
                chest = chestObject.AddComponent<GunArmyChest>();
            }
            chest.Initialize();
        }

        protected override void Collect()
        {
            GunArmyGame.Instance.OpenChest();
            GunArmyPool.Despawn(gameObject);
        }
    }
}
