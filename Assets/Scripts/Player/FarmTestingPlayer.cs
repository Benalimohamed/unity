using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using FarmVR.Core;
using FarmVR.Products;
using FarmVR.VR;
using FarmVR.Pen;
using FarmVR.Animals;

namespace FarmVR.Player
{
    /// <summary>
    /// Contrôleur de joueur ultra-simplifié avec :
    /// - 4 BOUTONS D'ACTIONS RAPIDES À L'ÉCRAN (Nourrir, Nettoyer, Récolter, Faire pondre)
    /// - RACCOURCIS CLAVIER (Touches 1, 2, 3, 4 et T pour téléportation)
    /// - AIMANT AUTOMATIQUE DE PROXIMITÉ (les œufs proches sont ramassés tout seuls)
    /// - Visée assistée sans effort et sans frustration
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FarmTestingPlayer : MonoBehaviour
    {
        [Header("--- Déplacement Fluide ---")]
        [SerializeField] private float _walkSpeed = 5.5f;
        [SerializeField] private float _sprintSpeed = 9.0f;
        [SerializeField] private float _jumpHeight = 1.4f;
        [SerializeField] private float _gravity = -18.0f;
        [SerializeField] private float _mouseSensitivity = 0.15f;
        [SerializeField] private Camera _playerCamera;

        [Header("--- Assistance & Aimant ---")]
        [SerializeField] private float _interactionDistance = 5.0f;
        [SerializeField] private float _aimAssistRadius = 0.45f;
        [SerializeField] private float _autoPickupRadius = 2.2f; // Ramasse automatiquement si on passe à côté d'un œuf
        [SerializeField] private Transform _holdPosition;

        private CharacterController _characterController;
        private float _verticalRotation = 0f;
        private float _verticalVelocity = 0f;
        private bool _isCrouching = false;
        private float _normalHeight = 1.8f;
        private float _crouchHeight = 1.0f;

        // Objets tenus
        private GameObject _heldObject = null;
        private IVRTool _heldTool = null;
        private EggCollectionBasket _heldBasket = null;
        private readonly List<Collider> _heldColliders = new List<Collider>();

        // Cible visée
        private GameObject _targetInteractable = null;
        private string _hoverPrompt = "";
        private string _actionPrompt = "";
        private bool _isHoveringInteractable = false;

        // Téléportation rapide
        private int _teleportIndex = 0;
        private readonly Vector3[] _teleportSpots = new Vector3[]
        {
            new Vector3(4f, 1f, -3.5f),   // Vue globale devant la table d'outils
            new Vector3(-2f, 1f, 1.2f),   // Devant les nids de poules
            new Vector3(2f, 1f, 0.5f)     // Devant les mangeoires
        };

        // Message de confirmation d'action rapide
        private string _statusMessage = "Prêt ! Utilisez les boutons en haut à droite ou les touches 1, 2, 3, 4.";
        private float _statusTimer = 4.0f;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            if (_playerCamera == null)
            {
                _playerCamera = GetComponentInChildren<Camera>();
            }
            if (_characterController != null)
            {
                _normalHeight = _characterController.height;
            }
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None; // Curseur déverrouillé par défaut pour cliquer sur les boutons
            Cursor.visible = true;
        }

        private void Update()
        {
            HandleMovement();
            HandleMouseLook();
            HandleQuickShortcuts();
            CheckAutoMagnetProximity();
            UpdateSmartTargeting();
            HandleInteractionInputs();

            if (_statusTimer > 0f)
            {
                _statusTimer -= Time.deltaTime;
            }
        }

