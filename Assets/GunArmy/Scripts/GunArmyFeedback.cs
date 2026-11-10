using System.Collections.Generic;
using UnityEngine;

namespace GunArmy
{
    public enum GunArmySound
    {
        Shot,
        Hit,
        EnemyDown,
        Coin,
        Chest,
        Purchase,
        BossSkill,
        Win,
        Lose,
        Click,
        WaveStart,
        BossIncoming,
        Rebirth
    }

    internal enum GunArmyWeaponShotStyle
    {
        Light,
        Heavy,
        Precision,
        Energy
    }

    public sealed class GunArmyFeedback : MonoBehaviour
    {
        public const float BaseSoundVolume = 0.42f;
        public const float BaseMusicVolume = 0.16f;
        public const float BossMusicVolumeMultiplier = 2f;
        public const float BossWeaponShotVolumeMultiplier = 0.5f;
        private const string BackgroundMusicResource = "GunArmyAudio/background_loop";
        private const string BossMusicResource = "GunArmyAudio/boss_battle";
        private const string WeaponShotResource = "GunArmyAudio/weapon_shot";

        private static readonly float[] MusicNotes =
        {
            220f, 261.63f, 329.63f, 261.63f,
            196f, 246.94f, 293.66f, 246.94f,
            174.61f, 220f, 261.63f, 220f,
            196f, 246.94f, 293.66f, 329.63f
        };
        private readonly Dictionary<GunArmySound, AudioClip> clips = new Dictionary<GunArmySound, AudioClip>();
        private readonly Dictionary<GunArmyWeaponShotStyle, AudioClip> weaponShotClips =
            new Dictionary<GunArmyWeaponShotStyle, AudioClip>();
        private AudioSource audioSource;
        private AudioSource musicSource;
        private AudioClip backgroundMusicClip;
        private AudioClip bossMusicClip;
        private bool bossMusicActive;
        private ParticleSystem sharedParticles;
        private GunArmySaveData saveData;
        private float shotSoundCooldown;
        private float hitSoundCooldown;

        public bool BossMusicActive => bossMusicActive;
        public float WeaponShotMixMultiplier => bossMusicActive ? BossWeaponShotVolumeMultiplier : 1f;

        public void Initialize(GunArmySaveData data)
        {
            saveData = data;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.volume = BaseSoundVolume;
            BuildClips();
            BuildMusic();
            ApplySettings();
            BuildParticleSystem();
        }

        private void Update()
        {
            shotSoundCooldown -= Time.unscaledDeltaTime;
            hitSoundCooldown -= Time.unscaledDeltaTime;
        }

        public void Play(GunArmySound sound, float volume = 1f)
        {
            if (saveData == null || !saveData.SoundEnabled || audioSource == null)
            {
                return;
            }

            if (sound == GunArmySound.Shot)
            {
                if (shotSoundCooldown > 0f)
                {
                    return;
                }
                shotSoundCooldown = 0.065f;
            }
            if (sound == GunArmySound.Hit)
            {
                if (hitSoundCooldown > 0f)
                {
                    return;
                }
                hitSoundCooldown = 0.045f;
            }

            if (clips.TryGetValue(sound, out var clip))
            {
                audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
            }
        }

        public void PlayWeaponShot(WeaponData weapon, float volume = 1f)
        {
            if (saveData == null || !saveData.SoundEnabled || audioSource == null || shotSoundCooldown > 0f)
            {
                return;
            }

            shotSoundCooldown = 0.055f;
            var style = GetWeaponShotStyle(weapon);
            if (weaponShotClips.TryGetValue(style, out var clip))
            {
                audioSource.PlayOneShot(clip, Mathf.Clamp01(volume * WeaponShotMixMultiplier));
            }
        }

        public void SetBossMusic(bool active)
        {
            bossMusicActive = active;
            if (musicSource == null)
            {
                return;
            }

            ApplyMusicVolume();

            var nextClip = active && bossMusicClip != null ? bossMusicClip : backgroundMusicClip;
            if (nextClip == null || musicSource.clip == nextClip)
            {
                return;
            }

            musicSource.Stop();
            musicSource.clip = nextClip;
            if (saveData != null && saveData.MusicEnabled)
            {
                musicSource.Play();
            }
        }

        public void Burst(Vector2 position, Color color, int count, float size = 0.14f)
        {
            if (sharedParticles == null)
            {
                return;
            }

            count = Mathf.Max(1, Mathf.CeilToInt(count * GunArmyPerformance.EffectDensity));
            for (var index = 0; index < count; index++)
            {
                var direction = Random.insideUnitCircle.normalized;
                var emitParams = new ParticleSystem.EmitParams
                {
                    position = position,
                    velocity = direction * Random.Range(1.2f, 3.2f),
                    startColor = color,
                    startSize = size * Random.Range(0.7f, 1.35f),
                    startLifetime = Random.Range(0.25f, 0.55f)
                };
                sharedParticles.Emit(emitParams, 1);
            }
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
            if (saveData == null)
            {
                return;
            }

            if (audioSource != null)
            {
                audioSource.mute = !saveData.SoundEnabled;
                audioSource.volume = BaseSoundVolume * Mathf.Clamp01(saveData.SoundVolume);
                if (!saveData.SoundEnabled) audioSource.Stop();
            }

            if (musicSource == null)
            {
                return;
            }

            ApplyMusicVolume();

            if (saveData.MusicEnabled)
            {
                if (!musicSource.isPlaying) musicSource.Play();
            }
            else
            {
                musicSource.Stop();
            }
        }

