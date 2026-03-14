using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using MamieCuisine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor script to set up the Live2D Mamie rendering pipeline in LevelPlay scene.
    /// Menu: Mamie Cuisine > Setup Live2D Hostess
    /// </summary>
    public class MamieLive2DSceneSetup
    {
        [MenuItem("Mamie Cuisine/Setup Live2D Hostess")]
        public static void SetupLive2DHostess()
        {
            // 1. Find Mamie_NAN
            var mamieNAN = GameObject.Find("Mamie_NAN");
            if (mamieNAN == null)
            {
                EditorUtility.DisplayDialog("Erreur", "Mamie_NAN introuvable dans la scene !", "OK");
                return;
            }

            // 2. Find Canvas_Hostess
            var canvasHostess = GameObject.Find("Canvas_Hostess");
            if (canvasHostess == null)
            {
                EditorUtility.DisplayDialog("Erreur", "Canvas_Hostess introuvable dans la scene !", "OK");
                return;
            }

            // 3. Find HostessPanel (child of Canvas_Hostess)
            var hostessPanel = canvasHostess.transform.Find("HostessPanel");
            if (hostessPanel == null)
            {
                var hostessUI = canvasHostess.GetComponent<MamieHostessUI>();
                if (hostessUI != null)
                {
                    var so = new SerializedObject(hostessUI);
                    var panelProp = so.FindProperty("_hostessPanel");
                    if (panelProp != null && panelProp.objectReferenceValue != null)
                    {
                        hostessPanel = ((GameObject)panelProp.objectReferenceValue).transform;
                    }
                }

                if (hostessPanel == null)
                {
                    EditorUtility.DisplayDialog("Erreur", "HostessPanel introuvable dans Canvas_Hostess !", "OK");
                    return;
                }
            }

            // 4. Add MamieLive2DController to Mamie_NAN (if not already present)
            var live2DController = mamieNAN.GetComponent<MamieLive2DController>();
            if (live2DController == null)
            {
                live2DController = Undo.AddComponent<MamieLive2DController>(mamieNAN);
                Debug.Log("[Setup] Added MamieLive2DController to Mamie_NAN");
            }

            // 5. Add MamieLive2DRenderSetup to Mamie_NAN (if not already present)
            var renderSetup = mamieNAN.GetComponent<MamieLive2DRenderSetup>();
            if (renderSetup == null)
            {
                renderSetup = Undo.AddComponent<MamieLive2DRenderSetup>(mamieNAN);
                Debug.Log("[Setup] Added MamieLive2DRenderSetup to Mamie_NAN");
            }

            // 6. Create RawImage "Live2DDisplay" in HostessPanel (if not already present)
            Transform existingDisplay = hostessPanel.Find("Live2DDisplay");
            RawImage rawImage;

            if (existingDisplay != null)
            {
                rawImage = existingDisplay.GetComponent<RawImage>();
                Debug.Log("[Setup] Live2DDisplay already exists, reusing");
            }
            else
            {
                var displayObj = new GameObject("Live2DDisplay");
                Undo.RegisterCreatedObjectUndo(displayObj, "Create Live2DDisplay");

                displayObj.transform.SetParent(hostessPanel, false);
                displayObj.transform.SetSiblingIndex(1);

                var rect = displayObj.GetComponent<RectTransform>();
                if (rect == null)
                    rect = displayObj.AddComponent<RectTransform>();

                rect.anchorMin = new Vector2(0.1f, 0.35f);
                rect.anchorMax = new Vector2(0.9f, 0.95f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);

                rawImage = displayObj.AddComponent<RawImage>();
                rawImage.color = Color.white;
                rawImage.raycastTarget = false;

                displayObj.layer = LayerMask.NameToLayer("UI");

                Debug.Log("[Setup] Created Live2DDisplay RawImage in HostessPanel");
            }

            // 7. Wire MamieLive2DRenderSetup._targetRawImage -> RawImage
            var renderSetupSO = new SerializedObject(renderSetup);
            var targetRawImageProp = renderSetupSO.FindProperty("_targetRawImage");
            if (targetRawImageProp != null)
            {
                targetRawImageProp.objectReferenceValue = rawImage;
                renderSetupSO.ApplyModifiedProperties();
                Debug.Log("[Setup] Wired _targetRawImage on MamieLive2DRenderSetup");
            }

            // 8. Wire MamieHostessUI references
            var hostessUI2 = canvasHostess.GetComponent<MamieHostessUI>();
            if (hostessUI2 != null)
            {
                var hostessUISO = new SerializedObject(hostessUI2);

                var live2DRenderProp = hostessUISO.FindProperty("_live2DRenderSetup");
                if (live2DRenderProp != null)
                {
                    live2DRenderProp.objectReferenceValue = renderSetup;
                }

                var live2DControllerProp = hostessUISO.FindProperty("_live2DController");
                if (live2DControllerProp != null)
                {
                    live2DControllerProp.objectReferenceValue = live2DController;
                }

                hostessUISO.ApplyModifiedProperties();
                Debug.Log("[Setup] Wired _live2DRenderSetup and _live2DController on MamieHostessUI");
            }

            // 9. Mark scene dirty
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog(
                "Setup Live2D Hostess",
                "Setup termine !\n\n" +
                "- MamieLive2DController ajoute sur Mamie_NAN\n" +
                "- MamieLive2DRenderSetup ajoute sur Mamie_NAN\n" +
                "- RawImage 'Live2DDisplay' cree dans HostessPanel\n" +
                "- References connectees\n\n" +
                "N'oublie pas de sauvegarder la scene (Ctrl+S) !",
                "OK");
        }
    }
}
