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
            var hasArtwork = GunArmyVisuals.ApplyArtwork(coinObject, GunArmyArt.Coin, 0.46f, Color.white);
            coinObject.transform.rotation = hasArtwork ? Quaternion.identity : Quaternion.Euler(0f, 0f, 45f);
            var coin = coinObject.GetComponent<GunArmyCoin>();
            if (coin == null)
            {
                coin = coinObject.AddComponent<GunArmyCoin>();
            }
            coin.value = value;
            coin.Initialize();
        }

        protected override void Collect()
        {
            GunArmyGame.Instance.AddCoins(value);
            GunArmyGame.Instance.Feedback.Play(GunArmySound.Coin, 0.45f);
            GunArmyGame.Instance.Feedback.Burst(transform.position, new Color(1f, 0.8f, 0.12f), 5, 0.09f);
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
