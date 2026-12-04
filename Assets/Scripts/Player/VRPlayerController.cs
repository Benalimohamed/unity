using UnityEngine;
using UnityEngine.InputSystem;
using FarmVR.Core;
using FarmVR.Products;
using FarmVR.VR;

namespace FarmVR.Player
{
    /// <summary>
    /// Gère la représentation de l'utilisateur en Réalité Virtuelle (AA3 - C1 à C5).
    /// Assure le suivi 6DoF de la tête et des mains, la saisie naturelle des outils
    /// et la cohérence de l'échelle humaine (1:1).
    /// </summary>
    public class VRPlayerController : MonoBehaviour
    {
        [Header("--- Repères 6DoF VR ---")]
        [SerializeField] private Transform _headTransform;
        [SerializeField] private Transform _leftHandTransform;
        [SerializeField] private Transform _rightHandTransform;

        [Header("--- Visuels des Mains (AA3-C5 Représentation Humanoïde) ---")]
        [SerializeField] private GameObject _leftHandModel;
        [SerializeField] private GameObject _rightHandModel;

        [Header("--- Paramètres de Saisie VR (AA3-C3) ---")]
        [SerializeField] private float _grabRadius = 0.2f;
        [SerializeField] private LayerMask _interactableLayers = ~0;

        // Outils ou objets actuellement tenus dans chaque main
        private GameObject _heldLeft = null;
        private GameObject _heldRight = null;
        private IVRTool _toolLeft = null;
        private IVRTool _toolRight = null;

        private void Update()
        {
            HandleVRInputs();
        }

        private void HandleVRInputs()
        {
            // Vérification des contrôleurs VR via le New Input System spatial
            // Main Droite (Main principale d'action)
            CheckHandInteraction(_rightHandTransform, ref _heldRight, ref _toolRight, isRightHand: true);

            // Main Gauche (Main secondaire / Panier)
            CheckHandInteraction(_leftHandTransform, ref _heldLeft, ref _toolLeft, isRightHand: false);
        }

        private void CheckHandInteraction(Transform hand, ref GameObject heldObj, ref IVRTool heldTool, bool isRightHand)
        {
            if (hand == null) return;

            // Détection des entrées VR génériques du New Input System
            bool gripPressed = false;
            bool triggerPressed = false;

            var gamepad = Gamepad.current; // Fallback manette/simulateur
            if (gamepad != null)
            {
                gripPressed = isRightHand ? gamepad.rightShoulder.isPressed : gamepad.leftShoulder.isPressed;
                triggerPressed = isRightHand ? gamepad.rightTrigger.isPressed : gamepad.leftTrigger.isPressed;
            }

            // Gestion de la saisie (Grip)
            if (gripPressed)
            {
                if (heldObj == null)
                {
                    TryGrabWithHand(hand, ref heldObj, ref heldTool);
                }
            }
            else
            {
                if (heldObj != null)
                {
                    ReleaseHand(ref heldObj, ref heldTool);
                }
            }

            // Gestion de l'action de l'outil (Trigger)
            if (triggerPressed && heldTool != null)
            {
                heldTool.OnActivateTool();
            }
        }

        private void TryGrabWithHand(Transform hand, ref GameObject heldObj, ref IVRTool heldTool)
        {
            Collider[] colliders = Physics.OverlapSphere(hand.position, _grabRadius, _interactableLayers);
            foreach (var col in colliders)
            {
                // 1. Outil VR
                var tool = col.GetComponentInParent<IVRTool>();
                if (tool != null)
                {
                    heldObj = tool.ToolTransform.gameObject;
                    heldTool = tool;

                    AttachToHand(heldObj, hand);
                    heldTool.OnGrabbed(hand);
                    return;
                }

                // 2. Œuf
                var egg = col.GetComponentInParent<EggItem>();
                if (egg != null && !egg.IsCollected)
                {
                    heldObj = egg.gameObject;
                    AttachToHand(heldObj, hand);
                    return;
                }

                // 3. Panier
                var basket = col.GetComponentInParent<EggCollectionBasket>();
                if (basket != null)
                {
                    heldObj = basket.gameObject;
                    AttachToHand(heldObj, hand);
                    return;
                }
            }
        }

        private void AttachToHand(GameObject obj, Transform hand)
        {
            if (obj.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
            }

            obj.transform.SetParent(hand);
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localRotation = Quaternion.identity;
        }

        private void ReleaseHand(ref GameObject heldObj, ref IVRTool heldTool)
        {
            if (heldTool != null)
            {
                heldTool.OnReleased();
                heldTool = null;
            }

            if (heldObj != null)
            {
                if (heldObj.TryGetComponent<Rigidbody>(out var rb))
                {
                    rb.isKinematic = false;
                }
                heldObj.transform.SetParent(null);
                heldObj = null;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_leftHandTransform != null)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawWireSphere(_leftHandTransform.position, _grabRadius);
            }
            if (_rightHandTransform != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(_rightHandTransform.position, _grabRadius);
            }
        }
    }
}
