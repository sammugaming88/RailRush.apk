using System;
using System.Collections.Generic;
using UnityEngine;

namespace RailRush.Core
{
    /// <summary>
    /// Minimal component pool. The factory runs once per new instance, so a pooled
    /// object is never rebuilt while the game runs - important for Android GC spikes.
    /// </summary>
    public class SimplePool<T> where T : Component
    {
        readonly Func<T> factory;
        readonly Transform parent;
        readonly Stack<T> free = new Stack<T>();
        readonly List<T> all = new List<T>();

        public SimplePool(Func<T> factory, Transform parent, int prewarm = 0)
        {
            this.factory = factory;
            this.parent = parent;
            for (int i = 0; i < prewarm; i++)
            {
                T item = CreateNew();
                item.gameObject.SetActive(false);
                free.Push(item);
            }
        }

        public int CountAll { get { return all.Count; } }
        public int CountFree { get { return free.Count; } }

        T CreateNew()
        {
            T item = factory();
            item.transform.SetParent(parent, false);
            all.Add(item);
            return item;
        }

        public T Get()
        {
            T item = free.Count > 0 ? free.Pop() : CreateNew();
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            free.Push(item);
        }

        public void ReleaseAll(List<T> list)
        {
            for (int i = 0; i < list.Count; i++) Release(list[i]);
            list.Clear();
        }
    }
}
