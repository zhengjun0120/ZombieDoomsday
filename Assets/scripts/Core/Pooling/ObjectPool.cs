// @trace DR-36 DR-52 SYS-04 SYS-14
namespace ZombieDoomsday.Core.Pooling
{
    using System;
    using System.Collections.Generic;
    using ZombieDoomsday.Core.Diagnostics;

    /// <summary>
    /// Generic object pool. Steady-state Get/Release allocates nothing. Double or
    /// foreign releases are refused and logged instead of corrupting the pool.
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Func<T> create;
        private readonly Action<T> onGet;
        private readonly Action<T> onRelease;
        private readonly Stack<T> inactive = new Stack<T>();
        private readonly HashSet<T> active = new HashSet<T>();

        public ObjectPool(Func<T> create, Action<T> onGet = null, Action<T> onRelease = null, int prewarm = 0)
        {
            this.create = create ?? throw new ArgumentNullException(nameof(create));
            this.onGet = onGet;
            this.onRelease = onRelease;
            for (int i = 0; i < prewarm; i++)
            {
                inactive.Push(create());
            }
        }

        public int ActiveCount => active.Count;
        public int InactiveCount => inactive.Count;
        public int TotalCount => active.Count + inactive.Count;

        public T Get()
        {
            T item = inactive.Count > 0 ? inactive.Pop() : create();
            active.Add(item);
            onGet?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null)
            {
                return;
            }

            if (!active.Remove(item))
            {
                GameLog.Warning(GameLog.Pool, "duplicate or foreign release ignored (" + typeof(T).Name + ")");
                return;
            }

            onRelease?.Invoke(item);
            inactive.Push(item);
        }

        public bool IsActive(T item)
        {
            return item != null && active.Contains(item);
        }

        /// <summary>Releases every active item through onRelease and drops all pooled instances.</summary>
        public void Clear()
        {
            if (active.Count > 0)
            {
                var snapshot = new List<T>(active);
                active.Clear();
                for (int i = 0; i < snapshot.Count; i++)
                {
                    onRelease?.Invoke(snapshot[i]);
                }
            }

            inactive.Clear();
        }
    }
}
