using System;
using UnityEngine;

namespace FarmVR.Core
{
    public enum ProductQuality
    {
        Poor,        // Mauvaise qualité (animal négligé)
        Standard,    // Qualité normale
        Premium      // Haute qualité (animal comblé)
    }

    /// <summary>
    /// Contrat pour la gestion du bien-être animal.
    /// Respecte le principe de Ségrégation des Interfaces (SOLID - ISP).
    /// </summary>
    public interface IWellbeing
    {
        float Hunger { get; }
        float Thirst { get; }
        float Hygiene { get; }
        float Happiness { get; }
        ProductQuality CurrentQuality { get; }

        event Action<float> OnHungerChanged;
        event Action<float> OnThirstChanged;
        event Action<float> OnHygieneChanged;
        event Action<float> OnHappinessChanged;
        event Action<ProductQuality> OnQualityChanged;

        void Feed(float amount);
        void Water(float amount);
        void SetHygiene(float value);
    }
}
