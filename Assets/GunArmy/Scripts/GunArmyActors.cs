using System.Collections.Generic;
using UnityEngine;

namespace GunArmy
{
    public sealed class GunArmyPlayer : MonoBehaviour
    {
        public float MaxHealth { get; private set; } = 100f;
        public float Health { get; private set; } = 100f;
        public WeaponData Weapon { get; private set; } = WeaponCatalog.Pistol;
        public int WeaponLevel { get; private set; } = 1;
        public Vector2 JoystickInput { get; private set; }
        public GunArmyCharacter Character => character;
        public GunArmyFacing Facing => facing;
        public bool IsAlive => gameObject.activeSelf;
        public bool IsOnRoad => GunArmyGame.Instance != null && GunArmyGame.Instance.IsOnWorldRoad(transform.position);
        public float CurrentSpeedMultiplier => IsOnRoad ? RoadSpeedMultiplier : 1f;
        public float TotalDps
        {
            get
            {
                if (progressionData == null) return 0f;
                var total = 0f;
                foreach (var weapon in WeaponCatalog.All)
                {
                    total += GunArmyProgression.GetDps(weapon,
                        GunArmyProgression.FindOrCreate(progressionData.WeaponCollection, weapon.Type));
                }
                return total;
            }
        }

        private const float MoveSpeed = 5.2f;
        public const float RoadSpeedMultiplier = 1.25f;
        private readonly float[] fireTimers = new float[WeaponCatalog.All.Length];
        private int joystickFingerId = -1;
        private Transform gunVisual;
        private SpriteRenderer bodyRenderer;
        private Color bodyBaseColor;
        private GunArmyCharacter character;
        private GunArmyFacing facing = GunArmyFacing.Front;
        private GunArmySaveData progressionData;

        public void Initialize()
        {
            var body = GunArmyVisuals.CreateBlock(
                "Player Body",
                transform.position,
                new Vector2(0.72f, 0.72f),
                new Color(0.2f, 0.85f, 1f),
                10,
                transform);
            body.transform.localPosition = Vector3.zero;
            bodyRenderer = body.GetComponent<SpriteRenderer>();
            character = GunArmyGame.Instance != null ? GunArmyGame.Instance.SaveData.Character : GunArmyCharacter.Male;
            bodyBaseColor = GunArmyVisuals.ApplyArtwork(body, GunArmyArt.GetHero(character), 1.28f, Color.white)
                ? Color.white
                : new Color(0.2f, 0.85f, 1f);
            var playerPulse = body.AddComponent<GunArmyVisualPulse>();
            playerPulse.Configure(0.018f, 5.5f);
            GunArmyVisuals.EnsureShadow(transform, 0.76f, 0.26f, -0.38f, 8);

            var gun = GunArmyVisuals.CreateBlock(
                "Gun",
                transform.position,
                new Vector2(0.72f, 0.16f),
                Weapon.Color,
                11,
                transform);
            gun.transform.localPosition = new Vector3(0.5f, 0f, 0f);
            gunVisual = gun.transform;
            ApplyWeaponArtwork();
            gun.SetActive(false);
        }

        public void ApplyPermanentUpgrades(GunArmySaveData saveData)
        {
            progressionData = saveData;
            MaxHealth = 100f;
            Health = MaxHealth;
            var pistolProgress = GunArmyProgression.FindOrCreate(saveData.WeaponCollection, WeaponType.Pistol);
            Weapon = WeaponCatalog.Pistol;
            WeaponLevel = pistolProgress.Level;
        }

        public void SetCharacter(GunArmyCharacter character)
        {
            this.character = character;
            facing = GunArmyFacing.Front;
            if (bodyRenderer != null)
            {
                GunArmyVisuals.ApplyArtwork(bodyRenderer.gameObject, GunArmyArt.GetHero(character), 1.28f, Color.white);
                bodyBaseColor = Color.white;
            }
        }

        public void Respawn(Vector2 position, float invulnerabilitySeconds)
        {
            transform.position = position;
            Health = MaxHealth;
            JoystickInput = Vector2.zero;
            joystickFingerId = -1;
            if (bodyRenderer != null)
            {
                bodyRenderer.color = bodyBaseColor;
            }
        }

        public void BeginRespawn()
        {
            JoystickInput = Vector2.zero;
            joystickFingerId = -1;
        }

