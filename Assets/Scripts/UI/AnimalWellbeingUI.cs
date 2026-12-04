using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FarmVR.Core;

namespace FarmVR.UI
{
    /// <summary>
    /// Affiche les jauges de bien-être en World-Space au-dessus de l'animal.
    /// Inclut un comportement Billboard optimisé pour la VR (oriente l'UI vers le casque).
    /// </summary>
    [DisallowMultipleComponent]
    public class AnimalWellbeingUI : MonoBehaviour
    {
        [Header("--- Références aux Jauges (UI Sliders ou Images) ---")]
        [SerializeField] private Slider _hungerSlider;
        [SerializeField] private Slider _thirstSlider;
        [SerializeField] private Slider _happinessSlider;
        [SerializeField] private TextMeshProUGUI _qualityText;

        [Header("--- Paramètres Billboard VR ---")]
        [Tooltip("Si vrai, l'UI s'oriente automatiquement vers la caméra VR principale")]
        [SerializeField] private bool _enableBillboard = true;
        [SerializeField] private bool _lockYAxis = true;

        private IWellbeing _wellbeing;
        private Camera _vrCamera;

        private void Awake()
        {
            _wellbeing = GetComponentInParent<IWellbeing>();
            _vrCamera = Camera.main;
        }

        private void OnEnable()
        {
            if (_wellbeing != null)
            {
                _wellbeing.OnHungerChanged += UpdateHunger;
                _wellbeing.OnThirstChanged += UpdateThirst;
                _wellbeing.OnHappinessChanged += UpdateHappiness;
                _wellbeing.OnQualityChanged += UpdateQuality;

                // Initialisation des valeurs
                UpdateHunger(_wellbeing.Hunger);
                UpdateThirst(_wellbeing.Thirst);
                UpdateHappiness(_wellbeing.Happiness);
                UpdateQuality(_wellbeing.CurrentQuality);
            }
        }

        private void OnDisable()
        {
            if (_wellbeing != null)
            {
                _wellbeing.OnHungerChanged -= UpdateHunger;
                _wellbeing.OnThirstChanged -= UpdateThirst;
                _wellbeing.OnHappinessChanged -= UpdateHappiness;
                _wellbeing.OnQualityChanged -= UpdateQuality;
            }
        }

        private void LateUpdate()
        {
            if (_enableBillboard)
            {
                ApplyBillboard();
            }
        }

        private void ApplyBillboard()
        {
            if (_vrCamera == null)
            {
                _vrCamera = Camera.main;
                if (_vrCamera == null) return;
            }

            Vector3 directionToCamera = _vrCamera.transform.position - transform.position;

            if (_lockYAxis)
            {
                directionToCamera.y = 0; // Empêche l'inclinaison verticale pour une lecture plus confortable
            }

            if (directionToCamera.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(-directionToCamera);
            }
        }

        private void UpdateHunger(float value)
        {
            if (_hungerSlider != null) _hungerSlider.value = value / 100f;
        }

        private void UpdateThirst(float value)
        {
            if (_thirstSlider != null) _thirstSlider.value = value / 100f;
        }

        private void UpdateHappiness(float value)
        {
            if (_happinessSlider != null) _happinessSlider.value = value / 100f;
        }

        private void UpdateQuality(ProductQuality quality)
        {
            if (_qualityText != null)
            {
                _qualityText.text = quality switch
                {
                    ProductQuality.Premium => "<color=#FFD700>★ Premium</color>",
                    ProductQuality.Standard => "<color=#FFFFFF>Standard</color>",
                    ProductQuality.Poor => "<color=#A0A0A0>Médiocre</color>",
                    _ => ""
                };
            }
        }
    }
}
