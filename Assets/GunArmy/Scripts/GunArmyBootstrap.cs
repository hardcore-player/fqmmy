using UnityEngine;

namespace GunArmy
{
    public static class GunArmyBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartPrototype()
        {
            if (Object.FindObjectOfType<GunArmyGame>() != null)
            {
                return;
            }

            var root = new GameObject("GunArmy Prototype");
            root.AddComponent<GunArmyGame>();
        }
    }
}
