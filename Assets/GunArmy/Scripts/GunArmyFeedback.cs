using System.Collections.Generic;
using UnityEngine;

namespace GunArmy
{
    // Preserve existing event values. Skipped events intentionally have no audio clip.
    public enum GunArmySound
    {
        Shot, Hit, EnemyDown, Coin, Chest, Purchase, BossSkill,
        Win, Lose, Click, WaveStart, BossIncoming, Rebirth, Upgrade
    }

    internal enum GunArmyWeaponShotStyle { Sword, Bell, Electric, Fire }

    public sealed class GunArmyFeedback : MonoBehaviour
    {
        public const float BaseSoundVolume = 0.32f;
        public const float BaseMusicVolume = 0.16f;
        public const float BossMusicVolumeMultiplier = 1f;
        public const float BossWeaponShotVolumeMultiplier = 1f;
        public const float AttackSoundInterval = 0f;
        public const float CoinSoundInterval = 0f;
        public const int MaximumCombatVoices = 16;
        private const string AudioRoot = "GunArmyAudio/";
        private readonly Dictionary<GunArmySound, AudioClip> clips = new Dictionary<GunArmySound, AudioClip>();
        private readonly Dictionary<GunArmyWeaponShotStyle, AudioClip> weaponShotClips =
            new Dictionary<GunArmyWeaponShotStyle, AudioClip>();
        private readonly AudioSource[] combatSources = new AudioSource[MaximumCombatVoices];
        private AudioSource audioSource;
        private AudioSource musicSource;
        private ResourceRequest backgroundMusicRequest;
        private bool backgroundMusicRequested;
        private bool bossMusicActive;

        private GunArmySaveData saveData;
        private float pendingUpgradeDelay = -1f;

        public bool BossMusicActive => bossMusicActive;
        public float WeaponShotMixMultiplier => 1f;

        public void Initialize(GunArmySaveData data)
        {
            saveData = data;
            audioSource = CreateSource(96);
            for (var i = 0; i < combatSources.Length; i++) combatSources[i] = CreateSource(160);
            BuildClips();
            BuildMusic();
            ApplySettings();

        }

        private AudioSource CreateSource(int priority)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = priority;
            source.pitch = 1f;
            return source;
        }

        private void Update()
        {
            if (!backgroundMusicRequested && saveData != null && saveData.MusicEnabled)
            {
                backgroundMusicRequested = true;
                backgroundMusicRequest = Resources.LoadAsync<AudioClip>(AudioRoot + "background_loop");
            }
            if (backgroundMusicRequest != null && backgroundMusicRequest.isDone)
            {
                musicSource.clip = backgroundMusicRequest.asset as AudioClip;
                backgroundMusicRequest = null;
                if (musicSource.clip == null) Debug.LogError("Missing approved audio: " + AudioRoot + "background_loop");
            }

            var delta = Time.unscaledDeltaTime;
            if (pendingUpgradeDelay >= 0f)
            {
                pendingUpgradeDelay -= delta;
                if (pendingUpgradeDelay < 0f) Play(GunArmySound.Upgrade);
            }
            if (saveData != null && saveData.MusicEnabled && musicSource != null &&
                !musicSource.isPlaying && EnsureAudioReady(musicSource.clip)) musicSource.Play();
        }

        private static bool EnsureAudioReady(AudioClip clip)
        {
            if (clip == null) return false;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return clip.loadState == AudioDataLoadState.Loaded;
        }

