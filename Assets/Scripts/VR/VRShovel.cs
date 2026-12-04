using System;
using UnityEngine;
using FarmVR.Core;
using FarmVR.Pen;

namespace FarmVR.VR
{
    /// <summary>
    /// Outil VR : Pelle ou balai pour nettoyer le poulailler et remonter la jauge d'hygiène.
    /// Répond au pilier 'Gestion des enclos (hygiène, placement modulaire)'.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class VRShovel : MonoBehaviour, IVRTool
    {
        [Header("--- Paramètres de Nettoyage ---")]
        [SerializeField, Min(1f)] private float _cleaningPower = 20f; // Hygiène rendue par coup
        [SerializeField, Min(0.2f)] private float _sweepCooldown = 0.6f;

        [Header("--- Retours (Audio & Particules) ---")]
        [SerializeField] private ParticleSystem _dustParticles;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _sweepSound;

        private Rigidbody _rigidbody;
        private bool _isHeld = false;
        private float _lastSweepTime = -10f;
        private PenHygiene _currentPen;

        public bool IsHeld => _isHeld;
        public Transform ToolTransform => transform;

        public event Action OnSweep;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            ConfigurePhysics();
        }

        private void ConfigurePhysics()
        {
            _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.mass = 1.0f;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PenHygiene>(out var pen))
            {
                _currentPen = pen;
            }

            // Détection de déchet ou déjection directe
            if (other.CompareTag("Dirt") || other.name.Contains("Dirt") || other.name.Contains("Waste"))
            {
                Destroy(other.gameObject);
                PerformClean();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<PenHygiene>(out var pen) && _currentPen == pen)
            {
                _currentPen = null;
            }
        }

        /// <summary>
        /// Déclenché au contact du sol de l'enclos ou par action VR.
        /// </summary>
        public void PerformClean()
        {
            if (Time.time < _lastSweepTime + _sweepCooldown) return;
            _lastSweepTime = Time.time;

            if (_currentPen != null)
            {
                _currentPen.Clean(_cleaningPower);
            }

            if (_dustParticles != null)
            {
                _dustParticles.Play();
            }

            if (_audioSource != null && _sweepSound != null)
            {
                _audioSource.PlayOneShot(_sweepSound);
            }

            OnSweep?.Invoke();
            Debug.Log("[VRShovel] Poulailler nettoyé !");
        }

        #region Implémentation IVRTool
        public void OnGrabbed(Transform interactor)
        {
            _isHeld = true;
        }

        public void OnReleased()
        {
            _isHeld = false;
        }

        public void OnActivateTool()
        {
            PerformClean();
        }

        public void OnDeactivateTool()
        {
        }
        #endregion
    }
}
