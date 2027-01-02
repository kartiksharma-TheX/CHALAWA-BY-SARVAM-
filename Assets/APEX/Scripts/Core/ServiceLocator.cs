using System;
using System.Collections.Generic;
using UnityEngine;

namespace Apex.Core
{
    /// <summary>
    /// Minimal service locator. Register services once at bootstrap, resolve anywhere.
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            _services[typeof(T)] = service;
        }

        public static bool TryResolve<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out var obj))
            {
                service = obj as T;
                return service != null;
            }
            service = null;
            return false;
        }

        public static T Resolve<T>() where T : class
        {
            if (TryResolve<T>(out var service)) return service;
            throw new InvalidOperationException($"Service {typeof(T).Name} not registered. Bootstrap order broken?");
        }

        public static void Reset() => _services.Clear();
    }
}