        public void Play(GunArmySound sound, float volume = 1f)
        {
            if (saveData == null || !saveData.SoundEnabled || audioSource == null ||
                !clips.TryGetValue(sound, out var clip) || !EnsureAudioReady(clip)) return;
            // PlayOneShot preserves previous UI/coin voices when another event arrives.
            audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public void PlayArtifactObtained(bool upgraded)
        {
            Play(GunArmySound.Purchase);
            if (upgraded && saveData != null && saveData.SoundEnabled)
            {
                // Queue the upgrade after the reward, even while a modal pauses combat.
                pendingUpgradeDelay = clips.TryGetValue(GunArmySound.Purchase, out var clip) && clip != null
                    ? clip.length + 0.04f : 0.04f;
            }
        }

        public void PlayWeaponShot(WeaponData weapon, float volume = 1f)
        {
            var style = GetWeaponShotStyle(weapon.Type);
            if (style == GunArmyWeaponShotStyle.Electric) return;
            TryPlayCombat(style, volume);
        }

        public void PlayWeaponHit(WeaponType weapon, float volume = 0.58f)
        {
            if (GetWeaponShotStyle(weapon) != GunArmyWeaponShotStyle.Electric) return;
            TryPlayCombat(GunArmyWeaponShotStyle.Electric, volume);
        }

        private bool TryPlayCombat(GunArmyWeaponShotStyle style, float volume)
        {
            if (saveData == null || !saveData.SoundEnabled ||
                !weaponShotClips.TryGetValue(style, out var clip) || !EnsureAudioReady(clip)) return false;
            return TryPlayCombat(clip, volume);
        }

        private bool TryPlayCombat(AudioClip clip, float volume)
        {
            if (saveData == null || !saveData.SoundEnabled || !EnsureAudioReady(clip)) return false;
            foreach (var source in combatSources)
            {
                // Use a free voice only: a full pool skips this event, never steals a playing voice.
                if (source == null || source.isPlaying) continue;
                source.clip = clip;
                source.volume = BaseSoundVolume * Mathf.Clamp01(saveData.SoundVolume) * Mathf.Clamp01(volume);
                source.Play();
                return true;
            }
            return false;
        }

        internal static GunArmyWeaponShotStyle GetWeaponShotStyle(WeaponType weapon)
        {
            // IDs are persisted and match the current 40 artifact names.
            switch ((int)weapon)
            {
                case 3: case 4: case 11: case 31: case 32:
                    return GunArmyWeaponShotStyle.Bell;
                case 5: case 19: case 20: case 37:
                    return GunArmyWeaponShotStyle.Electric;
                case 7: case 17: case 18: case 21: case 24:
                case 25: case 26: case 29: case 30: case 39:
                    return GunArmyWeaponShotStyle.Fire;
                default:
                    return GunArmyWeaponShotStyle.Sword;
            }
        }

        public void SetBossMusic(bool active)
        {
            // Keep the API while all waves use the approved B loop at unchanged volume.
            bossMusicActive = active;
        }

        public void Vibrate()
        {
            if (saveData != null && saveData.VibrationEnabled)
            {
                GunArmyPlatformService.Current?.VibrateShort();
            }
        }

        public void ApplySettings()
        {
            if (saveData == null) return;
            if (audioSource != null)
            {
                audioSource.mute = !saveData.SoundEnabled;
                audioSource.volume = BaseSoundVolume * Mathf.Clamp01(saveData.SoundVolume);
                if (!saveData.SoundEnabled) audioSource.Stop();
            }
            foreach (var source in combatSources)
            {
                if (source == null) continue;
                source.mute = !saveData.SoundEnabled;
                source.volume = BaseSoundVolume * Mathf.Clamp01(saveData.SoundVolume) * 0.58f;
                if (!saveData.SoundEnabled) source.Stop();
            }
            if (!saveData.SoundEnabled) pendingUpgradeDelay = -1f;
            if (musicSource == null) return;
            musicSource.volume = BaseMusicVolume * Mathf.Clamp01(saveData.MusicVolume);
            if (saveData.MusicEnabled)
            {
                if (!musicSource.isPlaying && EnsureAudioReady(musicSource.clip)) musicSource.Play();
            }
            else musicSource.Stop();
        }

        private static AudioClip LoadApprovedClip(string name)
        {
            var clip = Resources.Load<AudioClip>(AudioRoot + name);
            if (clip == null) Debug.LogError("Missing approved audio: " + AudioRoot + name);
            return clip;
        }

        private void BuildClips()
        {
            clips[GunArmySound.Click] = LoadApprovedClip("ui_click");
            clips[GunArmySound.Chest] = clips[GunArmySound.Click];
            clips[GunArmySound.Purchase] = LoadApprovedClip("artifact_reward");
            clips[GunArmySound.Upgrade] = LoadApprovedClip("artifact_upgrade");
            clips[GunArmySound.Coin] = LoadApprovedClip("coin_collect");
            weaponShotClips[GunArmyWeaponShotStyle.Sword] = LoadApprovedClip("artifact_sword");
            weaponShotClips[GunArmyWeaponShotStyle.Bell] = LoadApprovedClip("artifact_bell");
            weaponShotClips[GunArmyWeaponShotStyle.Electric] = LoadApprovedClip("artifact_electric");
            weaponShotClips[GunArmyWeaponShotStyle.Fire] = LoadApprovedClip("artifact_fire");
        }

        private void BuildMusic()
        {
            musicSource = CreateSource(180);
            musicSource.loop = true;
        }
    }
}
