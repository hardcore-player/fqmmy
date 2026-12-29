using UnityEngine;

namespace GunArmy
{
    public sealed class GunArmyTurret : MonoBehaviour
    {
        public const float MountedWeaponWorldSize = 0.92f;

        private GunArmyTurretPlacementData placement;
        private WeaponData weapon;
        private GunArmySaveData saveData;
        private float fireTimer;
        private SpriteRenderer weaponRenderer;
        private Sprite idleSprite;
        private Sprite[] attackSprites;
        private Vector3 idleLocalPosition;
        private Vector3 weaponVisibleTopSourcePoint;
        private bool hasWeaponVisibleBounds;
        private float fireAnimationRemaining;
        private float fireAnimationRecoil;

        public int SlotIndex => placement.SlotIndex;
        public int DefenseSegmentIndex { get; private set; }
        public WeaponData Weapon => weapon;
        public WeaponQuality Quality => placement.Quality;
        public int Level => GunArmyProgression.FindOrCreate(saveData.WeaponCollection, placement.Type).Level;

        public float Dps
        {
            get
            {
                var progress = GunArmyProgression.FindOrCreate(saveData.WeaponCollection, placement.Type);
                return weapon.BaseDps * DamageMultiplier(progress);
            }
        }

        public static GunArmyTurret Create(GunArmyTurretPlacementData placement, GunArmySaveData saveData,
            Transform parent, int defenseSegmentIndex, Vector2 position)
        {
            var root = new GameObject($"Defense Segment {defenseSegmentIndex + 1} Turret");
            root.transform.SetParent(parent);
            root.transform.position = position;

            var weaponPivotObject = new GameObject("Weapon Rotation Pivot");
            weaponPivotObject.transform.SetParent(root.transform, false);
            weaponPivotObject.transform.localPosition = Vector3.zero;

            var weaponObject = GunArmyVisuals.CreateBlock("Mounted Weapon", root.transform.position,
                new Vector2(0.64f, 0.24f), WeaponCatalog.Get(placement.Type).Color, 5, root.transform);
            weaponObject.transform.SetParent(weaponPivotObject.transform, false);
            weaponObject.transform.localPosition = Vector3.zero;
            GunArmyVisuals.ApplyWeaponArtwork(weaponObject, GunArmyArt.GetWeapon(placement.Type),
                MountedWeaponWorldSize, Color.white, GunArmyArt.WeaponArtworkFacesLeft(placement.Type),
                placement.Type);

            var hasVisibleBounds = GunArmyArt.TryGetWeaponVisibleBounds(placement.Type,
                GunArmyArt.GetWeaponFrame(placement.Type, 0), out var minimum, out var maximum);
            var visibleCenterX = (minimum.x + maximum.x) * 0.5f;
            if (GunArmyArt.WeaponArtworkFacesLeft(placement.Type)) visibleCenterX = -visibleCenterX;
            var visibleTopSourcePoint = new Vector3(visibleCenterX, maximum.y, 0f);
            weaponPivotObject.transform.localPosition = Vector3.zero;

            var turret = root.AddComponent<GunArmyTurret>();
            turret.placement = placement;
            turret.DefenseSegmentIndex = defenseSegmentIndex;
            turret.weapon = WeaponCatalog.Get(placement.Type);
            turret.saveData = saveData;
            turret.weaponRenderer = weaponObject.GetComponent<SpriteRenderer>();
            GunArmyQualityFx.Bind(turret.weaponRenderer, placement.Type, placement.Quality);
            turret.idleSprite = turret.weaponRenderer.sprite;
            var frameCount = GunArmyArtifactArt.AttackFrameCounts[GunArmyArtifactArt.CatalogIndex(placement.Type)];
            turret.attackSprites = new Sprite[frameCount];
            for (var frame = 0; frame < frameCount; frame++)
                turret.attackSprites[frame] = GunArmyArtifactArt.WeaponFrame(placement.Type, frame);
            turret.idleLocalPosition = turret.weaponRenderer.transform.localPosition;
            turret.weaponVisibleTopSourcePoint = visibleTopSourcePoint;
            turret.hasWeaponVisibleBounds = hasVisibleBounds;
            turret.fireTimer = Random.Range(0f, turret.FireInterval);
            return turret;
        }

