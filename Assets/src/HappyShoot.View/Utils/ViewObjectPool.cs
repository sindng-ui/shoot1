using System;
using System.Collections.Generic;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// High-performance O(1) Stack-backed object pool paired with a dense active list
    /// using O(1) swap-back removal. Eliminates linear inactive scans and ensures Update()
    /// loops iterate strictly over active items (O(active) instead of O(capacity)).
    /// </summary>
    public sealed class PooledActiveList<T> where T : class
    {
        private readonly Stack<T> _inactive;
        private readonly List<T> _active;
        private readonly Func<T> _defaultFactory;
        private readonly int _maxCapacity;
        private int _totalCreated;

        public int ActiveCount => _active.Count;
        public int InactiveCount => _inactive.Count;
        public int TotalCreated => _totalCreated;
        public IReadOnlyList<T> ActiveItems => _active;
        public T this[int activeIndex] => _active[activeIndex];

        public PooledActiveList(int initialCapacity = 16)
        {
            int cap = Math.Max(4, initialCapacity);
            _inactive = new Stack<T>(cap);
            _active = new List<T>(cap);
        }

        public PooledActiveList(int initialCapacity, Func<T> factory, int maxCapacity = 0)
            : this(initialCapacity)
        {
            _defaultFactory = factory;
            _maxCapacity = maxCapacity;
        }

        public void Prewarm(int count)
        {
            if (_defaultFactory == null || count <= 0) return;
            int target = _maxCapacity > 0 ? Math.Min(count, _maxCapacity - _totalCreated) : count;
            for (int i = 0; i < target; i++)
            {
                T item = _defaultFactory();
                _totalCreated++;
                _inactive.Push(item);
            }
        }

        public T Rent()
        {
            if (_inactive.Count > 0)
            {
                T item = _inactive.Pop();
                _active.Add(item);
                return item;
            }

            if (_defaultFactory != null && (_maxCapacity <= 0 || _totalCreated < _maxCapacity))
            {
                T created = _defaultFactory();
                _totalCreated++;
                _active.Add(created);
                return created;
            }

            return null;
        }

        public void ReturnAt(int activeIndex) => ReleaseAt(activeIndex);

        public void Prewarm(int count, Func<int, T> factory)
        {
            if (factory == null || count <= 0) return;
            for (int i = 0; i < count; i++)
            {
                T item = factory(_totalCreated);
                _totalCreated++;
                _inactive.Push(item);
            }
        }

        /// <summary>
        /// Acquires an item in O(1) from the inactive Stack. If empty, either creates via factory,
        /// recycles the oldest active item (when recycleOldestWhenFull is true), or returns null.
        /// </summary>
        public T Acquire(Func<int, T> factoryIfEmpty = null, bool recycleOldestWhenFull = false)
        {
            if (_inactive.Count > 0)
            {
                T item = _inactive.Pop();
                _active.Add(item);
                return item;
            }

            if (factoryIfEmpty != null)
            {
                T created = factoryIfEmpty(_totalCreated);
                _totalCreated++;
                _active.Add(created);
                return created;
            }

            if (recycleOldestWhenFull && _active.Count > 0)
            {
                // Move index 0 to the end so repeated recycling rotates fairly in O(1)-amortized small pools
                T oldest = _active[0];
                int last = _active.Count - 1;
                if (last > 0)
                {
                    _active[0] = _active[last];
                    _active[last] = oldest;
                }
                return oldest;
            }

            return null;
        }

        /// <summary>
        /// Releases the active item at activeIndex in O(1) via swap-back and pushes it onto the inactive Stack.
        /// Call while iterating active indices backwards: for (int i = pool.ActiveCount - 1; i >= 0; i--).
        /// </summary>
        public void ReleaseAt(int activeIndex)
        {
            int last = _active.Count - 1;
            T item = _active[activeIndex];
            if (activeIndex != last)
            {
                _active[activeIndex] = _active[last];
            }
            _active.RemoveAt(last);
            _inactive.Push(item);
        }

        /// <summary>
        /// Releases a specific item back to the inactive Stack using swap-back removal.
        /// </summary>
        public bool Release(T item)
        {
            if (item == null) return false;
            int count = _active.Count;
            for (int i = 0; i < count; i++)
            {
                if (ReferenceEquals(_active[i], item))
                {
                    ReleaseAt(i);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Releases all currently active items back to the inactive Stack.
        /// </summary>
        public void ReleaseAll(Action<T> onRelease = null)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                T item = _active[i];
                onRelease?.Invoke(item);
                _inactive.Push(item);
            }
            _active.Clear();
        }
    }
}
