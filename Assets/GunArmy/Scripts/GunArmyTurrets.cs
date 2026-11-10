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
        private Transform weaponPivot;
        private Sprite idleSprite;
        private Sprite recoilSprite;
        private Sprite recoverySprite;
        private Vector3 weaponVisibleTopSourcePoint;
        private Vector3 weaponVisibleBottomSourcePoint;
        private bool hasWeaponVisibleBounds;
        private float fireAnimationRemaining;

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
            var visibleBottomSourcePoint = new Vector3(visibleCenterX, minimum.y, 0f);
            var visibleTopOffset = hasVisibleBounds
                ? weaponObject.transform.localPosition.y +
                    visibleTopSourcePoint.y * weaponObject.transform.localScale.y
                : 0f;
            weaponPivotObject.transform.localPosition = new Vector3(
                0f,
                GunArmyGame.DefenseSegmentGridTopOffset - visibleTopOffset,
                0f);

            var turret = root.AddComponent<GunArmyTurret>();
            turret.placement = placement;
            turret.DefenseSegmentIndex = defenseSegmentIndex;
            turret.weapon = WeaponCatalog.Get(placement.Type);
            turret.saveData = saveData;
            turret.weaponRenderer = weaponObject.GetComponent<SpriteRenderer>();
            turret.weaponPivot = weaponPivotObject.transform;
            turret.idleSprite = turret.weaponRenderer.sprite;
            turret.recoilSprite = GunArmyArt.GetWeaponFrame(placement.Type, 1);
            turret.recoverySprite = GunArmyArt.GetWeaponFrame(placement.Type, 2);
            turret.weaponVisibleTopSourcePoint = visibleTopSourcePoint;
            turret.weaponVisibleBottomSourcePoint = visibleBottomSourcePoint;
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
            var target = GunArmyEnemy.FindClosestToBase(game.BasePosition);
            if (target == null)
            {
                return;
            }
            var delta = (Vector2)target.transform.position - (Vector2)transform.position;
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            transform.localRotation = Quaternion.identity;
            weaponPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
            weaponRenderer.flipY = delta.x < 0f;
            weaponRenderer.transform.localRotation = Quaternion.Euler(0f, 0f,
                GunArmyArt.WeaponArtworkAimCorrection(weapon.Type, delta.x < 0f));
            fireTimer -= Time.deltaTime;
            if (fireTimer > 0f)
            {
                return;
            }

            fireTimer = FireInterval;
            var progress = GunArmyProgression.FindOrCreate(saveData.WeaponCollection, placement.Type);
            var multiplier = DamageMultiplier(progress);
            var muzzlePosition = GetWeaponTopCenterWorldPosition();
            for (var index = 0; index < weapon.ProjectileCount; index++)
            {
                var offset = weapon.ProjectileCount <= 1 ? 0f :
                    Mathf.Lerp(-weapon.SpreadAngle * 0.5f, weapon.SpreadAngle * 0.5f,
                        index / (float)(weapon.ProjectileCount - 1));
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, offset) * (Vector3)delta.normalized);
                GunArmyBullet.Spawn(muzzlePosition, direction, weapon, multiplier,
                    placement.Quality);
            }
            BeginFireAnimation();
            game.Feedback.PlayWeaponShot(weapon, 0.58f);
        }

        private Vector2 GetWeaponTopCenterWorldPosition()
        {
            if (!hasWeaponVisibleBounds || weaponRenderer == null)
            {
                return weaponPivot != null ? weaponPivot.position : transform.position;
            }

            var sourcePoint = weaponRenderer.flipY
                ? weaponVisibleBottomSourcePoint
                : weaponVisibleTopSourcePoint;
            return weaponRenderer.transform.TransformPoint(sourcePoint);
        }

        private void BeginFireAnimation()
        {
            if (fireAnimationRemaining > 0f || recoilSprite == null)
                return;
            fireAnimationRemaining = 0.2f;
            ShowWeaponFrame(1);
        }

        private void AdvanceFireAnimation(float deltaTime)
        {
            if (fireAnimationRemaining <= 0f) return;
            fireAnimationRemaining -= deltaTime;
            ShowWeaponFrame(fireAnimationRemaining > 0.1f ? 1 : fireAnimationRemaining > 0f ? 2 : 0);
        }

        private void ShowWeaponFrame(int frameIndex)
        {
            var sprite = frameIndex == 1 ? recoilSprite : frameIndex == 2 ? recoverySprite : idleSprite;
            if (sprite == null) sprite = idleSprite;
            if (sprite == null || weaponRenderer.sprite == sprite) return;
            weaponRenderer.sprite = sprite;
            // The delivered frames share one canvas and pivot. Keeping the visual child fixed
            // preserves the intended recoil without introducing a per-frame position jump.
        }

        private float DamageMultiplier(WeaponProgressData progress)
        {
            return Mathf.Pow(2f, Mathf.Max(0, progress.Level - 1)) *
                GunArmyProgression.QualityMultiplier(placement.Quality);
        }

        private float FireInterval => weapon.FireInterval;
    }
}
