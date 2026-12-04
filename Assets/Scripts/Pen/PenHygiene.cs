using System;
using System.Collections.Generic;
using UnityEngine;
using FarmVR.Core;

namespace FarmVR.Pen
{
    /// <summary>
    /// Gère la propreté d'un enclos et synchronise l'hygiène avec les animaux présents.
    /// Fait partie du pilier 'Gestion des enclos (hygiène, placement modulaire)'.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PenHygiene : MonoBehaviour
    {
        [Header("--- Propreté de l'enclos (0 à 100) ---")]
        [SerializeField, Range(0f, 100f)] private float _cleanliness = 100f;
        [SerializeField, Min(0f)] private float _dirtAccumulationRate = 0.5f; // Perte par seconde

        [Header("--- Déchets et Saletés ---")]
        [Tooltip("Prefab de bouse / saleté à instancier dynamiquement lorsque l'hygiène baisse")]
        [SerializeField] private GameObject _dirtPrefab;
        [SerializeField] private Transform[] _wasteSpawnPoints;
        [SerializeField] private float _wasteSpawnThreshold = 60f;

        private readonly List<IWellbeing> _animalsInPen = new List<IWellbeing>();
        private bool _wasteSpawned = false;

        public float Cleanliness => _cleanliness;
        public event Action<float> OnCleanlinessChanged;

        private void Update()
        {
            DegradeHygiene(Time.deltaTime);
        }

        private void DegradeHygiene(float deltaTime)
        {
            if (_cleanliness > 0f)
            {
                _cleanliness = Mathf.Max(0f, _cleanliness - (_dirtAccumulationRate * deltaTime));
                OnCleanlinessChanged?.Invoke(_cleanliness);

                // Synchroniser avec les animaux dans la zone
                for (int i = 0; i < _animalsInPen.Count; i++)
                {
                    _animalsInPen[i].SetHygiene(_cleanliness);
                }

                CheckWasteSpawning();
            }
        }

        private void CheckWasteSpawning()
        {
            if (!_wasteSpawned && _cleanliness <= _wasteSpawnThreshold && _dirtPrefab != null && _wasteSpawnPoints != null && _wasteSpawnPoints.Length > 0)
            {
                // Spawne un déchet à un point prédéfini
                Transform spawnPt = _wasteSpawnPoints[UnityEngine.Random.Range(0, _wasteSpawnPoints.Length)];
                if (spawnPt != null)
                {
                    Instantiate(_dirtPrefab, spawnPt.position, spawnPt.rotation, transform);
                    _wasteSpawned = true;
                }
            }
        }

        /// <summary>
        /// Appelé par un outil de nettoyage (balai/fourche VR) ou ramassage de déchet.
        /// </summary>
        public void Clean(float amount)
        {
            _cleanliness = Mathf.Clamp(_cleanliness + amount, 0f, 100f);
            if (_cleanliness > _wasteSpawnThreshold)
            {
                _wasteSpawned = false;
            }

            OnCleanlinessChanged?.Invoke(_cleanliness);

            for (int i = 0; i < _animalsInPen.Count; i++)
            {
                _animalsInPen[i].SetHygiene(_cleanliness);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var animal = other.GetComponent<IWellbeing>();
            if (animal != null && !_animalsInPen.Contains(animal))
            {
                _animalsInPen.Add(animal);
                animal.SetHygiene(_cleanliness);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var animal = other.GetComponent<IWellbeing>();
            if (animal != null && _animalsInPen.Contains(animal))
            {
                _animalsInPen.Remove(animal);
            }
        }
    }
}
