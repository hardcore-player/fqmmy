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
            turret.weaponPivot = weaponPivotObject.transform;
            turret.idleSprite = turret.weaponRenderer.sprite;
            var frameCount = GunArmyArtifactArt.AttackFrameCounts[GunArmyArtifactArt.CatalogIndex(placement.Type)];
            turret.attackSprites = new Sprite[frameCount];
            for (var frame = 0; frame < frameCount; frame++)
                turret.attackSprites[frame] = GunArmyArtifactArt.WeaponFrame(placement.Type, frame);
            turret.idleLocalPosition = turret.weaponRenderer.transform.localPosition;
            turret.weaponVisibleTopSourcePoint = visibleTopSourcePoint;
            turret.hasWeaponVisibleBounds = hasVisibleBounds;
            turret.fireTimer = Random.Range(0f, turret.FireInterval);
            GunArmyWeaponEffect.AttachWorld(turret.weaponRenderer, placement.Type);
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
                AlignWeaponArtwork();
                return;
            }
            var delta = (Vector2)target.transform.position - (Vector2)transform.position;
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            transform.localRotation = Quaternion.identity;
            weaponPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
            weaponRenderer.flipY = delta.x < 0f;
            weaponRenderer.transform.localRotation = Quaternion.Euler(0f, 0f,
                GunArmyArt.WeaponArtworkAimCorrection(weapon.Type, delta.x < 0f));
            AlignWeaponArtwork();
            fireTimer -= Time.deltaTime;
            if (fireTimer > 0.00001f || fireAnimationRemaining > 0.00001f)
            {
                return;
            }

            fireTimer = FireInterval;
            var progress = GunArmyProgression.FindOrCreate(saveData.WeaponCollection, placement.Type);
            var multiplier = DamageMultiplier(progress);
            BeginFireAnimation();
            var muzzlePosition = GetWeaponTopCenterWorldPosition();
            GunArmyBullet.Spawn(muzzlePosition, delta.normalized, weapon, multiplier, placement.Quality);
            game.Feedback.PlayWeaponShot(weapon, 0.58f);
        }

        private Vector2 GetWeaponTopCenterWorldPosition()
        {
            if (!hasWeaponVisibleBounds || weaponRenderer == null)
            {
                return weaponPivot != null ? weaponPivot.position : transform.position;
            }

            var sourcePoint = weaponVisibleTopSourcePoint;
            if (weaponRenderer.flipY) sourcePoint.y = -sourcePoint.y;
            return weaponRenderer.transform.TransformPoint(sourcePoint);
        }

        private void AlignWeaponArtwork()
        {
            // The visible center must rotate and reflect with the pixels, otherwise
            // transparent canvas margins make the weapon orbit outside its cell.
            var offset = idleLocalPosition;
            if (weaponRenderer.flipY) offset.y = -offset.y;
            weaponRenderer.transform.localPosition = weaponRenderer.transform.localRotation * offset +
                Vector3.down * fireAnimationRecoil;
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
            ShowWeaponFrame(fireAnimationRemaining > 0f ? Mathf.FloorToInt(elapsed / 0.08f) : 0);
            // Five delivered artefacts have only still art; use a restrained recoil motion.
            fireAnimationRecoil = attackSprites.Length == 0 && fireAnimationRemaining > 0f
                ? Mathf.Sin(elapsed / AttackAnimationDuration * Mathf.PI) * 0.045f : 0f;
        }

        private float AttackAnimationDuration => Mathf.Max(3, attackSprites.Length) * 0.08f;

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
            return Mathf.Pow(2f, Mathf.Max(0, progress.Level - 1)) *
                GunArmyProgression.QualityMultiplier(placement.Quality);
        }

        private float FireInterval => weapon.FireInterval;
    }
}
