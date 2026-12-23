using System;
using System.Collections.Generic;

namespace HappyShoot.Domain.Events
{
    /// <summary>
    /// Marker interface for all domain events.
    /// </summary>
    public interface IDomainEvent
    {
    }

    /// <summary>
    /// High-performance, 0-GC, re-entrancy-safe event dispatcher for domain-to-view and inter-domain communications.
    /// Defers handler list compaction while a publish loop is active so unsubscribing multiple handlers or calling
    /// Clear() from inside a callback can never throw ArgumentOutOfRangeException or skip active listeners.
    /// </summary>
    public class EventBus
    {
        private sealed class HandlerBucket
        {
            public readonly List<Delegate> Handlers = new List<Delegate>(4);
            public int DispatchDepth;
            public bool HasPendingRemovals;
        }

        private readonly Dictionary<Type, HandlerBucket> _subscribers = new Dictionary<Type, HandlerBucket>(32);
        private readonly List<Type> _clearKeysBuffer = new List<Type>(32);

        /// <summary>
        /// Subscribes a handler to a specific event type.
        /// </summary>
        public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IDomainEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            Type eventType = typeof(TEvent);
            if (!_subscribers.TryGetValue(eventType, out var bucket))
            {
                bucket = new HandlerBucket();
                _subscribers[eventType] = bucket;
            }

            if (!bucket.Handlers.Contains(handler))
            {
                bucket.Handlers.Add(handler);
            }
        }

        /// <summary>
        /// Unsubscribes a handler from a specific event type.
        /// Safe to call re-entrantly during Publish without mutating active iteration indices.
        /// </summary>
        public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : IDomainEvent
        {
            if (handler == null) return;

            Type eventType = typeof(TEvent);
            if (!_subscribers.TryGetValue(eventType, out var bucket)) return;

            var handlers = bucket.Handlers;
            int idx = handlers.IndexOf(handler);
            if (idx < 0) return;

            if (bucket.DispatchDepth > 0)
            {
                handlers[idx] = null;
                bucket.HasPendingRemovals = true;
            }
            else
            {
                handlers.RemoveAt(idx);
                if (handlers.Count == 0)
                {
                    _subscribers.Remove(eventType);
                }
            }
        }

        /// <summary>
        /// Publishes an event to all subscribed handlers (0-GC, re-entrancy safe).
        /// </summary>
        public void Publish<TEvent>(TEvent domainEvent) where TEvent : IDomainEvent
        {
            Type eventType = typeof(TEvent);
            if (!_subscribers.TryGetValue(eventType, out var bucket)) return;

            var handlers = bucket.Handlers;
            int snapshotCount = handlers.Count;
            if (snapshotCount == 0) return;

            bucket.DispatchDepth++;
            try
            {
                for (int i = snapshotCount - 1; i >= 0; i--)
                {
                    if (handlers[i] is Action<TEvent> action)
                    {
                        action.Invoke(domainEvent);
                    }
                }
            }
            finally
            {
                bucket.DispatchDepth--;
                if (bucket.DispatchDepth == 0 && bucket.HasPendingRemovals)
                {
                    CompactBucket(eventType, bucket);
                }
            }
        }

        /// <summary>
        /// Clears all event subscriptions. If called from inside an active Publish callback,
        /// nulls out dispatching buckets so the unwinding loop finishes safely and compacts on exit.
        /// </summary>
        public void Clear()
        {
            bool anyDispatching = false;
            foreach (var kvp in _subscribers)
            {
                if (kvp.Value.DispatchDepth > 0)
                {
                    anyDispatching = true;
                    break;
                }
            }

            if (!anyDispatching)
            {
                _subscribers.Clear();
                return;
            }

            _clearKeysBuffer.Clear();
            foreach (var kvp in _subscribers)
            {
                var bucket = kvp.Value;
                if (bucket.DispatchDepth > 0)
                {
                    var handlers = bucket.Handlers;
                    for (int i = 0; i < handlers.Count; i++) handlers[i] = null;
                    bucket.HasPendingRemovals = true;
                }
                else
                {
                    _clearKeysBuffer.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _clearKeysBuffer.Count; i++)
            {
                _subscribers.Remove(_clearKeysBuffer[i]);
            }
            _clearKeysBuffer.Clear();
        }

        private void CompactBucket(Type eventType, HandlerBucket bucket)
        {
            var handlers = bucket.Handlers;
            int writeIdx = 0;
            for (int readIdx = 0; readIdx < handlers.Count; readIdx++)
            {
                var item = handlers[readIdx];
                if (item != null)
                {
                    handlers[writeIdx++] = item;
                }
            }

            if (writeIdx < handlers.Count)
            {
                handlers.RemoveRange(writeIdx, handlers.Count - writeIdx);
            }

            bucket.HasPendingRemovals = false;
            if (handlers.Count == 0 && _subscribers.TryGetValue(eventType, out var current) && ReferenceEquals(current, bucket))
            {
                _subscribers.Remove(eventType);
            }
        }
    }
}
