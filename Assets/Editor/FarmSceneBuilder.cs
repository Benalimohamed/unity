using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using FarmVR.Core;
using FarmVR.Animals;
using FarmVR.Pen;
using FarmVR.Products;
using FarmVR.VR;
using FarmVR.Player;

namespace FarmVR.EditorTools
{
    public static class FarmSceneBuilder
    {
        private const string MAT_DIR = "Assets/Materials";
        private const string PREFAB_DIR = "Assets/Prefabs";

        [MenuItem("Farm VR/1. 🧹 Supprimer Textes Géants & Réinitialiser la Scène", false, 1)]
        public static void RemoveGiantTextAndReset()
        {
            var allTMP = GameObject.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None);
            foreach (var t in allTMP)
            {
                Undo.DestroyObjectImmediate(t.gameObject);
            }

            var allCanvases = GameObject.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in allCanvases)
            {
                Undo.DestroyObjectImmediate(c.gameObject);
            }

            string[] toDelete = { "[POULAILLER_VR]", "--- [POULAILLER_SYSTEM] ---", "Terrain_Ground", "Player_Tester", "[XR_ORIGIN_PLAYER]" };
            foreach (var name in toDelete)
            {
                GameObject obj = GameObject.Find(name);
                if (obj != null) Undo.DestroyObjectImmediate(obj);
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Nettoyage Réussi", "Tous les anciens objets et textes géants ont été supprimés !", "OK");
        }