        #region Raccourcis Rapides 1, 2, 3, 4 et T
        private void HandleQuickShortcuts()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            // Touche 1 : Nourrir les poules
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                QuickActionFeed();
            }

            // Touche 2 : Nettoyer le poulailler
            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                QuickActionClean();
            }

            // Touche 3 : Récolter tous les œufs
            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                QuickActionCollectAllEggs();
            }

            // Touche 4 : Forcer la ponte d'un œuf immédiatement
            if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame)
            {
                QuickActionSpawnEgg();
            }

            // Touche T : Téléportation rapide vers le point suivant
            if (keyboard.tKey.wasPressedThisFrame)
            {
                QuickActionTeleportNext();
            }
        }

        public void QuickActionFeed()
        {
            var troughs = GameObject.FindObjectsByType<ChickenTrough>(FindObjectsSortMode.None);
            bool fed = false;
            foreach (var t in troughs)
            {
                if (t.Type == TroughType.Food)
                {
                    t.Refill(60f);
                    fed = true;
                }
            }

            // Nourrit également directement les poules
            var chickens = GameObject.FindObjectsByType<AnimalWellbeing>(FindObjectsSortMode.None);
            foreach (var c in chickens)
            {
                c.Feed(35f);
                c.Water(25f);
            }

            ShowStatus("🌾 Mangeoire remplie et poules nourries avec succès !");
        }

        public void QuickActionClean()
        {
            var pens = GameObject.FindObjectsByType<PenHygiene>(FindObjectsSortMode.None);
            foreach (var p in pens)
            {
                p.Clean(100f);
            }

            ShowStatus("🧹 Poulailler 100% propre ! Hygiène rétablie au maximum.");
        }

        public void QuickActionCollectAllEggs()
        {
            var allEggs = GameObject.FindObjectsByType<EggItem>(FindObjectsSortMode.None);
            var basket = GameObject.FindObjectOfType<EggCollectionBasket>();

            int count = 0;
            float totalValue = 0f;

            foreach (var egg in allEggs)
            {
                if (!egg.IsCollected)
                {
                    totalValue += egg.SaleValue;
                    if (basket != null)
                    {
                        basket.AddEggToBasket(egg);
                    }
                    else
                    {
                        egg.Collect();
                    }
                    count++;
                }
            }

            if (count > 0)
            {
                ShowStatus($"🥚 Récolte terminée : {count} œufs ramassés pour une valeur de {totalValue}€ !");
            }
            else
            {
                ShowStatus("🥚 Aucun œuf prêt à être récolté pour le moment. (Appuyez sur 4 pour faire pondre)");
            }
        }

        public void QuickActionSpawnEgg()
        {
            var producers = GameObject.FindObjectsByType<EggProducer>(FindObjectsSortMode.None);
            if (producers != null && producers.Length > 0)
            {
                var randomProducer = producers[UnityEngine.Random.Range(0, producers.Length)];
                randomProducer.TryLayEgg();
                ShowStatus("🐔 Une poule vient de pondre un œuf tout frais dans son nid !");
            }
            else
            {
                ShowStatus("Aucune poule trouvée.");
            }
        }

        public void QuickActionTeleportNext()
        {
            _teleportIndex = (_teleportIndex + 1) % _teleportSpots.Length;
            _characterController.enabled = false;
            transform.position = _teleportSpots[_teleportIndex];
            _characterController.enabled = true;

            string spotName = _teleportIndex switch
            {
                0 => "Vue générale / Table d'outils",
                1 => "Devant les nids",
                _ => "Devant la mangeoire"
            };
            ShowStatus($"⚡ Téléporté : {spotName}");
        }

        private void ShowStatus(string msg)
        {
            _statusMessage = msg;
            _statusTimer = 3.5f;
            Debug.Log($"[Farm] {msg}");
        }
        #endregion

        #region Aimant de Proximité Automatique
        private void CheckAutoMagnetProximity()
        {
            // Si on marche tout près d'un œuf, on l'aspire automatiquement
            Collider[] colliders = Physics.OverlapSphere(transform.position, _autoPickupRadius);
            foreach (var col in colliders)
            {
                var egg = col.GetComponentInParent<EggItem>();
                if (egg != null && !egg.IsCollected)
                {
                    // Si on porte le panier -> direct au panier
                    if (_heldBasket != null && !_heldBasket.IsFull)
                    {
                        _heldBasket.AddEggToBasket(egg);
                        ShowStatus($"🥚 Œuf aspiré dans le panier ({egg.Quality}) !");
                        return;
                    }
                }
            }
        }
        #endregion

        #region Déplacement
        private void HandleMovement()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            bool isSprinting = keyboard.leftShiftKey.isPressed && !_isCrouching;
            float currentSpeed = isSprinting ? _sprintSpeed : _walkSpeed;

            _isCrouching = keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed;
            float targetHeight = _isCrouching ? _crouchHeight : _normalHeight;
            _characterController.height = Mathf.Lerp(_characterController.height, targetHeight, Time.deltaTime * 12f);

            float moveX = 0f;
            float moveZ = 0f;
            if (keyboard.wKey.isPressed || keyboard.zKey.isPressed || keyboard.upArrowKey.isPressed) moveZ += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) moveZ -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) moveX += 1f;
            if (keyboard.aKey.isPressed || keyboard.qKey.isPressed || keyboard.leftArrowKey.isPressed) moveX -= 1f;

            Vector3 move = (transform.right * moveX + transform.forward * moveZ).normalized;

            if (_characterController.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;

                if (keyboard.spaceKey.wasPressedThisFrame && !_isCrouching)
                {
                    _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                }
            }
            else
            {
                _verticalVelocity += _gravity * Time.deltaTime;
            }

            Vector3 velocity = move * currentSpeed;
            velocity.y = _verticalVelocity;

            _characterController.Move(velocity * Time.deltaTime);
        }

        private void HandleMouseLook()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;

            // Rotation de la caméra : uniquement si clic droit maintenu OU si curseur verrouillé
            bool canLook = Cursor.lockState == CursorLockMode.Locked || (mouse != null && mouse.rightButton.isPressed);

            if (mouse != null && canLook)
            {
                Vector2 mouseDelta = mouse.delta.ReadValue() * _mouseSensitivity;

                _verticalRotation -= mouseDelta.y;
                _verticalRotation = Mathf.Clamp(_verticalRotation, -85f, 85f);

                if (_playerCamera != null)
                {
                    _playerCamera.transform.localRotation = Quaternion.Euler(_verticalRotation, 0f, 0f);
                }
                transform.Rotate(Vector3.up * mouseDelta.x);
            }

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }
        #endregion

        #region Détection Assistée
        private void UpdateSmartTargeting()
        {
            _targetInteractable = null;
            _hoverPrompt = "";
            _actionPrompt = "";
            _isHoveringInteractable = false;

            if (_playerCamera == null) return;

            Ray ray = _playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            RaycastHit[] hits = Physics.SphereCastAll(ray, _aimAssistRadius, _interactionDistance);

            EggItem detectedEgg = null;
            IVRTool detectedTool = null;
            EggCollectionBasket detectedBasket = null;
            ChickenTrough detectedTrough = null;
            IWellbeing detectedChicken = null;

            float minEggDist = float.MaxValue;
            float minToolDist = float.MaxValue;

            foreach (var hit in hits)
            {
                if (_heldObject != null && (hit.collider.gameObject == _heldObject || hit.collider.transform.IsChildOf(_heldObject.transform)))
                    continue;

                var egg = hit.collider.GetComponentInParent<EggItem>();
                if (egg != null && !egg.IsCollected && hit.distance < minEggDist)
                {
                    detectedEgg = egg;
                    minEggDist = hit.distance;
                }

                var tool = hit.collider.GetComponentInParent<IVRTool>();
                if (tool != null && hit.distance < minToolDist)
                {
                    detectedTool = tool;
                    minToolDist = hit.distance;
                }

                var basket = hit.collider.GetComponentInParent<EggCollectionBasket>();
                if (basket != null && basket.gameObject != _heldObject)
                {
                    detectedBasket = basket;
                }

                var trough = hit.collider.GetComponentInParent<ChickenTrough>();
                if (trough != null)
                {
                    detectedTrough = trough;
                }

                var chicken = hit.collider.GetComponentInParent<IWellbeing>();
                if (chicken != null)
                {
                    detectedChicken = chicken;
                }
            }

            if (detectedEgg != null)
            {
                _targetInteractable = detectedEgg.gameObject;
                _isHoveringInteractable = true;
                _hoverPrompt = $"🥚 Œuf — <color=#FFD700>{detectedEgg.Quality} ({detectedEgg.SaleValue}€)</color>";
                _actionPrompt = (_heldBasket != null) ? "👉 [Clic Gauche ou E] Ranger dans le panier" : "👉 [Clic Gauche ou E] Prendre l'œuf";
                return;
            }

            if (detectedTool != null)
            {
                _targetInteractable = detectedTool.ToolTransform.gameObject;
                _isHoveringInteractable = true;
                string toolName = detectedTool.ToolTransform.name.Contains("Feeder") ? "Godet à Graines" : "Pelle de Nettoyage";
                _hoverPrompt = $"🛠️ {toolName}";
                _actionPrompt = "👉 [Clic Gauche ou E] Prendre l'outil";
                return;
            }

            if (detectedBasket != null)
            {
                _targetInteractable = detectedBasket.gameObject;
                _isHoveringInteractable = true;
                _hoverPrompt = $"🧺 Panier à Œufs ({detectedBasket.EggCount} œufs)";
                _actionPrompt = "👉 [Clic Gauche ou E] Prendre le panier";
                return;
            }

            if (detectedTrough != null)
            {
                _targetInteractable = detectedTrough.gameObject;
                _isHoveringInteractable = true;
                string typeName = detectedTrough.Type == TroughType.Food ? "Mangeoire à Grains" : "Abreuvoir d'Eau";
                _hoverPrompt = $"🌾 {typeName} ({Mathf.RoundToInt(detectedTrough.FillRatio * 100)}%)";
                if (_heldObject != null && _heldObject.name.Contains("Feeder"))
                    _actionPrompt = "👉 [Clic Droit ou E] Remplir";
                return;
            }

            if (detectedChicken != null)
            {
                _isHoveringInteractable = true;
                _hoverPrompt = $"🐔 Poule — Faim: {Mathf.RoundToInt(detectedChicken.Hunger)}% | Bonheur: {Mathf.RoundToInt(detectedChicken.Happiness)}%";
                return;
            }
        }
        #endregion

        #region Prise et Dépôt d'Objets
        private void HandleInteractionInputs()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse == null) return;

            bool interactPressed = mouse.leftButton.wasPressedThisFrame || (keyboard != null && keyboard.eKey.wasPressedThisFrame);
            bool dropPressed = (keyboard != null && keyboard.gKey.wasPressedThisFrame);

            if (dropPressed && _heldObject != null)
            {
                DropObject();
                return;
            }

            if (interactPressed)
            {
                ExecuteSmartInteraction();
            }

            bool isUsingTool = mouse.rightButton.isPressed || (keyboard != null && keyboard.eKey.isPressed);
            if (isUsingTool && _heldTool != null)
            {
                _heldTool.OnActivateTool();
                if (_heldObject != null && _heldObject.name.Contains("Feeder"))
                {
                    _heldObject.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
                }
            }
            else
            {
                if (_heldObject != null && _heldObject.name.Contains("Feeder"))
                {
                    _heldObject.transform.localRotation = Quaternion.identity;
                }
            }
        }

        private void ExecuteSmartInteraction()
        {
            if (_heldBasket != null && !_heldBasket.IsFull && _targetInteractable != null)
            {
                var targetEgg = _targetInteractable.GetComponentInParent<EggItem>();
                if (targetEgg != null && !targetEgg.IsCollected)
                {
                    _heldBasket.AddEggToBasket(targetEgg);
                    ShowStatus($"🥚 Œuf rangé au panier ({targetEgg.Quality}) !");
                    return;
                }
            }

            if (_heldObject == null && _targetInteractable != null)
            {
                Pickup(_targetInteractable);
                return;
            }

            if (_heldObject != null && _targetInteractable == null)
            {
                DropObject();
            }
        }

        private void Pickup(GameObject obj)
        {
            _heldObject = obj;

            _heldColliders.Clear();
            Collider[] cols = _heldObject.GetComponentsInChildren<Collider>();
            foreach (var c in cols)
            {
                if (c.enabled)
                {
                    _heldColliders.Add(c);
                    c.enabled = false;
                }
            }

            if (_heldObject.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
            }

            _heldTool = _heldObject.GetComponentInParent<IVRTool>();
            if (_heldTool != null)
            {
                _heldTool.OnGrabbed(transform);
            }

            _heldBasket = _heldObject.GetComponentInParent<EggCollectionBasket>();

            _heldObject.transform.SetParent(_holdPosition != null ? _holdPosition : _playerCamera.transform);
            _heldObject.transform.localPosition = new Vector3(0.35f, -0.28f, 0.65f);
            _heldObject.transform.localRotation = Quaternion.identity;

            ShowStatus($"Pris en main : {_heldObject.name} (Touche G pour poser)");
        }

        private void DropObject()
        {
            if (_heldObject == null) return;

            foreach (var c in _heldColliders)
            {
                if (c != null) c.enabled = true;
            }
            _heldColliders.Clear();

            if (_heldTool != null)
            {
                _heldTool.OnReleased();
                _heldTool = null;
            }

            _heldBasket = null;

            if (_heldObject.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = false;
            }

            _heldObject.transform.SetParent(null);
            _heldObject.transform.position = _playerCamera.transform.position + _playerCamera.transform.forward * 1.0f;
            _heldObject = null;
        }
        #endregion

        #region Interface OnGUI (Tableau de Bord & Boutons 1-Clic)
        private void OnGUI()
        {
            int screenWidth = Screen.width;
            int screenHeight = Screen.height;

            // 1. PANNEAU DE CONTRÔLE RAPIDE EN HAUT À DROITE (CLIQUABLE À LA SOURIS !)
            float panelWidth = 230f;
            float panelHeight = 220f;
            Rect panelRect = new Rect(screenWidth - panelWidth - 15f, 15f, panelWidth, panelHeight);
            DrawRect(panelRect, new Color(0.08f, 0.08f, 0.08f, 0.85f));

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };
            titleStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
            GUI.Label(new Rect(panelRect.x, panelRect.y + 6f, panelWidth, 20f), "⭐ ACTIONS RAPIDES (1-CLIC)", titleStyle);

            // Bouton 1 : Nourrir
            if (GUI.Button(new Rect(panelRect.x + 10f, panelRect.y + 30f, panelWidth - 20f, 32f), "🌾 [1] Nourrir les Poules"))
            {
                QuickActionFeed();
            }

            // Bouton 2 : Nettoyer
            if (GUI.Button(new Rect(panelRect.x + 10f, panelRect.y + 68f, panelWidth - 20f, 32f), "🧹 [2] Nettoyer Poulailler"))
            {
                QuickActionClean();
            }

            // Bouton 3 : Récolter Tout
            if (GUI.Button(new Rect(panelRect.x + 10f, panelRect.y + 106f, panelWidth - 20f, 32f), "🥚 [3] Récolter Tous les Œufs"))
            {
                QuickActionCollectAllEggs();
            }

            // Bouton 4 : Forcer la ponte
            if (GUI.Button(new Rect(panelRect.x + 10f, panelRect.y + 144f, panelWidth - 20f, 32f), "🐔 [4] Faire Pondre un Œuf"))
            {
                QuickActionSpawnEgg();
            }

            // Bouton 5 : Téléportation
            if (GUI.Button(new Rect(panelRect.x + 10f, panelRect.y + 180f, panelWidth - 20f, 26f), "⚡ [T] Téléportation Vue"))
            {
                QuickActionTeleportNext();
            }

            // 2. BANNIÈRE D'ÉTAT EN HAUT AU CENTRE
            if (_statusTimer > 0f)
            {
                float statusWidth = 560f;
                Rect statusRect = new Rect((screenWidth - statusWidth) / 2f, 15f, statusWidth, 40f);
                DrawRect(statusRect, new Color(0.1f, 0.5f, 0.2f, 0.9f));

                GUIStyle statusStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold
                };
                statusStyle.normal.textColor = Color.white;
                GUI.Label(statusRect, _statusMessage, statusStyle);
            }

            // 3. RÉTICULE CENTRAL
            Color reticleColor = _isHoveringInteractable ? new Color(0.2f, 1f, 0.4f, 0.95f) : new Color(1f, 1f, 1f, 0.7f);
            float dotSize = _isHoveringInteractable ? 10f : 5f;
            DrawRect(new Rect((screenWidth - dotSize) / 2f, (screenHeight - dotSize) / 2f, dotSize, dotSize), reticleColor);

            // 4. BANNIÈRE CONTEXTUELLE EN BAS
            if (!string.IsNullOrEmpty(_hoverPrompt) || !string.IsNullOrEmpty(_actionPrompt))
            {
                float bannerWidth = 520f;
                float bannerHeight = 65f;
                Rect bannerRect = new Rect((screenWidth - bannerWidth) / 2f, screenHeight - 105f, bannerWidth, bannerHeight);
                DrawRect(bannerRect, new Color(0.04f, 0.04f, 0.04f, 0.8f));

                GUIStyle hoverStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold
                };
                hoverStyle.normal.textColor = Color.white;

                GUIStyle actStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Bold
                };
                actStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);

                GUI.Label(new Rect(bannerRect.x, bannerRect.y + 5f, bannerWidth, 25f), _hoverPrompt, hoverStyle);
                GUI.Label(new Rect(bannerRect.x, bannerRect.y + 32f, bannerWidth, 25f), _actionPrompt, actStyle);
            }

            // 5. AIDE TOUCHES EN BAS À GAUCHE
            Rect helpRect = new Rect(15f, screenHeight - 95f, 280f, 80f);
            DrawRect(helpRect, new Color(0f, 0f, 0f, 0.6f));

            GUIStyle helpStyle = new GUIStyle(GUI.skin.label) { fontSize = 11 };
            helpStyle.normal.textColor = Color.white;
            string txt = "<b>AIDE RAPIDE :</b>\n" +
                         "• <b>Clic Droit maintenu</b> : Tourner la vue\n" +
                         "• <b>ZQSD</b> : Déplacement | <b>Shift</b> : Courir\n" +
                         "• <b>Clic Gauche</b> sur les boutons en haut à droite !";
            GUI.Label(new Rect(helpRect.x + 6f, helpRect.y + 4f, helpRect.width - 12f, helpRect.height - 8f), txt, helpStyle);
        }

        private static Texture2D _whiteTexture;
        private static void DrawRect(Rect position, Color color)
        {
            if (_whiteTexture == null)
            {
                _whiteTexture = new Texture2D(1, 1);
                _whiteTexture.SetPixel(0, 0, Color.white);
                _whiteTexture.Apply();
            }

            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(position, _whiteTexture);
            GUI.color = prev;
        }
        #endregion
    }
}
