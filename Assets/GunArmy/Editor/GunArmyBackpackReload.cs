#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    // Runtime-created buttons lose their delegates and readonly cell arrays on a script reload.
    [InitializeOnLoad]
    internal static class GunArmyBackpackReload
    {
        const string Key = "GunArmy.BackpackReload.Pending";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        static GunArmyBackpackReload()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Remember;
            if (SessionState.GetBool(Key, false))
            {
                SessionState.EraseBool(Key);
                EditorApplication.delayCall += Restore;
            }
        }

        static void Remember()
        {
            var game = GunArmyGame.Instance;
            SessionState.SetBool(Key, EditorApplication.isPlaying && Application.isPlaying &&
                game && game.GetComponent<GunArmyUI>() && game.transform.Find("GunArmy Canvas"));
        }

        static void Restore()
        {
            if (!EditorApplication.isPlaying || !Application.isPlaying) return;
            var game = GunArmyGame.Instance;
            if (!game) return;
            var ui = game.GetComponent<GunArmyUI>();
            var canvas = game.transform.Find("GunArmy Canvas");
            var field = typeof(GunArmyGame).GetField("gameUI", Private);
            if (!ui || !canvas || field == null) return;
            var bag = canvas.Find("Safe Area/Weapon Collection");
            bool open = bag && bag.gameObject.activeSelf;
            var page = typeof(GunArmyUI).GetField("backpackPage", Private);
            var filter = typeof(GunArmyUI).GetField("backpackRarityFilter", Private);
            var previousPage = page?.GetValue(ui);
            var previousFilter = filter?.GetValue(ui);
            // Retire only the runtime UI; retain the current wave, player and actors.
            var floor = game.transform.Find("Battlefield Background Canvas");
            Retire(canvas);
            if (floor) Retire(floor);
            ui.enabled = false;
            Object.Destroy(ui);
            var fresh = game.gameObject.AddComponent<GunArmyUI>();
            field.SetValue(game, fresh);
            fresh.Initialize(game);
            page?.SetValue(fresh, previousPage);
            filter?.SetValue(fresh, previousFilter);
            if (open)
            {
                var button = game.transform.Find("GunArmy Canvas/Safe Area/HUD/Battlefield Controls/HUD Catalog");
                if (button) button.GetComponent<Button>().onClick.Invoke();
            }
            game.RefreshPauseState();
        }

        static void Retire(Transform root)
        {
            root.name += " (retired)";
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }
    }
}
#endif