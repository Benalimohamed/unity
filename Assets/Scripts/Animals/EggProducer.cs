using System;
using UnityEngine;
using FarmVR.Core;
using FarmVR.Products;
using FarmVR.Pen;

namespace FarmVR.Animals
{
    /// <summary>
    /// Gère la ponte passive des œufs par la poule.
    /// La fréquence et la qualité de la ponte dépendent directement du bien-être (AnimalWellbeing).
    /// </summary>
    [RequireComponent(typeof(AnimalWellbeing))]
    [DisallowMultipleComponent]
    public class EggProducer : MonoBehaviour
    {
        [Header("--- Préfabriqué & Points d'Apparition ---")]
        [Tooltip("Prefab contenant le composant EggItem")]
        [SerializeField] private GameObject _eggPrefab;
        [Tooltip("Point d'apparition sous la poule si aucun nid n'est utilisé")]
        [SerializeField] private Transform _groundSpawnPoint;

        [Header("--- Paramètres du Cycle de Ponte ---")]
        [SerializeField, Min(5f)] private float _minLayInterval = 25f; // Secondes (calibré pour démo/test)
        [SerializeField, Min(10f)] private float _maxLayInterval = 50f;
        [SerializeField, Range(0f, 100f)] private float _minHappinessToLay = 40f;
        [SerializeField, Range(0f, 100f)] private float _minHungerToLay = 30f;

        [Header("--- Référence Optionnelle au Nid ---")]
        [Tooltip("Nid attitré ou détecté pour la ponte")]
        [SerializeField] private ChickenNest _assignedNest;

        [Header("--- Effets (Audio & Particules) ---")]
        [SerializeField] private ParticleSystem _layParticleEffect;
        [SerializeField] private AudioClip _layAudioClip;

        private AnimalWellbeing _wellbeing;
        private AudioSource _audioSource;
        private float _currentLayTimer;
        private float _targetInterval;

        public event Action<EggItem> OnEggLaid;

        private void Awake()
        {
            _wellbeing = GetComponent<AnimalWellbeing>();
            _audioSource = GetComponent<AudioSource>();
            ResetTimer();
        }

        private void Update()
        {
            HandleLayingCycle(Time.deltaTime);
        }

        private void ResetTimer()
        {
            _currentLayTimer = 0f;
            _targetInterval = UnityEngine.Random.Range(_minLayInterval, _maxLayInterval);
        }

        private void HandleLayingCycle(float deltaTime)
        {
            if (_wellbeing == null || _eggPrefab == null) return;

            // La poule ne prépare un œuf que si elle n'est pas affamée et a un minimum de bien-être
            if (_wellbeing.Hunger >= _minHungerToLay && _wellbeing.Happiness >= _minHappinessToLay)
            {
                _currentLayTimer += deltaTime;

                if (_currentLayTimer >= _targetInterval)
                {
                    TryLayEgg();
                    ResetTimer();
                }
            }
        }

        /// <summary>
        /// Tente d'instancier un œuf soit dans un nid disponible, soit au sol.
        /// </summary>
        public void TryLayEgg()
        {
            Vector3 spawnPosition;
            Quaternion spawnRotation = Quaternion.Euler(UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f), 0f);

            // Vérifie si un nid avec de la place est assigné ou à proximité
            if (_assignedNest != null && _assignedNest.CanReceiveEgg)
            {
                // Léger décalage aléatoire dans le nid pour un rendu naturel
                Vector2 randomOffset = UnityEngine.Random.insideUnitCircle * 0.08f;
                spawnPosition = _assignedNest.EggSpawnPoint.position + new Vector3(randomOffset.x, 0.02f, randomOffset.y);
            }
            else
            {
                spawnPosition = _groundSpawnPoint != null ? _groundSpawnPoint.position : transform.position + Vector3.up * 0.05f;
            }

            // Instanciation dynamique maîtrisée
            GameObject eggObj = Instantiate(_eggPrefab, spawnPosition, spawnRotation);

            if (eggObj.TryGetComponent<EggItem>(out var eggItem))
            {
                // Transmission de la qualité issue du bien-être de la poule
                eggItem.Initialize(_wellbeing.CurrentQuality);

                if (_assignedNest != null && _assignedNest.CanReceiveEgg)
                {
                    _assignedNest.RegisterEgg(eggItem);
                }

                OnEggLaid?.Invoke(eggItem);
            }

            PlayFeedbackEffects(spawnPosition);
            Debug.Log($"[EggProducer] Ponte réussie ! Qualité : {_wellbeing.CurrentQuality}");
        }

        private void PlayFeedbackEffects(Vector3 position)
        {
            if (_layParticleEffect != null)
            {
                _layParticleEffect.transform.position = position;
                _layParticleEffect.Play();
            }

            if (_audioSource != null && _layAudioClip != null)
            {
                _audioSource.PlayOneShot(_layAudioClip);
            }
        }

        public void SetAssignedNest(ChickenNest nest)
        {
            _assignedNest = nest;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Détection automatique du nid quand la poule y entre
            if (other.TryGetComponent<ChickenNest>(out var nest))
            {
                SetAssignedNest(nest);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<ChickenNest>(out var nest) && _assignedNest == nest)
            {
                SetAssignedNest(null);
            }
        }
    }
}