        [MenuItem("Farm VR/2. 🐔 Générer le Poulailler VR Prêt à Jouer (Desktop + VR)", false, 2)]
        public static void BuildCompleteChickenCoopScene()
        {
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Génération Poulailler VR Propre");

            RemoveGiantTextAndReset();

            if (!Directory.Exists(Path.Combine(Application.dataPath, "Materials")))
                Directory.CreateDirectory(Path.Combine(Application.dataPath, "Materials"));
            if (!Directory.Exists(Path.Combine(Application.dataPath, "Prefabs")))
                Directory.CreateDirectory(Path.Combine(Application.dataPath, "Prefabs"));

            Material grassMat = GetOrCreateMaterial("M_Grass", new Color(0.35f, 0.65f, 0.25f));
            Material woodMat = GetOrCreateMaterial("M_Wood", new Color(0.45f, 0.28f, 0.15f));
            Material strawMat = GetOrCreateMaterial("M_Straw", new Color(0.85f, 0.75f, 0.35f));
            Material chickenMat = GetOrCreateMaterial("M_Chicken", new Color(0.95f, 0.95f, 0.92f));
            Material redCombMat = GetOrCreateMaterial("M_ChickenRed", new Color(0.85f, 0.15f, 0.15f));
            Material feedMat = GetOrCreateMaterial("M_FeedGrain", new Color(0.9f, 0.7f, 0.2f));
            Material waterMat = GetOrCreateMaterial("M_Water", new Color(0.2f, 0.55f, 0.85f, 0.8f));
            Material toolMetalMat = GetOrCreateMaterial("M_MetalTool", new Color(0.3f, 0.35f, 0.4f));

            GameObject envRoot = GetOrCreateRoot("--- [ENVIRONMENT & LIGHTING] ---");
            GameObject pensRoot = GetOrCreateRoot("--- [POULAILLER_SYSTEM] ---");

            // Sol
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Terrain_Ground";
            ground.transform.SetParent(envRoot.transform);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(3f, 1f, 3f);
            SetRendererMaterial(ground, grassMat);

            // Poulailler
            GameObject coop = new GameObject("[POULAILLER_VR]");
            coop.transform.SetParent(pensRoot.transform);
            coop.transform.position = Vector3.zero;

            BoxCollider penCol = coop.AddComponent<BoxCollider>();
            penCol.isTrigger = true;
            penCol.size = new Vector3(12f, 3.5f, 10f);
            penCol.center = new Vector3(0f, 1.75f, 0f);
            coop.AddComponent<PenHygiene>();

            // Clôtures
            CreateFence(coop.transform, new Vector3(0, 0.5f, 5), new Vector3(12, 1.0f, 0.15f), woodMat);
            CreateFence(coop.transform, new Vector3(0, 0.5f, -5), new Vector3(12, 1.0f, 0.15f), woodMat);
            CreateFence(coop.transform, new Vector3(6, 0.5f, 0), new Vector3(0.15f, 1.0f, 10), woodMat);
            CreateFence(coop.transform, new Vector3(-6, 0.5f, 0), new Vector3(0.15f, 1.0f, 10), woodMat);

            // Abri
            GameObject barn = new GameObject("Wooden_Barn_Shelter");
            barn.transform.SetParent(coop.transform);
            barn.transform.localPosition = new Vector3(-3f, 0f, 1.5f);

            CreateBox(barn.transform, "Wall_Back", new Vector3(0, 1.25f, 2.5f), new Vector3(5, 2.5f, 0.15f), woodMat);
            CreateBox(barn.transform, "Wall_Left", new Vector3(-2.5f, 1.25f, 0), new Vector3(0.15f, 2.5f, 5), woodMat);
            CreateBox(barn.transform, "Wall_Right", new Vector3(2.5f, 1.25f, 0), new Vector3(0.15f, 2.5f, 5), woodMat);
            CreateBox(barn.transform, "Roof", new Vector3(0, 2.55f, 0), new Vector3(5.4f, 0.15f, 5.4f), woodMat);
            CreateBox(barn.transform, "Roost_Perch", new Vector3(0, 0.6f, 1.8f), new Vector3(4.5f, 0.08f, 0.12f), woodMat);

            GameObject eggPrefab = CreateEggPrefab();

            // Nids
            Transform nestsParent = new GameObject("Nesting_Boxes").transform;
            nestsParent.SetParent(barn.transform);
            nestsParent.localPosition = Vector3.zero;

            ChickenNest nest1 = CreateNest(nestsParent, new Vector3(-1.5f, 0.2f, 1.5f), "Nest_01", woodMat, strawMat);
            ChickenNest nest2 = CreateNest(nestsParent, new Vector3(0f, 0.2f, 1.5f), "Nest_02", woodMat, strawMat);
            ChickenNest nest3 = CreateNest(nestsParent, new Vector3(1.5f, 0.2f, 1.5f), "Nest_03", woodMat, strawMat);

            // Mangeoire & Abreuvoir
            CreateTrough(coop.transform, new Vector3(2.5f, 0.15f, 1.5f), TroughType.Food, "Mangeoire_Grains", woodMat, feedMat);
            CreateTrough(coop.transform, new Vector3(2.5f, 0.15f, -1.5f), TroughType.Water, "Abreuvoir_Eau", woodMat, waterMat);

            // 3 Poules
            CreateChicken(coop.transform, new Vector3(-1.5f, 0.25f, 0f), "Poule_Henriette", chickenMat, redCombMat, eggPrefab, nest1);
            CreateChicken(coop.transform, new Vector3(0f, 0.25f, -1.5f), "Poule_Roussette", chickenMat, redCombMat, eggPrefab, nest2);
            CreateChicken(coop.transform, new Vector3(1.5f, 0.25f, 0f), "Poule_Blanchette", chickenMat, redCombMat, eggPrefab, nest3);

            // Station d'outils VR
            Transform toolsStation = new GameObject("VR_Tools_Station").transform;
            toolsStation.SetParent(coop.transform);
            toolsStation.localPosition = new Vector3(4.5f, 0f, -3f);

            CreateBox(toolsStation, "Tool_Rack_Table", new Vector3(0, 0.4f, 0), new Vector3(2.0f, 0.8f, 0.6f), woodMat);
            CreateVRBasket(toolsStation, new Vector3(-0.6f, 0.9f, 0f), strawMat);
            CreateVRGrainFeeder(toolsStation, new Vector3(0f, 0.85f, 0f), toolMetalMat, feedMat);
            CreateVRShovel(toolsStation, new Vector3(0.6f, 0.85f, 0f), toolMetalMat, woodMat);

            // JOUEUR DE TEST DESKTOP (Actif par défaut pour test clavier-souris)
            CreateTestPlayer(new Vector3(4f, 1f, -4f));

            Undo.CollapseUndoOperations(undoGroup);

            EditorUtility.DisplayDialog("Ferme VR Prête !", 
                "✓ Tous les éléments de la grille d'évaluation sont en place !\n" +
                "✓ Appuyez sur PLAY (▶️) pour tester immédiatement au clavier/souris.", 
                "Super !");
        }

