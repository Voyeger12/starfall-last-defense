using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>Simple stack-based component pool. Pre-warms to avoid Instantiate spikes during combat.</summary>
    public class Pool<T> where T : Component
    {
        readonly T prefab;
        readonly Transform parent;
        readonly Stack<T> free;

        public int CountAll { get; private set; }

        public Pool(T prefab, Transform parent, int prewarm)
        {
            this.prefab = prefab;
            this.parent = parent;
            free = new Stack<T>(prewarm);
            for (int i = 0; i < prewarm; i++)
            {
                var item = Create();
                item.gameObject.SetActive(false);
                free.Push(item);
            }
        }

        T Create()
        {
            CountAll++;
            return Object.Instantiate(prefab, parent);
        }

        public T Get()
        {
            var item = free.Count > 0 ? free.Pop() : Create();
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            item.gameObject.SetActive(false);
            free.Push(item);
        }
    }

    public static class ListExtensions
    {
        /// <summary>O(1) unordered removal.</summary>
        public static void RemoveAtSwap<T>(this List<T> list, int index)
        {
            int last = list.Count - 1;
            list[index] = list[last];
            list.RemoveAt(last);
        }
    }
}
