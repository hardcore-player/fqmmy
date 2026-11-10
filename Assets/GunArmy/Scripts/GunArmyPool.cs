using System.Collections.Generic;
using UnityEngine;

namespace GunArmy
{
    public sealed class GunArmyPoolMember : MonoBehaviour
    {
        public string PoolKey;
    }

    public static class GunArmyPool
    {
        private static readonly Dictionary<string, Stack<GameObject>> Pools =
            new Dictionary<string, Stack<GameObject>>();

        public static void Reset()
        {
            Pools.Clear();
        }

        public static GameObject SpawnBlock(
            string poolKey,
            string name,
            Vector3 position,
            Vector2 size,
            Color color,
            int sortingOrder,
            Transform parent = null)
        {
            GameObject instance = null;
            if (Pools.TryGetValue(poolKey, out var pool))
            {
                while (pool.Count > 0 && instance == null)
                {
                    instance = pool.Pop();
                }
            }

            if (instance == null)
            {
                instance = GunArmyVisuals.CreateBlock(name, position, size, color, sortingOrder, parent);
                var member = instance.AddComponent<GunArmyPoolMember>();
                member.PoolKey = poolKey;
            }
            else
            {
                instance.name = name;
                instance.transform.SetParent(parent);
                instance.transform.position = position;
                instance.transform.rotation = Quaternion.identity;
                instance.transform.localScale = new Vector3(size.x, size.y, 1f);
                var renderer = instance.GetComponent<SpriteRenderer>();
                renderer.color = color;
                renderer.sortingOrder = sortingOrder;
                instance.SetActive(true);
            }

            return instance;
        }

        public static GameObject SpawnPlain(string poolKey, string name, Vector3 position, Transform parent = null)
        {
            GameObject instance = null;
            if (Pools.TryGetValue(poolKey, out var pool))
            {
                while (pool.Count > 0 && instance == null)
                {
                    instance = pool.Pop();
                }
            }

            if (instance == null)
            {
                instance = new GameObject(name);
                var member = instance.AddComponent<GunArmyPoolMember>();
                member.PoolKey = poolKey;
            }

            instance.name = name;
            instance.transform.SetParent(parent);
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            instance.SetActive(true);
            return instance;
        }

        public static void Despawn(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            var member = instance.GetComponent<GunArmyPoolMember>();
            if (member == null || string.IsNullOrEmpty(member.PoolKey))
            {
                Object.Destroy(instance);
                return;
            }

            if (!Pools.TryGetValue(member.PoolKey, out var pool))
            {
                pool = new Stack<GameObject>();
                Pools.Add(member.PoolKey, pool);
            }

            instance.SetActive(false);
            pool.Push(instance);
        }
    }
}
