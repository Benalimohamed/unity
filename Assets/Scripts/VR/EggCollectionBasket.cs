using System;
using System.Collections.Generic;
using UnityEngine;
using FarmVR.Products;
using FarmVR.Core;

namespace FarmVR.VR
{
    /// <summary>
    /// Panier de collecte VR pour ramasser les œufs.
    /// Comptabilise les œufs récoltés selon leur qualité et peut être vendu.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EggCollectionBasket : MonoBehaviour
    {
        [Header("--- Paramètres du Panier ---")]
        [SerializeField, Range(1, 24)] private int _maxCapacity = 12;
        [SerializeField] private Transform _eggHolderParent;

        [Header("--- Audio Feedback ---")]
        [SerializeField] private AudioClip _collectSound;

        private readonly List<EggItem> _collectedEggs = new List<EggItem>();
        private AudioSource _audioSource;

        public int EggCount => _collectedEggs.Count;
        public bool IsFull => _collectedEggs.Count >= _maxCapacity;

        public event Action<int, ProductQuality> OnEggAdded;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsFull) return;

            var egg = other.GetComponent<EggItem>();
            if (egg != null && !egg.IsCollected && !_collectedEggs.Contains(egg))
            {
                AddEggToBasket(egg);
            }
        }

        public bool AddEggToBasket(EggItem egg)
        {
            if (IsFull || egg == null || egg.IsCollected || _collectedEggs.Contains(egg)) return false;

            egg.Collect();
            _collectedEggs.Add(egg);

            // Attache l'œuf au panier pour un transport VR propre sans glissement physique
            if (_eggHolderParent != null)
            {
                egg.transform.SetParent(_eggHolderParent);
            }
            else
            {
                egg.transform.SetParent(transform);
            }

            // Disposition ordonnée dans le panier
            int index = _collectedEggs.Count - 1;
            float angle = index * 45f * Mathf.Deg2Rad;
            float radius = (index < 6) ? 0.12f : 0.06f;
            egg.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, 0.12f, Mathf.Sin(angle) * radius);
            egg.transform.localRotation = Quaternion.identity;

            // Désactive la physique dynamique pour le stabiliser dans le panier
            if (egg.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
            }

            if (_audioSource != null && _collectSound != null)
            {
                _audioSource.PlayOneShot(_collectSound);
            }

            OnEggAdded?.Invoke(_collectedEggs.Count, egg.Quality);
            Debug.Log($"[Basket] Œuf ajouté au panier ({_collectedEggs.Count}/{_maxCapacity}) - Qualité: {egg.Quality}");
            return true;
        }

        /// <summary>
        /// Calcule la valeur totale des œufs dans le panier pour le système d'économie.
        /// </summary>
        public float GetTotalValue()
        {
            float total = 0f;
            for (int i = 0; i < _collectedEggs.Count; i++)
            {
                total += _collectedEggs[i].SaleValue;
            }
            return total;
        }

        /// <summary>
        /// Vide le panier après vente.
        /// </summary>
        public void ClearBasket()
        {
            for (int i = 0; i < _collectedEggs.Count; i++)
            {
                if (_collectedEggs[i] != null)
                {
                    Destroy(_collectedEggs[i].gameObject);
                }
            }
            _collectedEggs.Clear();
        }
    }
}
