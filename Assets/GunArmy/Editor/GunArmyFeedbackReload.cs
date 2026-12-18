using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GunArmy
{
    // Unity restores AudioSource components on a domain reload but not readonly
    // dictionaries, array entries or managed references to the live save object.
    internal static class GunArmyFeedbackReload
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityEditor.Callbacks.DidReloadScripts]
        static void Reloaded()
        {
            if (EditorApplication.isPlaying) EditorApplication.delayCall += Reconnect;
        }

        static void Reconnect()
        {
            if (!EditorApplication.isPlaying || !Application.isPlaying) return;
            var game = GunArmyGame.Instance;
            if (!game || !game.Feedback || game.SaveData == null) return;
            var feedback = game.Feedback;
            var type = typeof(GunArmyFeedback);
            var voices = (AudioSource[])type.GetField("combatSources",Private).GetValue(feedback);
            var ui = (AudioSource)type.GetField("audioSource",Private).GetValue(feedback);
            var music = (AudioSource)type.GetField("musicSource",Private).GetValue(feedback);
            var sources = feedback.GetComponents<AudioSource>();
            int next = 0;
            foreach (var source in sources)
            {
                if (source == ui || source == music || source.priority != 160) continue;
                if (next < voices.Length) voices[next++] = source;
            }
            type.GetField("saveData",Private).SetValue(feedback, game.SaveData);
            type.GetMethod("BuildClips",Private).Invoke(feedback,null);
            if (music && !music.clip) type.GetField("backgroundMusicRequested",Private).SetValue(feedback,false);
            feedback.ApplySettings();
        }
    }
}