        private void ApplyMusicVolume()
        {
            if (musicSource == null || saveData == null)
            {
                return;
            }

            var mixMultiplier = bossMusicActive ? BossMusicVolumeMultiplier : 1f;
            musicSource.volume = Mathf.Clamp01(BaseMusicVolume * Mathf.Clamp01(saveData.MusicVolume) * mixMultiplier);
        }

        private void BuildParticleSystem()
        {
            var particleObject = new GameObject("Shared Feedback Particles");
            particleObject.transform.SetParent(transform);
            sharedParticles = particleObject.AddComponent<ParticleSystem>();
            var main = sharedParticles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.4f;
            main.startSpeed = 0f;
            main.startSize = 0.14f;
            main.maxParticles = 800;
            main.gravityModifier = 0.25f;
            main.useUnscaledTime = true;
            var emission = sharedParticles.emission;
            emission.enabled = false;
            var shape = sharedParticles.shape;
            shape.enabled = false;

            var renderer = particleObject.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                renderer.material = new Material(shader);
            }
            renderer.sortingOrder = 18;
        }

        private void BuildClips()
        {
            clips[GunArmySound.Shot] = CreateTone("Shot", 245f, 0.045f, 0.32f, true);
            clips[GunArmySound.Hit] = CreateTone("Hit", 115f, 0.055f, 0.34f, false);
            clips[GunArmySound.EnemyDown] = CreateTone("Enemy Down", 165f, 0.11f, 0.38f, false);
            clips[GunArmySound.Coin] = CreateTone("Coin", 780f, 0.08f, 0.28f, true);
            clips[GunArmySound.Chest] = CreateTone("Chest", 520f, 0.18f, 0.4f, true);
            clips[GunArmySound.Purchase] = CreateTone("Purchase", 660f, 0.14f, 0.35f, true);
            clips[GunArmySound.BossSkill] = CreateTone("Boss Skill", 72f, 0.24f, 0.5f, false);
            clips[GunArmySound.Win] = CreateTone("Win", 880f, 0.36f, 0.36f, true);
            clips[GunArmySound.Lose] = CreateTone("Lose", 105f, 0.34f, 0.4f, false);
            clips[GunArmySound.Click] = CreateTone("Click", 420f, 0.045f, 0.22f, true);
            clips[GunArmySound.WaveStart] = CreateSweep("Wave Start", 310f, 720f, 0.18f, 0.3f, 0.08f);
            clips[GunArmySound.BossIncoming] = CreateSweep("Boss Incoming", 120f, 52f, 0.42f, 0.52f, 0.22f);
            clips[GunArmySound.Rebirth] = CreateSweep("Rebirth", 330f, 1320f, 0.5f, 0.34f, 0.04f);

            var deliveredWeaponShot = Resources.Load<AudioClip>(WeaponShotResource);
            weaponShotClips[GunArmyWeaponShotStyle.Light] = deliveredWeaponShot != null
                ? deliveredWeaponShot
                : CreateWeaponShot("Light Gunshot", 310f, 155f, 0.075f, 0.52f, 0.34f, 11u);
            weaponShotClips[GunArmyWeaponShotStyle.Heavy] = deliveredWeaponShot != null
                ? deliveredWeaponShot
                : CreateWeaponShot("Heavy Gunshot", 145f, 62f, 0.145f, 0.68f, 0.48f, 23u);
            weaponShotClips[GunArmyWeaponShotStyle.Precision] = deliveredWeaponShot != null
                ? deliveredWeaponShot
                : CreateWeaponShot("Precision Gunshot", 760f, 180f, 0.12f, 0.42f, 0.4f, 37u);
            weaponShotClips[GunArmyWeaponShotStyle.Energy] = deliveredWeaponShot != null
                ? deliveredWeaponShot
                : CreateWeaponShot("Energy Gunshot", 420f, 1180f, 0.16f, 0.18f, 0.36f, 53u);
        }

        private static GunArmyWeaponShotStyle GetWeaponShotStyle(WeaponData weapon)
        {
            switch (weapon.Type)
            {
                case WeaponType.AtomicBlaster:
                case WeaponType.Railgun:
                case WeaponType.PlasmaRifle:
                    return GunArmyWeaponShotStyle.Energy;
                case WeaponType.Shotgun:
                case WeaponType.SawedOff:
                case WeaponType.RiotShotgun:
                case WeaponType.CombatShotgun:
                case WeaponType.AutoShotgun:
                case WeaponType.RockDrill:
                case WeaponType.Magnum500:
                case WeaponType.M2Browning:
                    return GunArmyWeaponShotStyle.Heavy;
                case WeaponType.SniperRifle:
                case WeaponType.AutoSniper:
                case WeaponType.Crossbow:
                case WeaponType.PrecisionSniper:
                case WeaponType.CompoundBow:
                case WeaponType.ArcticSniper:
                case WeaponType.DmrRifle:
                case WeaponType.AntiMaterielRifle:
                    return GunArmyWeaponShotStyle.Precision;
                default:
                    return GunArmyWeaponShotStyle.Light;
            }
        }