        private void Update()
        {
            if (GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused)
            {
                return;
            }

            if (GunArmyGame.Instance.IsBattleInputBlocked)
            {
                joystickFingerId = -1;
                JoystickInput = Vector2.zero;
                return;
            }
            Move();
        }

        private void Move()
        {
            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            UpdateTouchInput();
            if (JoystickInput.sqrMagnitude > input.sqrMagnitude)
            {
                input = JoystickInput;
            }

            input = Vector2.ClampMagnitude(input, 1f);
            UpdateFacing(input);
            var next = (Vector2)transform.position + input * (MoveSpeed * CurrentSpeedMultiplier * Time.deltaTime);
            next.x = Mathf.Clamp(next.x, -GunArmyGame.WorldHalfWidth, GunArmyGame.WorldHalfWidth);
            next.y = Mathf.Clamp(next.y, -GunArmyGame.WorldHalfHeight,
                GunArmyGame.GetEnemyMaximumY());
            transform.position = next;
        }

        private void UpdateFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.01f || bodyRenderer == null)
            {
                return;
            }

            var nextFacing = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? direction.x >= 0f ? GunArmyFacing.Right : GunArmyFacing.Left
                : direction.y >= 0f ? GunArmyFacing.Back : GunArmyFacing.Front;
            if (nextFacing == facing)
            {
                return;
            }
            facing = nextFacing;
            bodyRenderer.sprite = GunArmyArt.GetHero(character, facing);
            bodyRenderer.flipX = false;
        }

        private void UpdateTouchInput()
        {
            if (Input.touchCount <= 0)
            {
                joystickFingerId = -1;
                JoystickInput = Vector2.zero;
                return;
            }

            Touch? joystickTouch = null;
            for (var index = 0; index < Input.touchCount; index++)
            {
                var touch = Input.GetTouch(index);
                if (touch.fingerId == joystickFingerId)
                {
                    joystickTouch = touch;
                    break;
                }

                var joystickRadius = GetJoystickRadius() * 1.65f;
                if (joystickFingerId < 0 && touch.phase == TouchPhase.Began &&
                    (touch.position - GetJoystickCenter()).sqrMagnitude <= joystickRadius * joystickRadius)
                {
                    joystickFingerId = touch.fingerId;
                    joystickTouch = touch;
                    break;
                }
            }

            if (!joystickTouch.HasValue || joystickTouch.Value.phase == TouchPhase.Ended ||
                joystickTouch.Value.phase == TouchPhase.Canceled)
            {
                joystickFingerId = -1;
                JoystickInput = Vector2.zero;
                return;
            }

            JoystickInput = Vector2.ClampMagnitude(
                (joystickTouch.Value.position - GetJoystickCenter()) / GetJoystickRadius(),
                1f);
        }

        public static Vector2 GetJoystickCenter()
        {
            var safeArea = Screen.safeArea;
            return new Vector2(
                safeArea.x + safeArea.width * 0.5f,
                safeArea.y + safeArea.height * 0.18f);
        }

        public static float GetJoystickRadius()
        {
            return Mathf.Clamp(Mathf.Min(Screen.safeArea.width, Screen.safeArea.height) * 0.11f, 58f, 115f);
        }

        private void AimAndShoot()
        {
            var target = GunArmyEnemy.FindNearest(transform.position);
            if (target == null)
            {
                return;
            }

            var direction = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
            if (direction.sqrMagnitude > 0.001f)
            {
                var nextFacing = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                    ? direction.x >= 0f ? GunArmyFacing.Right : GunArmyFacing.Left
                    : direction.y >= 0f ? GunArmyFacing.Back : GunArmyFacing.Front;
                if (nextFacing != facing)
                {
                    facing = nextFacing;
                    bodyRenderer.sprite = GunArmyArt.GetHero(character, facing);
                }
                bodyRenderer.flipX = false;
                gunVisual.right = direction;
                gunVisual.localPosition = direction * 0.5f;
            }

            if (progressionData == null)
            {
                return;
            }

            var fired = false;
            for (var weaponIndex = 0; weaponIndex < WeaponCatalog.All.Length; weaponIndex++)
            {
                var weapon = WeaponCatalog.All[weaponIndex];
                var progress = GunArmyProgression.FindOrCreate(progressionData.WeaponCollection, weapon.Type);
                if (!progress.Unlocked)
                {
                    continue;
                }

                fireTimers[weaponIndex] -= Time.deltaTime;
                if (fireTimers[weaponIndex] > 0f)
                {
                    continue;
                }

                fireTimers[weaponIndex] = weapon.FireInterval;
                FireWeapon(weapon, progress, direction);
                fired = true;
            }
            if (fired)
            {
                GunArmyGame.Instance.Feedback.PlayWeaponShot(Weapon, 0.58f);
            }
        }

        private void FireWeapon(WeaponData weapon, WeaponProgressData progress, Vector2 direction)
        {
            var levelMultiplier = GunArmyProgression.DamageFactor(progress.Level, progress.Quality);
            var projectileCount = weapon.ProjectileCount;
            var startAngle = projectileCount > 1 ? -weapon.SpreadAngle * 0.5f : 0f;
            var angleStep = projectileCount > 1
                ? weapon.SpreadAngle / (projectileCount - 1)
                : 0f;

            for (var index = 0; index < projectileCount; index++)
            {
                var shotDirection = Quaternion.Euler(0f, 0f, startAngle + angleStep * index) * direction;
                GunArmyBullet.Spawn(
                    (Vector2)transform.position + (Vector2)shotDirection * 0.62f,
                    shotDirection,
                    weapon,
                    levelMultiplier,
                    progress.Quality);
            }
        }

        public void Equip(WeaponData weapon, WeaponQuality quality = WeaponQuality.Normal)
        {
            var progress = GunArmyProgression.FindOrCreate(progressionData.WeaponCollection, weapon.Type);
            GunArmyProgression.Acquire(progressionData, progress, quality);
            Weapon = weapon;
            WeaponLevel = progress.Level;
            fireTimers[(int)weapon.Type] = 0f;
            ApplyWeaponArtwork();
        }

        private void ApplyWeaponArtwork()
        {
            if (!GunArmyVisuals.ApplyArtwork(gunVisual.gameObject, GunArmyArt.GetWeapon(Weapon.Type), 0.78f, Color.white))
            {
                GunArmyVisuals.SetColor(gunVisual.gameObject, Weapon.Color);
            }
            if (progressionData != null)
                GunArmyQualityFx.Bind(gunVisual.GetComponent<SpriteRenderer>(), Weapon.Type,
                    GunArmyProgression.FindOrCreate(progressionData.WeaponCollection, Weapon.Type).Quality);
        }

        public void TakeDamage(float damage)
        {
            // 当前玩法中角色仅用于自由移动和视觉表现，不参与受击判定。
        }
    }

    public enum EnemyType
    {
        Grunt,
        Runner,
        Tank,
        Shooter,
        Splitter,
        Elite,
        Boss,
        ZombieG1
    }

    public sealed class GunArmyEnemy : MonoBehaviour
    {
        public static readonly List<GunArmyEnemy> Active = new List<GunArmyEnemy>();
        public const float GlobalMoveSpeedMultiplier = 0.6f;

        public EnemyType Type { get; private set; }
        public bool IsElite => Type == EnemyType.Elite || BalanceClass == GunArmyEnemyBalanceClass.Assault;
        public bool IsBoss => Type == EnemyType.Boss;
        public double MaxHealth { get; private set; }
        public double Health { get; private set; }
        public float HitRadius { get; private set; }
        public float MoveSpeed => moveSpeed;
        public GunArmyEnemyBalanceClass BalanceClass { get; private set; }
        public long CoinReward { get; private set; }
        public GunArmyEnemyTheme Theme { get; private set; }

        private float moveSpeed;

        private bool followsScheduledRoute;
        private float spawnBottomOffset;
        private float distanceTravelled;
        private float flashTimer;
        private const float HitFlashDuration = .12f;
        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
        private static Material hitFlashMaterial;
        private MaterialPropertyBlock hitFlashProperties;
        private Color baseColor;
        private Color renderColor;
        private SpriteRenderer bodyRenderer;
        private GunArmyVisualPulse visualPulse;
        private GameObject healthBarRoot;
        private Transform healthBarFill;
        private float healthBarWidth;
        private float healthBarDisplayTimer;
        private int spiritKind;
        public int SpiritKind => spiritKind;
        private int movementFrame;
        private float movementFrameTimer;
        private bool isDying;
        internal bool DefeatCredited;
        public static GunArmyEnemy Spawn(
            Vector2 position,
            EnemyType type,
            float difficultyMultiplier = 1f,
            double maximumHealthOverride = -1d,
            GunArmyEnemyBalanceClass balanceClass = GunArmyEnemyBalanceClass.Normal,
            long coinReward = -1,
            GunArmyEnemyTheme? themeOverride = null,
            int variantSeed = int.MinValue, int spirit = -1)
        {
            GetArchetype(type, out var displayName, out var size, out var color,
                out var baseHealth, out var baseSpeed);
            // Resolve the wave once, including for a reused pool entry.
            int level = GunArmyGame.Instance != null ? GunArmyGame.Instance.CurrentWave : 1;
            if (type == EnemyType.Boss)
            {
                size = .72f * GunArmyLevelDesign.BossScale(level);
                baseSpeed = GunArmyLevelDesign.GruntSpeed * GunArmyLevelDesign.BossSpeedRatio(level);
            }
            var displaySize = size * 1.5f;
            var enemyObject = GunArmyPool.SpawnBlock(
                "Enemy_" + type,
                displayName,
                position,
                new Vector2(displaySize, displaySize),
                color,
                5,
                GunArmyGame.Instance.transform);
            var enemy = enemyObject.GetComponent<GunArmyEnemy>();
            if (enemy == null)
            {
                enemy = enemyObject.AddComponent<GunArmyEnemy>();
            }

            enemy.Type = type;
            enemy.BalanceClass = balanceClass;
            var game = GunArmyGame.Instance;
            enemy.Theme = themeOverride ?? (game != null
                ? GunArmyArt.GetEnemyTheme(game.CurrentWave)
                : GunArmyEnemyTheme.Skeleton);
            enemy.CoinReward = coinReward >= 0
                ? coinReward
                : type == EnemyType.Boss ? 40 : type == EnemyType.Elite ? 15 : type == EnemyType.Tank ? 7 : 4;
            enemy.MaxHealth = maximumHealthOverride > 0f
                ? maximumHealthOverride
                : baseHealth * difficultyMultiplier;
            enemy.Health = enemy.MaxHealth;
            enemy.ResetMovement(level, baseSpeed, difficultyMultiplier);
            enemy.HitRadius = displaySize * 0.52f;
            enemyObject.transform.position = GunArmyGame.ClampEnemyToRoad(position, enemy.HitRadius);
            enemy.flashTimer = 0f;
            enemy.baseColor = color;
            enemy.isDying = false;
            enemy.DefeatCredited = false;
            enemy.bodyRenderer = enemyObject.GetComponent<SpriteRenderer>();
            enemy.spiritKind = spirit >= 0 ? spirit : GunArmyLevelDesign.MainKind(Mathf.Max(1, level));
            enemy.movementFrame = 0;
            enemy.movementFrameTimer = GunArmyArtifactArt.EnemyFrameDuration(enemy.spiritKind, enemy.movementFrame);
            enemyObject.name = enemy.IsBoss ? GunArmyLevelDesign.BossTitle(enemy.spiritKind) : GunArmyArtifactArt.EnemyNames[enemy.spiritKind];
            enemy.bodyRenderer.flipX = false;
            enemy.bodyRenderer.flipY = false;
            enemy.bodyRenderer.enabled = true;
            enemy.renderColor = Color.white;
            GunArmyVisuals.ApplyArtwork(enemyObject,
                GunArmyArtifactArt.EnemyFrame(enemy.spiritKind, enemy.movementFrame), displaySize * 1.25f, Color.white);
            enemy.ConfigureHitFlash();
            enemy.ConfigureHealthBar(displaySize);
            enemy.visualPulse = enemyObject.GetComponent<GunArmyVisualPulse>();
            if (enemy.visualPulse == null)
            {
                enemy.visualPulse = enemyObject.AddComponent<GunArmyVisualPulse>();
            }
            enemy.visualPulse.Configure(0f, 5f);
            GunArmyVisuals.EnsureShadow(enemyObject.transform, displaySize * 0.88f, displaySize * 0.3f, -displaySize * 0.43f, 4);
            Active.Add(enemy);
            return enemy;
        }

        private void ResetMovement(int level, float baseSpeed, float difficultyMultiplier)
        {
            float speed = BalanceClass == GunArmyEnemyBalanceClass.Weight
                ? GunArmyLevelDesign.GruntSpeed * GunArmyLevelDesign.HeavySpeedScale
                : BalanceClass == GunArmyEnemyBalanceClass.Assault
                    ? baseSpeed * GunArmyLevelDesign.AssaultSpeedScale
                    : baseSpeed * Mathf.Lerp(1f, 1.18f, difficultyMultiplier - 1f);
            float waveScale = BalanceClass == GunArmyEnemyBalanceClass.Mechanism
                ? 1f : GunArmyLevelDesign.WaveSpeedScale(level);
            moveSpeed = speed * GlobalMoveSpeedMultiplier * waveScale;
            followsScheduledRoute = false;
            distanceTravelled = 0f;
            spawnBottomOffset = 0f;
        }

        internal void AlignAboveViewport(Camera camera, float lag = 0f)
        {
            // Spawn and pool reuse have already set the current sprite, scale and shadow.
            var shadow = transform.Find("Ground Shadow").GetComponent<SpriteRenderer>();
            float bottom = Mathf.Min(bodyRenderer.bounds.min.y, shadow.bounds.min.y);
            var top = camera.ViewportToWorldPoint(new Vector3(.5f, 1f, transform.position.z - camera.transform.position.z));
            float pixelHeight = 2f * camera.orthographicSize / camera.pixelHeight;
            spawnBottomOffset = transform.position.y - bottom;
            transform.position += Vector3.up * (top.y + pixelHeight - bottom);
            distanceTravelled = -lag;
            transform.position += Vector3.up * lag;
            followsScheduledRoute = true;
        }

        private void ConfigureHealthBar(float size)
        {
            if (healthBarRoot == null)
            {
                healthBarRoot = new GameObject("Enemy Health Bar");
                healthBarRoot.transform.SetParent(transform, false);
                var backgroundObject = GunArmyVisuals.CreateBlock("Enemy Health Background", transform.position,
                    Vector2.one, new Color(0.035f, 0.04f, 0.055f, 0.92f), 9, healthBarRoot.transform);
                backgroundObject.transform.localPosition = Vector3.zero;
                var fill = GunArmyVisuals.CreateBlock("Enemy Health Fill", transform.position,
                    Vector2.one, Color.white, 10, healthBarRoot.transform);
                fill.transform.localPosition = Vector3.zero;
                healthBarFill = fill.transform;
            }

            var scale = transform.lossyScale;
            var safeX = Mathf.Max(0.001f, Mathf.Abs(scale.x));
            var safeY = Mathf.Max(0.001f, Mathf.Abs(scale.y));
            healthBarWidth = Mathf.Max(0.72f, size * 1.08f);
            healthBarRoot.transform.localPosition = new Vector3(0f, size * 1.02f / safeY, 0f);
            healthBarRoot.transform.localScale = new Vector3(1f / safeX, 1f / safeY, 1f);
            var backgroundTransform = healthBarRoot.transform.Find("Enemy Health Background");
            backgroundTransform.localScale = new Vector3(healthBarWidth + 0.08f, 0.16f, 1f);
            healthBarDisplayTimer = 0f;
            healthBarRoot.SetActive(false);
            UpdateHealthBarVisual();
        }

        private void UpdateHealthBarVisual()
        {
            if (healthBarRoot == null || healthBarFill == null)
            {
                return;
            }

            var ratio = MaxHealth <= 0f ? 0f : Mathf.Clamp01((float)(Health / MaxHealth));
            var fillWidth = healthBarWidth * ratio;
            healthBarFill.localScale = new Vector3(fillWidth, 0.09f, 1f);
            healthBarFill.localPosition = new Vector3((fillWidth - healthBarWidth) * 0.5f, 0f, 0f);
            healthBarFill.GetComponent<SpriteRenderer>().color =
                Color.Lerp(new Color(1f, 0.2f, 0.12f), new Color(0.2f, 0.92f, 0.42f), ratio);
        }

        internal static void GetArchetype(
            EnemyType type,
            out string displayName,
            out float size,
            out Color color,
            out float health,
            out float speed)
        {
            displayName = type.ToString();
            switch (type)
            {
                case EnemyType.Runner:
                    size = 0.54f; color = new Color(1f, 0.55f, 0.12f); health = 22f; speed = 3.25f; break;
                case EnemyType.Tank:
                    size = 1.02f; color = new Color(0.3f, 0.48f, 0.58f); health = 108f; speed = 1.05f; break;
                case EnemyType.Shooter:
                    size = 0.7f; color = new Color(0.25f, 0.9f, 0.42f); health = 46f; speed = 1.45f; break;
                case EnemyType.Splitter:
                    size = 0.82f; color = new Color(1f, 0.28f, 0.62f); health = 58f; speed = 1.68f; break;
                case EnemyType.ZombieG1:
                    displayName = "Zombie G1"; size = 0.72f; color = Color.white; health = 36f; speed = 2.05f; break;
                case EnemyType.Elite:
                    size = 1.15f; color = new Color(0.75f, 0.2f, 1f); health = 145f; speed = 1.55f; break;
                case EnemyType.Boss:
                    displayName = "Boss"; size = 1.8f; color = new Color(0.75f, 0.06f, 0.12f); health = 1650f; speed = 1.28f; break;
                default:
                    displayName = "Grunt"; size = 0.72f; color = new Color(1f, 0.25f, 0.22f); health = 36f; speed = GunArmyLevelDesign.GruntSpeed; break;
            }
        }

        private void Update()
        {
            if (isDying || GunArmyGame.Instance == null || GunArmyGame.Instance.IsPaused)
            {
                return;
            }

            movementFrameTimer -= Time.deltaTime;
            while (movementFrameTimer <= 0f)
            {
                movementFrame = (movementFrame + 1) % 6;
                movementFrameTimer += GunArmyArtifactArt.EnemyFrameDuration(spiritKind, movementFrame);
                bodyRenderer.sprite = GunArmyArtifactArt.EnemyFrame(spiritKind, movementFrame);
            }
            UpdateHitFeedback(Time.deltaTime);
            if (healthBarDisplayTimer > 0f)
            {
                healthBarDisplayTimer -= Time.deltaTime;
                if (healthBarDisplayTimer <= 0f && healthBarRoot != null)
                {
                    healthBarRoot.SetActive(false);
                }
            }
            var game = GunArmyGame.Instance;
            if (MoveStraightDown(Time.deltaTime))
            {
                game.OnEnemyReachedBase(this);
                return;
            }
        }

        private bool MoveStraightDown(float deltaTime)
        {
            if (followsScheduledRoute)
            {
                var camera = Camera.main;
                if (!GunArmyGame.TryGetVisibleAttackArea(camera, Screen.safeArea, out var area)) return false;
                return AdvanceScheduledRoute(camera, area, deltaTime);
            }
            var game = GunArmyGame.Instance;
            var minimumY = game != null
                ? game.DefenseWallY + HitRadius
                : -GunArmyGame.WorldHalfHeight;
            var next = transform.position;
            var requestedY = next.y - moveSpeed * Mathf.Max(0f, deltaTime);
            var reachedWall = requestedY <= minimumY;
            // Keep the spawn lane X and stop at the wall even after a long frame.
            next.y = Mathf.Max(requestedY, minimumY);
            transform.position = next;
            return reachedWall;
        }

        // One reference journey per enemy. Interpolate the full visible route so
        // aspect ratio changes speed uniformly, including inside the attack area.
        private bool AdvanceScheduledRoute(Camera camera, Rect area, float deltaTime)
        {
            const float referenceHeight = 2f * GunArmyGame.ArenaHalfHeight;
            float referenceDistance = referenceHeight * (1f - GunArmyGame.DefenseWallViewportY)
                + referenceHeight / 1280f + spawnBottomOffset - HitRadius;
            float dt = Mathf.Max(0f, deltaTime);

            var next = transform.position;
            float top = camera.ViewportToWorldPoint(new Vector3(.5f, 1f,
                next.z - camera.transform.position.z)).y;
            float spawnY = top + spawnBottomOffset + 2f * camera.orthographicSize / camera.pixelHeight;
            float wallY = area.yMin + HitRadius;
            // The evil spirit keeps its combat speed from spawn. Other bosses
            // retain the timed approach through the non-targetable lane.
            const int evilSpiritKind = 9;
            if (IsBoss && spiritKind != evilSpiritKind)
            {
                float entry = referenceDistance * Mathf.InverseLerp(spawnY, wallY, area.yMax - HitRadius);
                if (distanceTravelled < entry)
                {
                    float speed = Mathf.Max(moveSpeed, entry / 1.6f);
                    float approach = Mathf.Min(dt, (entry - distanceTravelled) / speed);
                    distanceTravelled += speed * approach;
                    dt -= approach;
                }
            }
            distanceTravelled += moveSpeed * dt;
            next.y = Mathf.LerpUnclamped(spawnY, wallY, distanceTravelled / referenceDistance);
            transform.position = next;
            return distanceTravelled >= referenceDistance;
        }

        private void UpdateHitFeedback(float deltaTime)
        {
            if (flashTimer <= 0f)
            {
                return;
            }

            flashTimer = Mathf.Max(0f, flashTimer - deltaTime);
            SetHitFlash(flashTimer > 0f);
        }

        private void ConfigureHitFlash()
        {
            if (hitFlashMaterial == null)
            {
                var shader = Resources.Load<Shader>("GunArmyArt/EnemyHitFlash");
                if (shader != null && shader.isSupported)
                    hitFlashMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (hitFlashMaterial != null) bodyRenderer.sharedMaterial = hitFlashMaterial;
            SetHitFlash(false);
        }

        private void SetHitFlash(bool active)
        {
            if (bodyRenderer == null) return;
            if (hitFlashMaterial != null && bodyRenderer.sharedMaterial == hitFlashMaterial)
            {
                if (hitFlashProperties == null) hitFlashProperties = new MaterialPropertyBlock();
                bodyRenderer.GetPropertyBlock(hitFlashProperties);
                hitFlashProperties.SetFloat(HitFlashId, active ? .85f : 0f);
                bodyRenderer.SetPropertyBlock(hitFlashProperties);
                bodyRenderer.color = renderColor;
            }
            else
            {
                bodyRenderer.color = active ? new Color(1f, .15f, .15f) : renderColor;
            }
        }

        public void TakeDamage(float damage, Vector2 hitDirection)
        {
            if (isDying || !GunArmyGame.TryGetVisibleAttackArea(out var attackArea) ||
                !IsAttackableWithin(attackArea))
            {
                return;
            }

            if (!(damage > 0f)) return;
            if (float.IsInfinity(damage)) damage = float.MaxValue;
            Health = System.Math.Max(0d, Health - damage);
            if (healthBarRoot != null)
            {
                healthBarDisplayTimer = 1.5f;
                healthBarRoot.SetActive(!IsBoss);
                UpdateHealthBarVisual();
            }
            flashTimer = HitFlashDuration;
            SetHitFlash(true);
            GunArmyDamageText.Spawn(transform.position, damage, damage >= 40f);
            GunArmyGame.Instance.Feedback.Play(GunArmySound.Hit, 0.28f);

            if (Health <= 0f)
            {
                isDying = true;
                Health = 0f;
                Active.Remove(this);
                if (healthBarRoot != null)
                {
                    healthBarRoot.SetActive(false);
                }
                GunArmyDeathEcho.Spawn(bodyRenderer);
                GunArmyGame.Instance.OnEnemyDefeated(this);

                GunArmyGame.Instance.ShakeCamera(0.09f, 0.08f);
                GunArmyPool.Despawn(gameObject);
            }
        }

        private void OnDisable()
        {
            flashTimer = 0f;
            SetHitFlash(false);
            Active.Remove(this);
        }

        public bool IsAttackableWithin(Rect area)
        {
            if (isDying || Health <= 0f || !isActiveAndEnabled) return false;
            var point = (Vector2)transform.position;
            var radius = Mathf.Max(0f, HitRadius);
            // Leave a body-radius clearance at the top and sides so targets are visible,
            // while the defense-wall contact logic remains responsible for the lower edge.
            return point.x - radius >= area.xMin && point.x + radius <= area.xMax &&
                point.y >= area.yMin && point.y + radius <= area.yMax;
        }

        public static GunArmyEnemy FindNearest(Vector2 point)
        {
            if (!GunArmyGame.TryGetVisibleAttackArea(out var attackArea)) return null;
            GunArmyEnemy nearest = null;
            var nearestDistance = float.MaxValue;
            for (var index = Active.Count - 1; index >= 0; index--)
            {
                var enemy = Active[index];
                if (enemy == null)
                {
                    Active.RemoveAt(index);
                    continue;
                }

                if (!enemy.IsAttackableWithin(attackArea)) continue;
                var sqrDistance = ((Vector2)enemy.transform.position - point).sqrMagnitude;
                if (sqrDistance < nearestDistance)
                {
                    nearestDistance = sqrDistance;
                    nearest = enemy;
                }
            }

            return nearest;
        }

        public static GunArmyEnemy FindClosestToBase(Vector2 basePosition)
        {
            if (!GunArmyGame.TryGetVisibleAttackArea(out var attackArea)) return null;
            GunArmyEnemy closest = null;
            var closestBaseDistance = float.MaxValue;
            for (var index = Active.Count - 1; index >= 0; index--)
            {
                var enemy = Active[index];
                if (enemy == null)
                {
                    Active.RemoveAt(index);
                    continue;
                }

                if (!enemy.IsAttackableWithin(attackArea)) continue;
                var baseDistance = ((Vector2)enemy.transform.position - basePosition).sqrMagnitude;
                if (baseDistance < closestBaseDistance)
                {
                    closestBaseDistance = baseDistance;
                    closest = enemy;
                }
            }

            return closest;
        }
    }

    public sealed class GunArmyBullet : MonoBehaviour
    {
        public static readonly List<GunArmyBullet> Active = new List<GunArmyBullet>();

        private readonly HashSet<GunArmyEnemy> hitEnemyIds = new HashSet<GunArmyEnemy>();
        private Vector2 direction;
        private float speed;
        private float damage;
        private float life;
        private bool piercing;
        private bool enteredAttackArea;

        public Vector2 Velocity => direction * speed;
        public WeaponType WeaponType { get; private set; }

        public static void Spawn(Vector2 position, Vector2 direction, WeaponData weapon, float damageMultiplier,
            WeaponQuality quality)
        {
            var bulletObject = GunArmyPool.SpawnBlock(
                "PlayerBullet",
                "Bullet",
                position,
                new Vector2(0.22f, 0.12f),
                GunArmyProgression.QualityColor(quality),
                8,
                GunArmyGame.Instance.transform);
            if (GunArmyVisuals.ApplyArtwork(bulletObject, GunArmyArt.BulletArtwork(weapon.Type),
                GunArmyArt.BulletArtworkSize(weapon.Type), Color.white))
                bulletObject.transform.up = direction;
            else
                bulletObject.transform.right = direction;
            var bullet = bulletObject.GetComponent<GunArmyBullet>();
            if (bullet == null)
            {
                bullet = bulletObject.AddComponent<GunArmyBullet>();
            }
            bullet.direction = direction.normalized;
            bullet.speed = weapon.ProjectileSpeed * GunArmyGame.ProjectileSpeedMultiplier;
            bullet.damage = weapon.Damage * damageMultiplier;
            bullet.life = 2.2f;
            bullet.piercing = weapon.Trait == WeaponTrait.Piercing;
            bullet.enteredAttackArea = false;
            bullet.WeaponType = weapon.Type;
            bullet.hitEnemyIds.Clear();
            if (!Active.Contains(bullet)) Active.Add(bullet);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void Update()
        {
            var game = GunArmyGame.Instance;
            if (game == null || game.IsPaused) return;
            transform.position += (Vector3)(direction * (speed * Time.deltaTime));
            life -= Time.deltaTime;

            if (!GunArmyGame.TryGetVisibleAttackArea(out var attackArea))
            {
                GunArmyPool.Despawn(gameObject);
                return;
            }
            var point = (Vector2)transform.position;
            if (attackArea.Contains(point)) enteredAttackArea = true;
            else
            {
                // Weapons sit below the wall: allow initial travel through the visible
                // launch corridor, but never allow a projectile to leave and re-enter combat.
                var safeBottom = attackArea.yMin - attackArea.width * GunArmyGame.DefenseWallHeightPerWidth;
                if (enteredAttackArea || point.x < attackArea.xMin || point.x >= attackArea.xMax ||
                    point.y >= attackArea.yMax || point.y < safeBottom)
                {
                    GunArmyPool.Despawn(gameObject);
                    return;
                }
            }

            for (var index = GunArmyEnemy.Active.Count - 1; index >= 0; index--)
            {
                var enemy = GunArmyEnemy.Active[index];
                if (enemy == null || !enemy.IsAttackableWithin(attackArea))
                {
                    continue;
                }

                var enemyId = enemy;
                if (hitEnemyIds.Contains(enemyId))
                {
                    continue;
                }

                var hitDistance = enemy.HitRadius + 0.13f;
                if (((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude <= hitDistance * hitDistance)
                {
                    hitEnemyIds.Add(enemyId);
                    enemy.TakeDamage(damage, direction);
                    GunArmyGame.Instance.Feedback.PlayWeaponHit(WeaponType);
                    // Defeating the last boss can remove the whole escort rank.
                    if (!piercing || GunArmyEnemy.Active.Count == 0)
                    {
                        GunArmyPool.Despawn(gameObject);
                        return;
                    }
                }
            }

            if (life <= 0f)
            {
                GunArmyPool.Despawn(gameObject);
            }
        }
    }
}

