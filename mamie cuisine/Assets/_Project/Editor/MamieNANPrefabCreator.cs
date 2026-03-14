using UnityEngine;
using UnityEditor;
using System.IO;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework.Json;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Outil d'éditeur pour créer et configurer automatiquement le prefab Mamie NAN avec Live2D
    /// </summary>
    public class MamieNANPrefabCreator : EditorWindow
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Characters/Mamie/Live2D/Mamie_NAN/Mamie_NAN_Clean.model3.json";
        private const string PREFAB_OUTPUT_PATH = "Assets/_Project/Prefabs/Characters/Mamie_NAN.prefab";

        private bool autoAddController = true;
        private bool autoSetupBlinking = true;
        private Vector2 scrollPosition;

        [MenuItem("Tools/Mamie Cuisine/Create Mamie NAN Prefab")]
        public static void ShowWindow()
        {
            var window = GetWindow<MamieNANPrefabCreator>("Mamie NAN Setup");
            window.minSize = new Vector2(400, 500);
            window.Show();
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            GUILayout.Space(10);
            EditorGUILayout.LabelField("Mamie NAN Prefab Creator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Cet outil crée automatiquement le prefab Mamie NAN avec Live2D configuré et optimisé pour mobile.", MessageType.Info);

            GUILayout.Space(10);

            // Section 1: Options
            EditorGUILayout.LabelField("Options de Configuration", EditorStyles.boldLabel);
            autoAddController = EditorGUILayout.Toggle("Ajouter MamieLive2DController", autoAddController);
            autoSetupBlinking = EditorGUILayout.Toggle("Activer le clignement automatique", autoSetupBlinking);

            GUILayout.Space(10);

            // Section 2: Bouton de création
            EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);

            if (GUILayout.Button("Créer le Prefab Mamie NAN", GUILayout.Height(40)))
            {
                CreateMamiePrefab();
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Vérifier le modèle Live2D"))
            {
                VerifyLive2DModel();
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Ouvrir le dossier des prefabs"))
            {
                OpenPrefabFolder();
            }

            GUILayout.Space(20);

            // Section 3: Informations
            EditorGUILayout.LabelField("Informations du Modèle", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox($"Modèle: {MODEL_PATH}\nPrefab de sortie: {PREFAB_OUTPUT_PATH}", MessageType.None);

            EditorGUILayout.EndScrollView();
        }

        private void CreateMamiePrefab()
        {
            // Vérifier que le modèle existe
            if (!File.Exists(MODEL_PATH))
            {
                EditorUtility.DisplayDialog("Erreur", $"Le modèle Live2D n'a pas été trouvé:\n{MODEL_PATH}", "OK");
                return;
            }

            // Charger le modèle via le SDK Live2D (model3.json n'est pas un GameObject)
            var model3Json = CubismModel3Json.LoadAtPath(MODEL_PATH);
            if (model3Json == null)
            {
                EditorUtility.DisplayDialog("Erreur", "Impossible de parser le fichier .model3.json. Vérifiez que le fichier est valide.", "OK");
                return;
            }

            // Instancier le modèle Live2D en mémoire
            CubismModel model;
            try
            {
                model = model3Json.ToModel();
            }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Erreur",
                    $"Impossible de créer le modèle Live2D.\n\n{e.Message}\n\nAssurez-vous que le SDK Live2D Cubism est correctement installé et que le fichier .moc3 est compatible.", "OK");
                Debug.LogException(e);
                return;
            }

            if (model == null)
            {
                EditorUtility.DisplayDialog("Erreur", "Le SDK Live2D n'a pas pu créer le modèle. Vérifiez la console pour plus de détails.", "OK");
                return;
            }

            model.gameObject.name = "Mamie_NAN";

            // Créer le dossier Prefabs s'il n'existe pas
            string prefabDir = Path.GetDirectoryName(PREFAB_OUTPUT_PATH);
            if (!Directory.Exists(prefabDir))
            {
                Directory.CreateDirectory(prefabDir);
                AssetDatabase.Refresh();
            }

            // Sauvegarder le CubismMoc comme asset (nécessaire pour que le modèle se réinitialise au runtime)
            var moc = model.Moc;
            if (moc != null)
            {
                string mocAssetPath = PREFAB_OUTPUT_PATH.Replace(".prefab", ".asset");
                var existingMoc = AssetDatabase.LoadAssetAtPath<CubismMoc>(mocAssetPath);
                if (existingMoc != null)
                {
                    EditorUtility.CopySerialized(moc, existingMoc);
                    EditorUtility.SetDirty(existingMoc);
                    CubismModel.ResetMocReference(model, existingMoc);
                }
                else
                {
                    moc.name = "Mamie_NAN";
                    AssetDatabase.CreateAsset(moc, mocAssetPath);
                    CubismModel.ResetMocReference(model, AssetDatabase.LoadAssetAtPath<CubismMoc>(mocAssetPath));
                }
            }

            // Ajouter le contrôleur Live2D si demandé
            if (autoAddController)
            {
                var controller = model.gameObject.GetComponent<MamieCuisine.UI.MamieLive2DController>();
                if (controller == null)
                {
                    controller = model.gameObject.AddComponent<MamieCuisine.UI.MamieLive2DController>();
                }

                if (autoSetupBlinking)
                {
                    Debug.Log("[MamiePrefabCreator] Clignement automatique activé");
                }
            }

            // Créer le prefab
            bool success;
            PrefabUtility.SaveAsPrefabAsset(model.gameObject, PREFAB_OUTPUT_PATH, out success);

            if (success)
            {
                Debug.Log($"[MamiePrefabCreator] Prefab créé avec succès: {PREFAB_OUTPUT_PATH}");
                EditorUtility.DisplayDialog("Succès", $"Le prefab Mamie NAN a été créé avec succès!\n\nChemin: {PREFAB_OUTPUT_PATH}", "OK");

                // Sélectionner le prefab créé
                var createdPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_OUTPUT_PATH);
                Selection.activeObject = createdPrefab;
                EditorGUIUtility.PingObject(createdPrefab);
            }
            else
            {
                Debug.LogError("[MamiePrefabCreator] Échec de la création du prefab");
                EditorUtility.DisplayDialog("Erreur", "Échec de la création du prefab. Vérifiez les logs de la console.", "OK");
            }

            // Supprimer l'instance de la scène
            DestroyImmediate(model.gameObject);
        }

        private void VerifyLive2DModel()
        {
            if (!File.Exists(MODEL_PATH))
            {
                EditorUtility.DisplayDialog("Erreur", $"Modèle introuvable:\n{MODEL_PATH}", "OK");
                return;
            }

            var model3Json = CubismModel3Json.LoadAtPath(MODEL_PATH);
            if (model3Json == null)
            {
                EditorUtility.DisplayDialog("Erreur", "Impossible de parser le fichier .model3.json.", "OK");
                return;
            }

            EditorUtility.DisplayDialog("Vérification du Modèle",
                $"Modèle Live2D trouvé et valide!\n\n" +
                $"Version: {model3Json.Version}\n" +
                $"Chemin: {MODEL_PATH}", "OK");
        }

        private void OpenPrefabFolder()
        {
            string prefabDir = Path.GetDirectoryName(PREFAB_OUTPUT_PATH);
            if (!Directory.Exists(prefabDir))
            {
                Directory.CreateDirectory(prefabDir);
                AssetDatabase.Refresh();
            }

            EditorUtility.RevealInFinder(prefabDir);
        }
    }
}
