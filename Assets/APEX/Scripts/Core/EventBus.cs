using System;
using System.Collections.Generic;

namespace Apex.Core
{
    /// <summary>
    /// Lightweight static event bus. Gameplay systems subscribe to event structs
    /// without direct references, which keeps assemblies decoupled.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;
            if (!_handlers.TryGetValue(typeof(T), out var list))
            {
                list = new List<Delegate>();
                _handlers[typeof(T)] = list;
            }
            if (!list.Contains(handler)) list.Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;
            if (_handlers.TryGetValue(typeof(T), out var list)) list.Remove(handler);
        }

        public static void Publish<T>(T evt) where T : struct
        {
            if (!_handlers.TryGetValue(typeof(T), out var list)) return;
            // Copy to tolerate handlers unsubscribing during dispatch.
            var snapshot = list.ToArray();
            foreach (var del in snapshot) (del as Action<T>)?.Invoke(evt);
        }

        public static void ClearAll() => _handlers.Clear();
    }
}