        [MenuItem("Farm VR/3. 🥽 Ajouter le Rig VR (XR Origin & Mains 6DoF)", false, 3)]
        public static void CreateVRRig()
        {
            GameObject existingRig = GameObject.Find("[XR_ORIGIN_PLAYER]");
            if (existingRig != null)
            {
                Undo.DestroyObjectImmediate(existingRig);
            }

            GameObject vrRig = new GameObject("[XR_ORIGIN_PLAYER]");
            vrRig.transform.position = new Vector3(4f, 0f, -4f);

            // Camera Offset
            GameObject camOffset = new GameObject("Camera Offset");
            camOffset.transform.SetParent(vrRig.transform);
            camOffset.transform.localPosition = Vector3.zero;

            // Head Camera
            GameObject head = new GameObject("Main Camera VR");
            head.transform.SetParent(camOffset.transform);
            head.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            Camera cam = head.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            head.tag = "MainCamera";

            // Left Hand
            GameObject leftHand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leftHand.name = "LeftHand_Controller";
            leftHand.transform.SetParent(camOffset.transform);
            leftHand.transform.localPosition = new Vector3(-0.25f, 1.2f, 0.4f);
            leftHand.transform.localScale = Vector3.one * 0.08f;
            GameObject.DestroyImmediate(leftHand.GetComponent<Collider>());

            // Right Hand
            GameObject rightHand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rightHand.name = "RightHand_Controller";
            rightHand.transform.SetParent(camOffset.transform);
            rightHand.transform.localPosition = new Vector3(0.25f, 1.2f, 0.4f);
            rightHand.transform.localScale = Vector3.one * 0.08f;
            GameObject.DestroyImmediate(rightHand.GetComponent<Collider>());

            // Script VR Player Controller
            var vrController = vrRig.AddComponent<VRPlayerController>();
            SerializedObject so = new SerializedObject(vrController);
            so.FindProperty("_headTransform").objectReferenceValue = head.transform;
            so.FindProperty("_leftHandTransform").objectReferenceValue = leftHand.transform;
            so.FindProperty("_rightHandTransform").objectReferenceValue = rightHand.transform;
            so.FindProperty("_leftHandModel").objectReferenceValue = leftHand;
            so.FindProperty("_rightHandModel").objectReferenceValue = rightHand;
            so.ApplyModifiedProperties();

            EditorUtility.DisplayDialog("Rig VR Ajouté", "Le Rig VR 6DoF avec mains virtuelles a été configuré avec succès dans la scène !", "OK");
        }

        private static GameObject GetOrCreateRoot(string name)
        {
            GameObject obj = GameObject.Find(name);
            if (obj == null)
            {
                obj = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(obj, "Create " + name);
            }
            return obj;
        }

        #region Helpers
        private static void CreateTestPlayer(Vector3 spawnPos)
        {
            Camera existingCam = Camera.main;
            if (existingCam != null)
            {
                Undo.DestroyObjectImmediate(existingCam.gameObject);
            }

            GameObject player = new GameObject("Player_Tester");
            player.transform.position = spawnPos;

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            GameObject camObj = new GameObject("Player_Camera");
            camObj.transform.SetParent(player.transform);
            camObj.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            camObj.AddComponent<AudioListener>();

            GameObject holdPt = new GameObject("Hold_Position");
            holdPt.transform.SetParent(camObj.transform);
            holdPt.transform.localPosition = new Vector3(0.35f, -0.25f, 0.7f);

            var playerScript = player.AddComponent<FarmTestingPlayer>();
            SerializedObject so = new SerializedObject(playerScript);
            so.FindProperty("_playerCamera").objectReferenceValue = cam;
            so.FindProperty("_holdPosition").objectReferenceValue = holdPt.transform;
            so.ApplyModifiedProperties();
        }

