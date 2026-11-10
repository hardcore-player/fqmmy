using UnityEngine;

namespace GunArmy
{
    public sealed class GunArmyRemotePlayerAvatar : MonoBehaviour
    {
        private SpriteRenderer bodyRenderer;
        private TextMesh nameLabel;
        private Vector2 targetPosition;
        private int character = -1;
        private int facing = -1;

        public string PlayerId { get; private set; }

        public static GunArmyRemotePlayerAvatar Create(GunArmyNetworkPlayer player, Transform parent)
        {
            var root = new GameObject($"Remote Player {player.playerId}");
            root.transform.SetParent(parent);
            var body = GunArmyVisuals.CreateBlock("Remote Player Body", Vector3.zero,
                new Vector2(0.72f, 0.72f), Color.white, 9, root.transform);
            body.transform.localPosition = Vector3.zero;
            GunArmyVisuals.EnsureShadow(root.transform, 0.76f, 0.26f, -0.38f, 7);

            var labelObject = new GameObject("Remote Player Name");
            labelObject.transform.SetParent(root.transform);
            labelObject.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            var label = labelObject.AddComponent<TextMesh>();
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 42;
            label.characterSize = 0.045f;
            label.color = new Color(0.55f, 0.9f, 1f);
            var cjkFont = Resources.Load<Font>("GunArmyCjkSubset");
            if (cjkFont != null)
            {
                label.font = cjkFont;
                labelObject.GetComponent<MeshRenderer>().sharedMaterial = cjkFont.material;
            }
            labelObject.GetComponent<MeshRenderer>().sortingOrder = 10;

            var avatar = root.AddComponent<GunArmyRemotePlayerAvatar>();
            avatar.PlayerId = player.playerId;
            avatar.bodyRenderer = body.GetComponent<SpriteRenderer>();
            avatar.nameLabel = label;
            avatar.targetPosition = new Vector2(player.x, player.y);
            root.transform.position = avatar.targetPosition;
            avatar.ApplySnapshot(player);
            return avatar;
        }

        public void ApplySnapshot(GunArmyNetworkPlayer player)
        {
            targetPosition = new Vector2(player.x, player.y);
            if (nameLabel != null) nameLabel.text = player.displayName;
            var nextCharacter = Mathf.Clamp(player.character, 0, 1);
            var nextFacing = Mathf.Clamp(player.facing, 0, 3);
            if (bodyRenderer != null && (nextCharacter != character || nextFacing != facing))
            {
                character = nextCharacter;
                facing = nextFacing;
                GunArmyVisuals.ApplyArtwork(bodyRenderer.gameObject,
                    GunArmyArt.GetHero((GunArmyCharacter)character, (GunArmyFacing)facing), 1.28f, Color.white);
            }
        }

        private void Update()
        {
            var amount = 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime);
            transform.position = Vector2.Lerp(transform.position, targetPosition, amount);
        }
    }

    public sealed class GunArmyVisitorBaseData
    {
        public string PlayerId;
        public string PlayerName;
        public int Wave;
        public float TotalDps;
        public GunArmyCharacter Character;
        public Vector2 Position;
        public int BaseIndex;
        public int DisplayTurretCount;
    }

    public sealed class GunArmyVisitorBase : MonoBehaviour
    {
        public GunArmyVisitorBaseData Data { get; private set; }

        public static GunArmyVisitorBase Create(GunArmyVisitorBaseData data, Transform parent, int visualIndex)
        {
            var root = new GameObject($"Visitor Base {visualIndex + 1}");
            root.transform.SetParent(parent);
            root.transform.position = data.Position;

            var baseObject = GunArmyVisuals.CreateBlock("Visitor Base Core", data.Position,
                new Vector2(1.25f, 1.25f), new Color(0.22f, 0.36f, 0.5f), 2, root.transform);
            baseObject.transform.localPosition = Vector3.zero;
            var chest = GunArmyVisuals.CreateBlock("Visitor Base Chest", data.Position,
                new Vector2(0.78f, 0.62f), new Color(0.58f, 0.34f, 0.64f), 4, root.transform);
            chest.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            GunArmyVisuals.ApplyArtwork(chest, GunArmyArt.Chest, 0.95f, new Color(0.68f, 0.72f, 0.78f));
            for (var index = 0; index < GunArmyGame.TurretSlotCount; index++)
            {
                var worldPosition = GunArmyGame.GetTurretSlotPosition(index, data.Position);
                var localPosition = worldPosition - data.Position;
                var marker = GunArmyVisuals.CreateBlock($"Visitor Slot {index + 1}", worldPosition,
                    new Vector2(0.12f, 0.12f), new Color(0.38f, 0.58f, 0.72f, 0.32f), 1, root.transform);
                marker.transform.localPosition = localPosition;
            }

            var turretCount = Mathf.Clamp(data.DisplayTurretCount, 0, GunArmyGame.TurretSlotCount);
            for (var index = 0; index < turretCount; index++)
            {
                var slot = (index * 7 + visualIndex * 3) % GunArmyGame.TurretSlotCount;
                var localPosition = GunArmyGame.GetTurretSlotPosition(slot, data.Position) - data.Position;
                var weapon = WeaponCatalog.All[(index + visualIndex) % WeaponCatalog.All.Length];
                var pedestal = GunArmyVisuals.CreateBlock("Visitor Turret", data.Position + localPosition,
                    new Vector2(0.42f, 0.42f), new Color(0.12f, 0.25f, 0.32f, 0.72f), 3, root.transform);
                pedestal.transform.localPosition = localPosition;
                var mountedWeapon = GunArmyVisuals.CreateBlock("Visitor Mounted Weapon", data.Position + localPosition,
                    new Vector2(0.58f, 0.22f), weapon.Color, 4, pedestal.transform);
                mountedWeapon.transform.localPosition = Vector3.zero;
                GunArmyVisuals.ApplyArtwork(mountedWeapon, GunArmyArt.GetWeapon(weapon.Type), 0.52f,
                    new Color(0.72f, 0.78f, 0.84f, 0.78f));
            }

            var sign = GunArmyVisuals.CreateBlock("Visitor Sign", data.Position + new Vector2(0f, -3.1f),
                new Vector2(2.9f, 0.58f), new Color(0.035f, 0.09f, 0.14f, 0.94f), 4, root.transform);
            sign.transform.localPosition = new Vector3(0f, -3.1f, 0f);
            var label = new GameObject("Visitor Label");
            label.transform.SetParent(sign.transform);
            label.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            var text = label.AddComponent<TextMesh>();
            text.text = $"P{data.BaseIndex + 1}  W{data.Wave}";
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 48;
            text.characterSize = 0.055f;
            text.color = Color.white;
            label.GetComponent<MeshRenderer>().sortingOrder = 5;

            var visitorBase = root.AddComponent<GunArmyVisitorBase>();
            visitorBase.Data = data;
            return visitorBase;
        }
    }
}