        private void BuildMusic()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = BaseMusicVolume;
            backgroundMusicClip = Resources.Load<AudioClip>(BackgroundMusicResource);
            if (backgroundMusicClip == null)
            {
                backgroundMusicClip = CreateMusicLoop();
            }
            bossMusicClip = Resources.Load<AudioClip>(BossMusicResource);
            musicSource.clip = bossMusicActive && bossMusicClip != null ? bossMusicClip : backgroundMusicClip;
        }

        private static AudioClip CreateMusicLoop()
        {
            const int sampleRate = 22050;
            const float duration = 8f;
            const float stepDuration = 0.5f;
            var sampleCount = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[sampleCount];
            for (var index = 0; index < sampleCount; index++)
            {
                var time = index / (float)sampleRate;
                var step = Mathf.FloorToInt(time / stepDuration) % MusicNotes.Length;
                var stepTime = time - Mathf.Floor(time / stepDuration) * stepDuration;
                var attack = Mathf.Clamp01(stepTime / 0.035f);
                var release = Mathf.Clamp01((stepDuration - stepTime) / 0.12f);
                var envelope = attack * release;
                var lead = Mathf.Sin(2f * Mathf.PI * MusicNotes[step] * stepTime) * envelope;
                var bassFrequency = step < 4 ? 55f : step < 8 ? 49f : step < 12 ? 43.65f : 49f;
                var bass = Mathf.Sin(2f * Mathf.PI * bassFrequency * time);
                var pad = Mathf.Sin(2f * Mathf.PI * bassFrequency * 2f * time);
                samples[index] = lead * 0.16f + bass * 0.055f + pad * 0.025f;
            }

            var clip = AudioClip.Create("GunArmy Background Loop", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateTone(
            string name,
            float frequency,
            float duration,
            float amplitude,
            bool squareWave)
        {
            const int sampleRate = 22050;
            var sampleCount = Mathf.Max(1, Mathf.CeilToInt(sampleRate * duration));
            var samples = new float[sampleCount];
            for (var index = 0; index < sampleCount; index++)
            {
                var time = index / (float)sampleRate;
                var wave = Mathf.Sin(2f * Mathf.PI * frequency * time);
                if (squareWave)
                {
                    wave = Mathf.Sign(wave);
                }
                var envelope = 1f - index / (float)sampleCount;
                samples[index] = wave * amplitude * envelope * envelope;
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateSweep(string name, float startFrequency, float endFrequency,
            float duration, float amplitude, float noiseAmount)
        {
            const int sampleRate = 22050;
            var sampleCount = Mathf.Max(1, Mathf.CeilToInt(sampleRate * duration));
            var samples = new float[sampleCount];
            uint noiseState = 97u;
            var phase = 0f;
            for (var index = 0; index < sampleCount; index++)
            {
                var progress = index / (float)sampleCount;
                var frequency = Mathf.Lerp(startFrequency, endFrequency, progress);
                phase += 2f * Mathf.PI * frequency / sampleRate;
                noiseState = noiseState * 1664525u + 1013904223u;
                var noise = ((noiseState >> 8) / 16777215f) * 2f - 1f;
                var attack = Mathf.Clamp01(index / (sampleRate * 0.012f));
                var envelope = attack * (1f - progress) * (1f - progress);
                samples[index] = Mathf.Clamp((Mathf.Sin(phase) * (1f - noiseAmount) +
                    noise * noiseAmount) * amplitude * envelope, -1f, 1f);
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateWeaponShot(string name, float startFrequency, float endFrequency,
            float duration, float noiseAmount, float amplitude, uint noiseSeed)
        {
            const int sampleRate = 22050;
            var sampleCount = Mathf.Max(1, Mathf.CeilToInt(sampleRate * duration));
            var samples = new float[sampleCount];
            var phase = 0f;
            var noiseState = noiseSeed;
            for (var index = 0; index < sampleCount; index++)
            {
                var progress = index / (float)sampleCount;
                var frequency = Mathf.Lerp(startFrequency, endFrequency, progress * progress);
                phase += 2f * Mathf.PI * frequency / sampleRate;
                noiseState = noiseState * 1664525u + 1013904223u;
                var noise = ((noiseState >> 8) / 16777215f) * 2f - 1f;
                var body = Mathf.Sin(phase) + Mathf.Sin(phase * 0.51f) * 0.35f;
                var transient = noise * noiseAmount * Mathf.Clamp01(1f - progress * 2.4f);
                var envelope = Mathf.Pow(1f - progress, 2.6f);
                samples[index] = Mathf.Clamp((body * (1f - noiseAmount * 0.55f) + transient) *
                    amplitude * envelope, -1f, 1f);
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