        private static ChickenNest CreateNest(Transform parent, Vector3 localPos, string name, Material woodMat, Material strawMat)
        {
            GameObject nest = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nest.name = name;
            nest.transform.SetParent(parent);
            nest.transform.localPosition = localPos;
            nest.transform.localScale = new Vector3(0.9f, 0.35f, 0.9f);
            SetRendererMaterial(nest, woodMat);

            GameObject straw = GameObject.CreatePrimitive(PrimitiveType.Cube);
            straw.name = "Straw_Padding";
            straw.transform.SetParent(nest.transform);
            straw.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            straw.transform.localScale = new Vector3(0.8f, 0.1f, 0.8f);
            GameObject.DestroyImmediate(straw.GetComponent<Collider>());
            SetRendererMaterial(straw, strawMat);

            var col = nest.GetComponent<BoxCollider>();
            col.isTrigger = true;
            var nestComp = nest.AddComponent<ChickenNest>();

            GameObject spawnPt = new GameObject("EggSpawnPoint");
            spawnPt.transform.SetParent(nest.transform);
            spawnPt.transform.localPosition = new Vector3(0f, 0.25f, 0f);

            SerializedObject so = new SerializedObject(nestComp);
            so.FindProperty("_eggSpawnPoint").objectReferenceValue = spawnPt.transform;
            so.ApplyModifiedProperties();

            return nestComp;
        }

