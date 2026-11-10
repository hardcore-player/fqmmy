using System;
using System.Collections;
using System.Collections.Generic;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace GunArmy
{
    public sealed class GunArmySpineEnemyView : MonoBehaviour
    {
        private const string DefaultSkeletonName = "g1_bc_2";
        private const string RuntimeMaterialResource =
            "GunArmyArt/Enemies/Spine/SpineRuntimeBase";
        private const float PixelsPerUnit = 64f;
        private const float DefaultMix = 0.12f;
        private const float FlashDuration = 0.1f;
        private const float DeathFallbackDuration = 1.9f;

        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");
        private static readonly int FillPhaseId = Shader.PropertyToID("_FillPhase");
        private sealed class RuntimeSpineData
        {
            public SkeletonDataAsset SkeletonData;
            public Material Material;
        }

        private static readonly Dictionary<string, RuntimeSpineData> RuntimeData =
            new Dictionary<string, RuntimeSpineData>();
        private static readonly HashSet<string> LoadAttempts = new HashSet<string>();

        private SkeletonAnimation skeletonAnimation;
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock propertyBlock;
        private Material activeMaterial;
        private TrackEntry deathEntry;
        private Action deathCompleted;
        private float flashRemaining;
        private float deathFallbackRemaining;
        private bool dying;

        public bool IsReady => skeletonAnimation != null && skeletonAnimation.valid;
        public bool HasVisibleMesh
        {
            get
            {
                if (!IsReady || meshRenderer == null || !meshRenderer.enabled ||
                    meshRenderer.sharedMaterial == null)
                {
                    return false;
                }
                var meshFilter = skeletonAnimation.GetComponent<MeshFilter>();
                return meshFilter != null && meshFilter.sharedMesh != null &&
                    meshFilter.sharedMesh.vertexCount > 0;
            }
        }
        public static bool IsAvailable => LoadRuntimeData(DefaultSkeletonName) != null;
        public static bool IsAvailableFor(string skeletonName) => LoadRuntimeData(skeletonName) != null;

        public void Deactivate()
        {
            dying = false;
            deathEntry = null;
            deathCompleted = null;
            deathFallbackRemaining = 0f;
            flashRemaining = 0f;
            SetVisualActive(false);
        }

        public bool Configure(float targetWorldHeight, int sortingOrder)
        {
            return Configure(DefaultSkeletonName, targetWorldHeight, sortingOrder);
        }

        public bool Configure(string skeletonName, float targetWorldHeight, int sortingOrder)
        {
            dying = false;
            deathEntry = null;
            deathCompleted = null;
            deathFallbackRemaining = 0f;
            flashRemaining = 0f;

            var runtimeData = LoadRuntimeData(skeletonName);
            if (runtimeData == null || runtimeData.SkeletonData == null)
            {
                SetVisualActive(false);
                return false;
            }
            var dataAsset = runtimeData.SkeletonData;
            activeMaterial = runtimeData.Material;

            if (skeletonAnimation == null)
            {
                var visualObject = new GameObject("Delivered Enemy Spine Visual");
                visualObject.transform.SetParent(transform, false);
                skeletonAnimation = SkeletonAnimation.AddToGameObject(visualObject, dataAsset, true);
                meshRenderer = visualObject.GetComponent<MeshRenderer>();
                propertyBlock = new MaterialPropertyBlock();
            }
            else
            {
                skeletonAnimation.gameObject.SetActive(true);
                skeletonAnimation.skeletonDataAsset = dataAsset;
                skeletonAnimation.Initialize(true, true);
            }

            if (!skeletonAnimation.valid || skeletonAnimation.Skeleton == null)
            {
                SetVisualActive(false);
                return false;
            }

            var skeletonData = dataAsset.GetSkeletonData(true);
            var safeParentScaleY = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
            // SkeletonJson scales bones and attachment vertices, but the exported
            // skeleton bounds remain in source pixels. Convert those bounds with
            // the SkeletonDataAsset scale before fitting the visual in world space.
            var skeletonDataScale = Mathf.Max(0.000001f, Mathf.Abs(dataAsset.scale));
            var dataHeight = Mathf.Max(0.001f, skeletonData.Height * skeletonDataScale);
            var visualScale = targetWorldHeight / (dataHeight * safeParentScaleY);
            var dataCenterY = (skeletonData.Y + skeletonData.Height * 0.5f) * skeletonDataScale;
            skeletonAnimation.transform.localPosition = new Vector3(0f, -dataCenterY * visualScale, -0.01f);
            skeletonAnimation.transform.localRotation = Quaternion.identity;
            skeletonAnimation.transform.localScale = new Vector3(visualScale, visualScale, 1f);
            skeletonAnimation.Skeleton.ScaleX = Mathf.Abs(skeletonAnimation.Skeleton.ScaleX);
            skeletonAnimation.Skeleton.SetToSetupPose();
            skeletonAnimation.AnimationState.ClearTracks();
            var moveAnimation = skeletonAnimation.Skeleton.Data.FindAnimation("walk") != null
                ? "walk"
                : skeletonAnimation.Skeleton.Data.FindAnimation("move") != null
                    ? "move" : "idle";
            skeletonAnimation.AnimationState.SetAnimation(0, moveAnimation, true);
            skeletonAnimation.timeScale = 1f;
            // Runtime-created Spine objects can report valid before their first visible mesh
            // has been generated. Build that frame now so callers never hide the fallback
            // renderer for a skeleton that has no renderable geometry.
            skeletonAnimation.Update(0f);
            skeletonAnimation.LateUpdate();

            meshRenderer = skeletonAnimation.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                meshRenderer.enabled = true;
                meshRenderer.sortingOrder = sortingOrder;
                ApplyFlash(false);
            }
            if (!HasVisibleMesh)
            {
                Debug.LogError($"Enemy Spine {skeletonName} initialized without a visible mesh or material.");
                SetVisualActive(false);
                return false;
            }
            return true;
        }

        public void SetFacing(float horizontalDirection)
        {
            if (!IsReady || Mathf.Abs(horizontalDirection) < 0.01f)
            {
                return;
            }

            var magnitude = Mathf.Max(0.001f, Mathf.Abs(skeletonAnimation.Skeleton.ScaleX));
            skeletonAnimation.Skeleton.ScaleX = horizontalDirection >= 0f ? magnitude : -magnitude;
        }

        public void PlayHurt()
        {
            if (!IsReady || dying)
            {
                return;
            }

            flashRemaining = FlashDuration;
            ApplyFlash(true);
            if (skeletonAnimation.Skeleton.Data.FindAnimation("hurt") != null)
            {
                skeletonAnimation.AnimationState.SetAnimation(0, "hurt", false);
                var moveAnimation = skeletonAnimation.Skeleton.Data.FindAnimation("walk") != null
                    ? "walk" : "idle";
                skeletonAnimation.AnimationState.AddAnimation(0, moveAnimation, true, 0f);
            }
        }

        public void PlayDeath(Action onComplete)
        {
            if (!IsReady)
            {
                onComplete?.Invoke();
                return;
            }

            dying = true;
            flashRemaining = 0f;
            ApplyFlash(false);
            deathCompleted = onComplete;
            deathFallbackRemaining = DeathFallbackDuration;
            skeletonAnimation.AnimationState.ClearTracks();
            if (skeletonAnimation.Skeleton.Data.FindAnimation("death") == null)
            {
                FinishDeath();
                return;
            }
            deathEntry = skeletonAnimation.AnimationState.SetAnimation(0, "death", false);
            if (deathEntry != null)
            {
                deathEntry.Complete += HandleDeathComplete;
            }
        }

        private void Update()
        {
            if (skeletonAnimation != null)
            {
                skeletonAnimation.timeScale = GunArmyGame.Instance != null && GunArmyGame.Instance.IsPaused
                    ? 0f
                    : 1f;
            }

            if (flashRemaining > 0f)
            {
                flashRemaining -= Time.deltaTime;
                if (flashRemaining <= 0f)
                {
                    ApplyFlash(false);
                }
            }

            if (!dying || deathFallbackRemaining <= 0f)
            {
                return;
            }

            deathFallbackRemaining -= Time.deltaTime;
            if (deathFallbackRemaining <= 0f)
            {
                FinishDeath();
            }
        }

        private void HandleDeathComplete(TrackEntry entry)
        {
            if (entry == deathEntry)
            {
                FinishDeath();
            }
        }

        private void FinishDeath()
        {
            if (!dying)
            {
                return;
            }

            dying = false;
            if (deathEntry != null)
            {
                deathEntry.Complete -= HandleDeathComplete;
                deathEntry = null;
            }
            var callback = deathCompleted;
            deathCompleted = null;
            callback?.Invoke();
        }

        private void ApplyFlash(bool enabled)
        {
            if (meshRenderer == null || activeMaterial == null || !activeMaterial.HasProperty(FillPhaseId))
            {
                return;
            }

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }
            meshRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(FillColorId, Color.white);
            propertyBlock.SetFloat(FillPhaseId, enabled ? 1f : 0f);
            meshRenderer.SetPropertyBlock(propertyBlock);
        }

        private void SetVisualActive(bool active)
        {
            if (skeletonAnimation != null)
            {
                skeletonAnimation.gameObject.SetActive(active);
            }
        }

        private void OnDisable()
        {
            dying = false;
            deathCompleted = null;
            deathFallbackRemaining = 0f;
            flashRemaining = 0f;
            if (deathEntry != null)
            {
                deathEntry.Complete -= HandleDeathComplete;
                deathEntry = null;
            }
            ApplyFlash(false);
        }

        private static RuntimeSpineData LoadRuntimeData(string skeletonName)
        {
            if (string.IsNullOrEmpty(skeletonName)) return null;
            if (RuntimeData.TryGetValue(skeletonName, out var cached)) return cached;
            if (!LoadAttempts.Add(skeletonName)) return null;

            const string resourceRoot = "GunArmyArt/Enemies/Spine/";
            var relativePath = skeletonName.Contains("/")
                ? skeletonName
                : "Zombies/" + skeletonName;
            var resourcePath = resourceRoot + relativePath;
            var skeletonJson = Resources.Load<TextAsset>(resourcePath);
            var atlasText = Resources.Load<TextAsset>(resourcePath + ".atlas");
            var texture = Resources.Load<Texture2D>(resourcePath);
            if (skeletonJson == null || atlasText == null || texture == null)
            {
                Debug.LogError($"Enemy Spine resources are incomplete for {skeletonName}. " +
                    "JSON, atlas and PNG must share one Resources directory.");
                LoadAttempts.Remove(skeletonName);
                return null;
            }

            // A Resources material keeps the Spine shader and its base WebGL variant in the
            // player build. Shader.Find alone works in the Editor but can be stripped from a
            // Douyin/WebGL build when no serialized material references the shader.
            var materialTemplate = Resources.Load<Material>(RuntimeMaterialResource);
            if (materialTemplate == null || materialTemplate.shader == null)
            {
                Debug.LogError("The packaged Spine runtime material is missing.");
                LoadAttempts.Remove(skeletonName);
                return null;
            }
            if (materialTemplate.shader.name != "Spine/Skeleton")
            {
                Debug.LogError($"Unexpected Spine runtime shader: {materialTemplate.shader.name}");
                LoadAttempts.Remove(skeletonName);
                return null;
            }

            var atlasAsset = SpineAtlasAsset.CreateRuntimeInstance(
                atlasText, new[] { texture }, materialTemplate, true);
            var material = atlasAsset.PrimaryMaterial;
            if (material != null && material.HasProperty(FillColorId))
            {
                material.SetColor(FillColorId, Color.white);
                material.SetFloat(FillPhaseId, 0f);
            }

            var skeletonData = SkeletonDataAsset.CreateRuntimeInstance(
                skeletonJson,
                atlasAsset,
                false,
                1f / PixelsPerUnit);
            skeletonData.name = skeletonName + " Runtime SkeletonData";
            skeletonData.defaultMix = DefaultMix;
            if (skeletonData.GetSkeletonData(false) != null)
            {
                var runtimeData = new RuntimeSpineData
                {
                    SkeletonData = skeletonData,
                    Material = material
                };
                RuntimeData[skeletonName] = runtimeData;
                return runtimeData;
            }

            Debug.LogWarning($"Enemy Spine data {skeletonName} could not be loaded.");
            LoadAttempts.Remove(skeletonName);
            return null;
        }

        public static IEnumerator PreloadAsync(string skeletonName)
        {
            if (string.IsNullOrEmpty(skeletonName) || RuntimeData.ContainsKey(skeletonName)) yield break;

            const string resourceRoot = "GunArmyArt/Enemies/Spine/";
            var relativePath = skeletonName.Contains("/")
                ? skeletonName
                : "Zombies/" + skeletonName;
            var resourcePath = resourceRoot + relativePath;
            var skeletonRequest = Resources.LoadAsync<TextAsset>(resourcePath);
            var atlasRequest = Resources.LoadAsync<TextAsset>(resourcePath + ".atlas");
            var textureRequest = Resources.LoadAsync<Texture2D>(resourcePath);
            var materialRequest = Resources.LoadAsync<Material>(RuntimeMaterialResource);
            yield return skeletonRequest;
            yield return atlasRequest;
            yield return textureRequest;
            yield return materialRequest;

            // Build the runtime Spine data while still in the controlled warm-up sequence so
            // the first spawned enemy does not pay JSON/atlas construction cost mid-wave.
            LoadRuntimeData(skeletonName);
            yield return null;
        }
    }
}
