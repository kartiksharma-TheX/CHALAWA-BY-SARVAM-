using System;
using System.Collections.Generic;

namespace Chhalawa.Core
{
    /// <summary>Registered once during boot, read-only afterwards. No scene lookups at runtime.</summary>
    public static class ServiceLocator
    {
        static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();
        static bool _sealed;

        public static void Register<T>(T service) where T : class
        {
            if (_sealed)
                throw new InvalidOperationException("ServiceLocator is sealed after boot.");
            if (service == null)
                throw new ArgumentNullException(nameof(service));
            Services[typeof(T)] = service;
        }

        public static T Get<T>() where T : class
        {
            if (Services.TryGetValue(typeof(T), out var service))
                return (T)service;
            throw new InvalidOperationException($"Service {typeof(T).Name} is not registered.");
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Services.TryGetValue(typeof(T), out var found))
            {
                service = (T)found;
                return true;
            }
            service = null;
            return false;
        }

        public static void Seal() => _sealed = true;

        /// <summary>Test-only. Never called from player code.</summary>
        public static void ResetForTests()
        {
            Services.Clear();
            _sealed = false;
        }
    }
}