        public void SetDefenseSegment(int defenseSegmentIndex, Vector2 position)
        {
            DefenseSegmentIndex = defenseSegmentIndex;
            transform.position = position;
            gameObject.name = $"Defense Segment {defenseSegmentIndex + 1} Turret";
        }

        private void Update()
        {
            var game = GunArmyGame.Instance;
            if (game == null || game.IsPaused)
            {
                return;
            }

            AdvanceFireAnimation(Time.deltaTime);
            weaponRenderer.transform.localPosition = idleLocalPosition - Vector3.up * fireAnimationRecoil;
            var target = GunArmyEnemy.FindClosestToBase(game.BasePosition);
            if (target == null)
            {
                return;
            }
            if (!AdvanceCooldown(ref fireTimer, Time.deltaTime, FireInterval))
            {
                return;
            }

            var progress = GunArmyProgression.FindOrCreate(saveData.WeaponCollection, placement.Type);
            var multiplier = DamageMultiplier(progress);
            BeginFireAnimation();
            var spawnPosition = GetWeaponTopCenterWorldPosition() + Vector2.up * 0.08f;
            var direction = (Vector2)target.transform.position - spawnPosition;
            GunArmyBullet.Spawn(spawnPosition, direction.normalized, weapon, multiplier, placement.Quality);
            game.Feedback.PlayWeaponShot(weapon, 0.58f);
        }

        // Carry frame overshoot across shots, but never queue a burst after a stall.
        internal static bool AdvanceCooldown(ref float remaining, float elapsed, float interval)
        {
            remaining -= elapsed;
            if (remaining > 0.00001f) return false;
            remaining += interval;
            if (remaining <= 0f) remaining = interval;
            return true;
        }

        private Vector2 GetWeaponTopCenterWorldPosition()
        {
            if (hasWeaponVisibleBounds)
                return weaponRenderer.transform.TransformPoint(weaponVisibleTopSourcePoint);
            var bounds = weaponRenderer.bounds;
            return new Vector2(bounds.center.x, bounds.max.y);
        }

        private void BeginFireAnimation()
        {
            fireAnimationRemaining = AttackAnimationDuration;
            ShowWeaponFrame(0);
        }

        private void AdvanceFireAnimation(float deltaTime)
        {
            if (fireAnimationRemaining <= 0f) return;
            fireAnimationRemaining -= deltaTime;
            var elapsed = AttackAnimationDuration - Mathf.Max(0f, fireAnimationRemaining);
            ShowWeaponFrame(fireAnimationRemaining > 0f ? Mathf.FloorToInt(elapsed / AttackFrameDuration) : 0);
            // Five delivered artefacts have only still art; use a restrained recoil motion.
            fireAnimationRecoil = attackSprites.Length == 0 && fireAnimationRemaining > 0f
                ? Mathf.Sin(elapsed / AttackAnimationDuration * Mathf.PI) * 0.045f : 0f;
        }

        private float AttackFrameDuration => Mathf.Min(0.08f, FireInterval / Mathf.Max(3, attackSprites.Length));
        private float AttackAnimationDuration => Mathf.Max(3, attackSprites.Length) * AttackFrameDuration;

        private void ShowWeaponFrame(int frameIndex)
        {
            var sprite = attackSprites.Length > 0
                ? attackSprites[Mathf.Clamp(frameIndex, 0, attackSprites.Length - 1)] : idleSprite;
            if (sprite == null) sprite = idleSprite;
            if (sprite == null || weaponRenderer.sprite == sprite) return;
            weaponRenderer.sprite = sprite;
            // The delivered frames share one canvas and pivot. Keeping the visual child fixed
            // preserves the intended recoil without introducing a per-frame position jump.
        }

        private float DamageMultiplier(WeaponProgressData progress)
        {
            return GunArmyProgression.DamageFactor(progress.Level, placement.Quality);
        }

        private float FireInterval => weapon.FireInterval;
    }
}
