using System;
using System.Collections.Generic;
using UnityEngine;
using FarmVR.Products;

namespace FarmVR.Pen
{
    /// <summary>
    /// Représente un nid ou pondoir dans le poulailler.
    /// Limite l'accumulation d'objets physiques pour maintenir les performances VR.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [DisallowMultipleComponent]
    public class ChickenNest : MonoBehaviour
    {
        [Header("--- Paramètres du Nid ---")]
        [SerializeField] private Transform _eggSpawnPoint;
        [SerializeField, Range(1, 6)] private int _maxEggCapacity = 3;

        private readonly List<EggItem> _currentEggs = new List<EggItem>();

        public bool CanReceiveEgg => _currentEggs.Count < _maxEggCapacity;
        public int EggCount => _currentEggs.Count;
        public Transform EggSpawnPoint => _eggSpawnPoint != null ? _eggSpawnPoint : transform;

        public event Action<int> OnEggCountChanged;

        private void OnTriggerEnter(Collider other)
        {
            var egg = other.GetComponent<EggItem>();
            if (egg != null && !_currentEggs.Contains(egg))
            {
                _currentEggs.Add(egg);
                OnEggCountChanged?.Invoke(_currentEggs.Count);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var egg = other.GetComponent<EggItem>();
            if (egg != null && _currentEggs.Contains(egg))
            {
                _currentEggs.Remove(egg);
                OnEggCountChanged?.Invoke(_currentEggs.Count);
            }
        }

        public void RegisterEgg(EggItem egg)
        {
            if (egg != null && !_currentEggs.Contains(egg))
            {
                _currentEggs.Add(egg);
                OnEggCountChanged?.Invoke(_currentEggs.Count);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = _eggSpawnPoint != null ? _eggSpawnPoint.position : transform.position;
            Gizmos.color = CanReceiveEgg ? Color.green : Color.red;
            Gizmos.DrawWireCube(center, new Vector3(0.3f, 0.15f, 0.3f));
        }
    }
}
