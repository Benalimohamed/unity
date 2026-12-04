using System;
using UnityEngine;
using FarmVR.Core;

namespace FarmVR.Animals
{
    /// <summary>
    /// Gère les besoins vitaux et le bonheur de l'animal selon les principes SOLID.
    /// Responsabilité unique : Suivi des statistiques physiologiques et calcul de la qualité des produits.
    /// </summary>
    [DisallowMultipleComponent]
    public class AnimalWellbeing : MonoBehaviour, IWellbeing
    {
        [Header("--- États de base (0 à 100) ---")]
        [SerializeField, Range(0f, 100f)] private float _hunger = 100f;
        [SerializeField, Range(0f, 100f)] private float _thirst = 100f;
        [SerializeField, Range(0f, 100f)] private float _hygiene = 100f;
        [SerializeField, Range(0f, 100f)] private float _happiness = 100f;

        [Header("--- Taux de diminution (unités / seconde) ---")]
        [SerializeField, Min(0f)] private float _hungerDecayRate = 0.8f;
        [SerializeField, Min(0f)] private float _thirstDecayRate = 1.2f;

        [Header("--- Seuils de Qualité du Produit ---")]
        [SerializeField] private float _premiumThreshold = 80f;
        [SerializeField] private float _standardThreshold = 40f;

        private ProductQuality _currentQuality = ProductQuality.Premium;

        // Propriétés publiques de l'interface IWellbeing
        public float Hunger => _hunger;
        public float Thirst => _thirst;
        public float Hygiene => _hygiene;
        public float Happiness => _happiness;
        public ProductQuality CurrentQuality => _currentQuality;

        // Événements découplés (Pattern Observateur)
        public event Action<float> OnHungerChanged;
        public event Action<float> OnThirstChanged;
        public event Action<float> OnHygieneChanged;
        public event Action<float> OnHappinessChanged;
        public event Action<ProductQuality> OnQualityChanged;

        private void Start()
        {
            RecalculateHappiness();
        }

        private void Update()
        {
            DecayNeeds(Time.deltaTime);
        }

        /// <summary>
        /// Réduction continue des besoins au cours du temps.
        /// </summary>
        private void DecayNeeds(float deltaTime)
        {
            if (_hunger > 0f)
            {
                _hunger = Mathf.Max(0f, _hunger - (_hungerDecayRate * deltaTime));
                OnHungerChanged?.Invoke(_hunger);
            }

            if (_thirst > 0f)
            {
                _thirst = Mathf.Max(0f, _thirst - (_thirstDecayRate * deltaTime));
                OnThirstChanged?.Invoke(_thirst);
            }

            RecalculateHappiness();
        }

        /// <summary>
        /// Calcule le bonheur comme une moyenne pondérée : Faim (40%), Soif (40%), Hygiène (20%).
        /// Met également à jour la qualité du produit si nécessaire.
        /// </summary>
        private void RecalculateHappiness()
        {
            float previousHappiness = _happiness;
            _happiness = (_hunger * 0.4f) + (_thirst * 0.4f) + (_hygiene * 0.2f);
            _happiness = Mathf.Clamp(_happiness, 0f, 100f);

            if (!Mathf.Approximately(previousHappiness, _happiness))
            {
                OnHappinessChanged?.Invoke(_happiness);
            }

            EvaluateProductQuality();
        }

        private void EvaluateProductQuality()
        {
            ProductQuality newQuality;
            if (_happiness >= _premiumThreshold)
                newQuality = ProductQuality.Premium;
            else if (_happiness >= _standardThreshold)
                newQuality = ProductQuality.Standard;
            else
                newQuality = ProductQuality.Poor;

            if (newQuality != _currentQuality)
            {
                _currentQuality = newQuality;
                OnQualityChanged?.Invoke(_currentQuality);
            }
        }

        public void Feed(float amount)
        {
            if (amount <= 0f) return;
            _hunger = Mathf.Clamp(_hunger + amount, 0f, 100f);
            OnHungerChanged?.Invoke(_hunger);
            RecalculateHappiness();
        }

        public void Water(float amount)
        {
            if (amount <= 0f) return;
            _thirst = Mathf.Clamp(_thirst + amount, 0f, 100f);
            OnThirstChanged?.Invoke(_thirst);
            RecalculateHappiness();
        }

        public void SetHygiene(float value)
        {
            _hygiene = Mathf.Clamp(value, 0f, 100f);
            OnHygieneChanged?.Invoke(_hygiene);
            RecalculateHappiness();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            _hunger = Mathf.Clamp(_hunger, 0f, 100f);
            _thirst = Mathf.Clamp(_thirst, 0f, 100f);
            _hygiene = Mathf.Clamp(_hygiene, 0f, 100f);
            RecalculateHappiness();
        }
#endif
    }
}
