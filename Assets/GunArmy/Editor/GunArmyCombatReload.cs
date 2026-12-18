using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GunArmy
{
    internal static class GunArmyCombatReload
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityEditor.Callbacks.DidReloadScripts(-100)]
        static void Reconnect()
        {
            if (!EditorApplication.isPlaying || !Application.isPlaying) return;
            var game = Object.FindFirstObjectByType<GunArmyGame>();
            if (!game || game.SaveData == null) return;
            var type = typeof(GunArmyGame);
            var list = (List<GunArmyTurret>)type.GetField("turrets",Private).GetValue(game);
            var previous = game.GetComponentsInChildren<GunArmyTurret>();
            if (list.Count == 0 && previous.Length > 0)
            {
                // Reuse the normal equip path to resolve nonserialized WeaponData.
                list.AddRange(previous);
                type.GetMethod("RebuildDeployedTurrets",Private).Invoke(game,null);
            }
            foreach (var enemy in game.GetComponentsInChildren<GunArmyEnemy>())
                if (enemy.Health > 0 && !GunArmyEnemy.Active.Contains(enemy))
                    GunArmyEnemy.Active.Add(enemy);
            if (game.CurrentLevelPlan.Level == 0 && game.CurrentWave > 0)
                type.GetField("currentLevelPlan",Private).SetValue(game,
                    GunArmyLevelDesign.GetPlan(game.CurrentWave));
        }
    }
}