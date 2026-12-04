using System;
using UnityEngine;
using FarmVR.Core;

namespace FarmVR.Products
{
    /// <summary>
    /// Représente un œuf produit passivement par une poule.
    /// Gère sa physique VR stable, sa qualité et ses interactions.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    [DisallowMultipleComponent]
    public class EggItem : MonoBehaviour
    {
        [Header("--- Propriétés de l'œuf ---")]
        [SerializeField] private ProductQuality _quality = ProductQuality.Standard;
        [SerializeField] private float _baseValue = 5f;

        [Header("--- Retour Visuel selon Qualité ---")]
        [Tooltip("Matériau ou variation de teinte selon le niveau de qualité")]
        [SerializeField] private MeshRenderer _meshRenderer;
        [SerializeField] private Color _poorColor = new Color(0.85f, 0.85f, 0.75f);
        [SerializeField] private Color _standardColor = new Color(0.95f, 0.85f, 0.7f);
        [SerializeField] private Color _premiumColor = new Color(1.0f, 0.92f, 0.65f); // Doré / éclatant

        private Rigidbody _rigidbody;
        private Collider _collider;
        private bool _isCollected = false;

        public ProductQuality Quality => _quality;
        public float SaleValue => CalculateValue();
        public bool IsCollected => _isCollected;

        public event Action<EggItem> OnCollected;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            ConfigurePhysics();
        }

        private void ConfigurePhysics()
        {
            // Paramètres physiques optimisés VR pour éviter que l'œuf ne roule à l'infini ou traverse le sol
            _rigidbody.mass = 0.1f;
            _rigidbody.linearDamping = 1.0f; // Freine le roulement
            _rigidbody.angularDamping = 1.5f;
            _rigidbody.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;

            // Création d'un matériau physique à faible rebond
            PhysicsMaterial eggPhysMat = new PhysicsMaterial("EggPhysicMaterial")
            {
                bounciness = 0.05f,
                dynamicFriction = 0.8f,
                staticFriction = 0.9f,
                bounceCombine = PhysicsMaterialCombine.Minimum,
                frictionCombine = PhysicsMaterialCombine.Maximum
            };
            _collider.material = eggPhysMat;
        }

        /// <summary>
        /// Initialise l'œuf lors de l'instanciation dynamique par la poule.
        /// </summary>
        public void Initialize(ProductQuality quality)
        {
            _quality = quality;
            ApplyQualityVisuals();
        }

        private void ApplyQualityVisuals()
        {
            if (_meshRenderer != null)
            {
                MaterialPropertyBlock propBlock = new MaterialPropertyBlock();
                _meshRenderer.GetPropertyBlock(propBlock);

                Color targetColor = _quality switch
                {
                    ProductQuality.Premium => _premiumColor,
                    ProductQuality.Poor => _poorColor,
                    _ => _standardColor
                };

                propBlock.SetColor("_BaseColor", targetColor);
                _meshRenderer.SetPropertyBlock(propBlock);
            }
        }

        private float CalculateValue()
        {
            return _quality switch
            {
                ProductQuality.Premium => _baseValue * 2.0f,
                ProductQuality.Poor => _baseValue * 0.5f,
                _ => _baseValue
            };
        }

        /// <summary>
        /// Appelé lors de la collecte VR (dans un panier ou par la main du joueur).
        /// </summary>
        public void Collect()
        {
            if (_isCollected) return;

            _isCollected = true;
            OnCollected?.Invoke(this);
            Debug.Log($"[EggItem] Œuf collecté ! Qualité: {_quality}, Valeur: {SaleValue} pièces.");
        }
    }
}
