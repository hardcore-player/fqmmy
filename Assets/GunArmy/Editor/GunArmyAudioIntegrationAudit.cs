using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GunArmy.Editor
{
    public static class GunArmyAudioIntegrationAudit
    {
        [Serializable] private class Manifest { public Mapping[] artifactMapping; }
        [Serializable] private class Mapping { public int id; public string name; public string sound; }
        private static readonly string[] Clips = {
            "artifact_sword", "artifact_bell", "artifact_electric", "artifact_fire",
            "ui_click", "artifact_reward", "artifact_upgrade", "coin_collect", "background_loop"
        };

        [MenuItem("GunArmy/Audit Approved Audio")]
        public static void Run()
        {
            var lines = new List<string>();
            var report = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../_qa/audio_editor_audit_20261120.txt"));
            GameObject root = null;
            Material particleMaterial = null;
            void Check(bool valid, string message)
            {
                if (!valid) throw new InvalidOperationException(message);
                lines.Add("PASS " + message);
            }
            try
            {
                foreach (var name in Clips)
                {
                    var path = "Assets/GunArmy/Resources/GunArmyAudio/" + name + ".wav";
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                    var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                    var clip = Resources.Load<AudioClip>("GunArmyAudio/" + name);
                    var music = name == "background_loop";
                    Check(importer != null && clip != null, name + " imported and Resources.Load succeeded");
                    Check(importer.defaultSampleSettings.loadType == (music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad), name + " load type");
                    Check(importer.forceToMono == !music && clip.channels == (music ? 2 : 1), name + " channel settings");
                    Check(importer.defaultSampleSettings.compressionFormat == AudioCompressionFormat.PCM, name + " uses PCM");
                    var normalize = new SerializedObject(importer).FindProperty("m_Normalize");
                    Check(normalize != null && !normalize.boolValue, name + " authored volume preserved without normalization");
                    Check(clip.length > 0f && (music ? Math.Abs(clip.length - 53.333333f) < .04f : clip.length < .5f), name + " duration");
                }
                Check(Resources.Load<AudioClip>("GunArmyAudio/weapon_shot") == null &&
                      Resources.Load<AudioClip>("GunArmyAudio/boss_battle") == null, "legacy gunshot and Boss music excluded from Resources");

                root = new GameObject("Audio integration audit temporary object") { hideFlags = HideFlags.HideAndDontSave };
                var feedback = root.AddComponent<GunArmyFeedback>();
                var data = new GunArmySaveData { SoundEnabled = false, MusicEnabled = false, SoundVolume = .63f, MusicVolume = .37f };
                feedback.Initialize(data);
                var particles = root.GetComponentInChildren<ParticleSystemRenderer>();
                if (particles != null) particleMaterial = particles.sharedMaterial;
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(GunArmyFeedback);
                var clips = (IDictionary)type.GetField("clips", flags).GetValue(feedback);
                Check(clips.Count == 5, "only five approved UI events have clips");
                Check(Resources.Load<AudioClip>("GunArmyAudio/enemy_down") == null, "death audio excluded from runtime resources");
                Check(ReferenceEquals(clips[GunArmySound.Chest], clips[GunArmySound.Click]), "bag opening reuses click");
                foreach (var sound in new[] { GunArmySound.Hit, GunArmySound.EnemyDown, GunArmySound.Rebirth,
                    GunArmySound.Lose, GunArmySound.Win, GunArmySound.WaveStart, GunArmySound.BossIncoming, GunArmySound.BossSkill })
                    Check(!clips.Contains(sound), "skipped event remains silent: " + sound);
                var sources = root.GetComponents<AudioSource>();
                Check(sources.Length == 18, "separate UI, sixteen bounded combat voices and music sources");
                foreach (var source in sources) Check(!source.isPlaying, "disabled sound/music starts silent");
                var ui = (AudioSource)type.GetField("audioSource", flags).GetValue(feedback);
                var musicSource = (AudioSource)type.GetField("musicSource", flags).GetValue(feedback);
                Check(Mathf.Abs(ui.volume - .32f * .63f) < .0001f &&
                      Mathf.Abs(musicSource.volume - .16f * .37f) < .0001f, "settings apply independent volume scales");
                Check(musicSource.clip == null, "background music loads asynchronously only when enabled");
                musicSource.clip = Resources.Load<AudioClip>("GunArmyAudio/background_loop");
                var before = musicSource.clip;
                feedback.SetBossMusic(true);
                Check(musicSource.loop && ReferenceEquals(before, musicSource.clip) &&
                      Mathf.Abs(musicSource.volume - .16f * .37f) < .0001f, "Boss event keeps the same B loop and volume");
                var combatSources = (AudioSource[])type.GetField("combatSources", flags).GetValue(feedback);
                Check(combatSources.Length == 16 && GunArmyFeedback.AttackSoundInterval == 0f && GunArmyFeedback.CoinSoundInterval == 0f,
                    "sixteen combat voices and no shared attack or coin interval");

                var manifestPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../音效与音乐/接入清单_待确认.json"));
                var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
                var route = type.GetMethod("GetWeaponShotStyle", BindingFlags.Static | BindingFlags.NonPublic);
                var styleNames = new Dictionary<string, string> { { "挥剑", "Sword" }, { "铃铛", "Bell" }, { "电击", "Electric" }, { "火焰", "Fire" } };
                Check(manifest.artifactMapping.Length == 40, "approved manifest includes all 40 artifacts");
                foreach (var mapping in manifest.artifactMapping)
                    Check(route.Invoke(null, new object[] { (WeaponType)mapping.id }).ToString() == styleNames[mapping.sound],
                        "approved sound mapping: " + mapping.name);
                lines.Add("No Play Mode, device listening, build or upload performed by this audit.");
                lines.Add("RESULT PASS");
                Debug.Log("Approved audio integration audit passed.");
            }
            catch (Exception ex)
            {
                lines.Add("RESULT FAIL " + ex);
                Debug.LogException(ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
            finally
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                if (particleMaterial != null) UnityEngine.Object.DestroyImmediate(particleMaterial);
                Directory.CreateDirectory(Path.GetDirectoryName(report));
                File.WriteAllLines(report, lines);
            }
        }
    }
}
