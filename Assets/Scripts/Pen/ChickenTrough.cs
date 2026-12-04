using System;
using UnityEngine;
using FarmVR.Core;

namespace FarmVR.Pen
{
    public enum TroughType
    {
        Food,
        Water
    }

    /// <summary>
    /// Mangeoire ou abreuvoir pour les poules dans le poulailler.
    /// Alimenté par les outils VR du joueur et consommé par les poules.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ChickenTrough : MonoBehaviour
    {
        [Header("--- Type & Capacité ---")]
        [SerializeField] private TroughType _type = TroughType.Food;
        [SerializeField, Min(1f)] private float _maxCapacity = 100f;
        [SerializeField] private float _currentAmount = 50f;
        [SerializeField] private float _consumptionRatePerChicken = 1.5f; // Unités / sec

        [Header("--- Visualisation du Niveau ---")]
        [Tooltip("Transform du plan de grains ou d'eau qui monte/descend")]
        [SerializeField] private Transform _fillMeshTransform;
        [SerializeField] private Vector3 _emptyScale = new Vector3(0.9f, 0.02f, 0.9f);
        [SerializeField] private Vector3 _fullScale = new Vector3(0.9f, 0.25f, 0.9f);

        public TroughType Type => _type;
        public float CurrentAmount => _currentAmount;
        public float FillRatio => Mathf.Clamp01(_currentAmount / _maxCapacity);
        public bool IsEmpty => _currentAmount <= 0.1f;

        public event Action<float> OnAmountChanged;

        private void Start()
        {
            UpdateVisuals();
        }

        private void OnTriggerStay(Collider other)
        {
            if (IsEmpty) return;

            // Détecte une poule venue se nourrir ou boire
            if (other.TryGetComponent<IWellbeing>(out var chicken))
            {
                float amountToConsume = _consumptionRatePerChicken * Time.deltaTime;
                float consumed = Mathf.Min(_currentAmount, amountToConsume);

                _currentAmount -= consumed;

                if (_type == TroughType.Food)
                {
                    chicken.Feed(consumed * 1.5f);
                }
                else
                {
                    chicken.Water(consumed * 1.5f);
                }

                UpdateVisuals();
                OnAmountChanged?.Invoke(_currentAmount);
            }
        }

        /// <summary>
        /// Rempli par un outil VR (godet de graines ou broc d'eau).
        /// </summary>
        public void Refill(float amount)
        {
            _currentAmount = Mathf.Clamp(_currentAmount + amount, 0f, _maxCapacity);
            UpdateVisuals();
            OnAmountChanged?.Invoke(_currentAmount);
        }

        private void UpdateVisuals()
        {
            if (_fillMeshTransform != null)
            {
                _fillMeshTransform.gameObject.SetActive(_currentAmount > 0.05f);
                _fillMeshTransform.localScale = Vector3.Lerp(_emptyScale, _fullScale, FillRatio);
            }
        }
    }
}
