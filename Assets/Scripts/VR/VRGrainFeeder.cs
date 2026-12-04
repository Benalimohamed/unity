using System;
using UnityEngine;
using FarmVR.Core;
using FarmVR.Pen;

namespace FarmVR.VR
{
    /// <summary>
    /// Outil VR : Godet / pelle à grains pour nourrir activement les poules.
    /// Déverse les graines dans la mangeoire lorsque le joueur l'incline en VR.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class VRGrainFeeder : MonoBehaviour, IVRTool
    {
        [Header("--- Paramètres de Distribution ---")]
        [SerializeField, Min(1f)] private float _capacity = 30f;
        [SerializeField] private float _currentSeeds = 30f;
        [SerializeField, Min(1f)] private float _pourRate = 8f; // Graines versées / sec
        [SerializeField, Range(30f, 90f)] private float _pourAngleThreshold = 55f;

        [Header("--- Effets (Particules & Son) ---")]
        [SerializeField] private ParticleSystem _grainParticles;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _pourSound;

        private Rigidbody _rigidbody;
        private bool _isHeld = false;
        private ChickenTrough _targetTrough;

        public bool IsHeld => _isHeld;
        public Transform ToolTransform => transform;
        public float FillRatio => Mathf.Clamp01(_currentSeeds / _capacity);
        public bool IsEmpty => _currentSeeds <= 0.1f;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            ConfigurePhysics();
        }

        private void ConfigurePhysics()
        {
            _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.mass = 0.5f;
            _rigidbody.linearDamping = 0.5f;
            _rigidbody.angularDamping = 0.5f;
        }

        private void Update()
        {
            if (ShouldPour())
            {
                PourGrains(Time.deltaTime);
            }
            else
            {
                StopPouringEffects();
            }
        }

        private bool ShouldPour()
        {
            if (IsEmpty) return false;

            // Vérifie l'inclinaison de l'outil (si tourné vers le bas)
            float tiltAngle = Vector3.Angle(transform.up, Vector3.up);
            return tiltAngle >= _pourAngleThreshold;
        }

        private void PourGrains(float deltaTime)
        {
            float amountToPour = Mathf.Min(_currentSeeds, _pourRate * deltaTime);
            _currentSeeds -= amountToPour;

            if (_grainParticles != null && !_grainParticles.isPlaying)
            {
                _grainParticles.Play();
            }

            if (_audioSource != null && _pourSound != null && !_audioSource.isPlaying)
            {
                _audioSource.clip = _pourSound;
                _audioSource.loop = true;
                _audioSource.Play();
            }

            // Si le godet est incliné au-dessus d'une mangeoire
            if (_targetTrough != null && _targetTrough.Type == TroughType.Food)
            {
                _targetTrough.Refill(amountToPour);
            }
        }

        private void StopPouringEffects()
        {
            if (_grainParticles != null && _grainParticles.isPlaying)
            {
                _grainParticles.Stop();
            }

            if (_audioSource != null && _audioSource.isPlaying)
            {
                _audioSource.Stop();
            }
        }

        public void Refill(float amount)
        {
            _currentSeeds = Mathf.Clamp(_currentSeeds + amount, 0f, _capacity);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<ChickenTrough>(out var trough))
            {
                _targetTrough = trough;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<ChickenTrough>(out var trough) && _targetTrough == trough)
            {
                _targetTrough = null;
            }
        }

        #region Implémentation IVRTool
        public void OnGrabbed(Transform interactor)
        {
            _isHeld = true;
        }

        public void OnReleased()
        {
            _isHeld = false;
            StopPouringEffects();
        }

        public void OnActivateTool()
        {
        }

        public void OnDeactivateTool()
        {
        }
        #endregion
    }
}
