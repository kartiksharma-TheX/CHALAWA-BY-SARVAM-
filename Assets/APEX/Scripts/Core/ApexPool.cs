using System;
using System.Collections.Generic;
using UnityEngine;

namespace Apex.Core
{
    /// <summary>
    /// Generic pre-warmable object pool for frequently spawned objects
    /// (skid marks, sparks, nitro flames, debris).
    /// </summary>
    public sealed class ApexPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int prewarm = 16;
        private readonly Queue<GameObject> _inactive = new Queue<GameObject>();
        private Transform _root;

        public void Configure(GameObject poolPrefab, int warmCount)
        {
            prefab = poolPrefab;
            prewarm = warmCount;
        }

        private void Awake()
        {
            _root = new GameObject($"Pool_{(prefab != null ? prefab.name : "Empty")}").transform;
            _root.SetParent(transform, false);
            for (int i = 0; i < prewarm; i++) _inactive.Enqueue(CreateInstance());
        }

        private GameObject CreateInstance()
        {
            var go = Instantiate(prefab, _root);
            go.SetActive(false);
            return go;
        }

        public GameObject Spawn(Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            GameObject go = _inactive.Count > 0 ? _inactive.Dequeue() : CreateInstance();
            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            return go;
        }

        public void Despawn(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            go.transform.SetParent(_root, false);
            _inactive.Enqueue(go);
        }
    }
}