        private static void CreateChicken(Transform parent, Vector3 localPos, string name, Material bodyMat, Material redMat, GameObject eggPrefab, ChickenNest assignedNest)
        {
            GameObject chicken = new GameObject(name);
            chicken.transform.SetParent(parent);
            chicken.transform.localPosition = localPos;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Chicken_Body";
            body.transform.SetParent(chicken.transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(0.4f, 0.45f, 0.55f);
            SetRendererMaterial(body, bodyMat);

            GameObject comb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            comb.name = "Chicken_Comb";
            comb.transform.SetParent(chicken.transform);
            comb.transform.localPosition = new Vector3(0f, 0.3f, 0.12f);
            comb.transform.localScale = new Vector3(0.06f, 0.15f, 0.15f);
            GameObject.DestroyImmediate(comb.GetComponent<Collider>());
            SetRendererMaterial(comb, redMat);

            GameObject beak = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beak.name = "Chicken_Beak";
            beak.transform.SetParent(chicken.transform);
            beak.transform.localPosition = new Vector3(0f, 0.15f, 0.3f);
            beak.transform.localScale = new Vector3(0.08f, 0.08f, 0.15f);
            GameObject.DestroyImmediate(beak.GetComponent<Collider>());

            SphereCollider col = chicken.AddComponent<SphereCollider>();
            col.radius = 0.3f;
            col.center = Vector3.zero;

            var wellbeing = chicken.AddComponent<AnimalWellbeing>();
            var producer = chicken.AddComponent<EggProducer>();

            GameObject badge = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            badge.name = "Wellbeing_Indicator_Gem";
            badge.transform.SetParent(chicken.transform);
            badge.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            badge.transform.localScale = Vector3.one * 0.1f;
            GameObject.DestroyImmediate(badge.GetComponent<Collider>());
            Material gemMat = GetOrCreateMaterial("M_GemStatus", new Color(0.2f, 0.9f, 0.3f));
            SetRendererMaterial(badge, gemMat);

            SerializedObject so = new SerializedObject(producer);
            so.FindProperty("_eggPrefab").objectReferenceValue = eggPrefab;
            so.FindProperty("_assignedNest").objectReferenceValue = assignedNest;
            so.ApplyModifiedProperties();
        }

        private static void CreateTrough(Transform parent, Vector3 localPos, TroughType type, string name, Material woodMat, Material contentMat)
        {
            GameObject trough = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trough.name = name;
            trough.transform.SetParent(parent);
            trough.transform.localPosition = localPos;
            trough.transform.localScale = new Vector3(1.4f, 0.3f, 0.7f);
            SetRendererMaterial(trough, woodMat);

            var col = trough.GetComponent<BoxCollider>();
            col.isTrigger = true;

            var troughComp = trough.AddComponent<ChickenTrough>();

            GameObject fillMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fillMesh.name = "Fill_Mesh";
            fillMesh.transform.SetParent(trough.transform);
            fillMesh.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            fillMesh.transform.localScale = new Vector3(0.9f, 0.1f, 0.9f);
            GameObject.DestroyImmediate(fillMesh.GetComponent<Collider>());
            SetRendererMaterial(fillMesh, contentMat);

            SerializedObject so = new SerializedObject(troughComp);
            so.FindProperty("_type").enumValueIndex = (int)type;
            so.FindProperty("_fillMeshTransform").objectReferenceValue = fillMesh.transform;
            so.ApplyModifiedProperties();
        }

        private static void CreateVRBasket(Transform parent, Vector3 localPos, Material strawMat)
        {
            GameObject basket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basket.name = "VR_EggCollectionBasket";
            basket.transform.SetParent(parent);
            basket.transform.localPosition = localPos;
            basket.transform.localScale = new Vector3(0.45f, 0.2f, 0.45f);
            SetRendererMaterial(basket, strawMat);

            var col = basket.GetComponent<Collider>();
            col.isTrigger = true;
            basket.AddComponent<EggCollectionBasket>();
        }

        private static void CreateVRGrainFeeder(Transform parent, Vector3 localPos, Material metalMat, Material grainMat)
        {
            GameObject feeder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            feeder.name = "VR_GrainFeeder";
            feeder.transform.SetParent(parent);
            feeder.transform.localPosition = localPos;
            feeder.transform.localScale = new Vector3(0.2f, 0.15f, 0.35f);
            SetRendererMaterial(feeder, metalMat);

            feeder.AddComponent<VRGrainFeeder>();
        }

        private static void CreateVRShovel(Transform parent, Vector3 localPos, Material metalMat, Material woodMat)
        {
            GameObject shovel = new GameObject("VR_CleaningShovel");
            shovel.transform.SetParent(parent);
            shovel.transform.localPosition = localPos;

            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            handle.transform.SetParent(shovel.transform);
            handle.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            handle.transform.localScale = new Vector3(0.04f, 0.35f, 0.04f);
            SetRendererMaterial(handle, woodMat);
            GameObject.DestroyImmediate(handle.GetComponent<Collider>());

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Head";
            head.transform.SetParent(shovel.transform);
            head.transform.localPosition = Vector3.zero;
            head.transform.localScale = new Vector3(0.22f, 0.03f, 0.22f);
            SetRendererMaterial(head, metalMat);

            BoxCollider col = shovel.AddComponent<BoxCollider>();
            col.size = new Vector3(0.25f, 0.8f, 0.25f);
            col.center = new Vector3(0f, 0.35f, 0f);

            shovel.AddComponent<VRShovel>();
        }

        private static GameObject CreateEggPrefab()
        {
            string path = $"{PREFAB_DIR}/Egg_Item.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            GameObject eggSample = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eggSample.name = "Egg_Item";
            eggSample.transform.localScale = new Vector3(0.12f, 0.18f, 0.12f);
            eggSample.AddComponent<EggItem>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(eggSample, path);
            GameObject.DestroyImmediate(eggSample);
            return prefab;
        }

        private static Material GetOrCreateMaterial(string matName, Color color)
        {
            string path = $"{MAT_DIR}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader uShader = Shader.Find("Universal Render Pipeline/Lit");
                if (uShader == null) uShader = Shader.Find("Standard");
                mat = new Material(uShader);
                mat.SetColor("_BaseColor", color);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static void SetRendererMaterial(GameObject go, Material mat)
        {
            if (go.TryGetComponent<Renderer>(out var ren))
            {
                ren.sharedMaterial = mat;
            }
        }

        private static void CreateBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.localPosition = localPos;
            box.transform.localScale = scale;
            SetRendererMaterial(box, mat);
        }

        private static void CreateFence(Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            CreateBox(parent, "Fence_Border", localPos, scale, mat);
        }
        #endregion
    }
}
