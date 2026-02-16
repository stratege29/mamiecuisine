using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Data;
using MamieCuisine.UI;

/// <summary>
/// Editor tool for Sprint 10: Configures fire decay speed and star thresholds
/// on all existing SO_LevelConfig assets, and creates/wires Sprint 10 UI components.
///
/// Menu: Mamie Cuisine > Sprint 10 > Configure Scoring
/// </summary>
public class Sprint10ScoringSetup : EditorWindow
{
    [MenuItem("Mamie Cuisine/Sprint 10/Configure Scoring")]
    public static void ShowWindow()
    {
        GetWindow<Sprint10ScoringSetup>("Sprint 10 Scoring Setup");
    }

    private float _defaultFireDecaySpeed = 2f;
    private float _easyFireDecayMultiplier = 0.8f;
    private float _hardFireDecayMultiplier = 1.5f;
    private int _easyLevelThreshold = 5;
    private int _hardLevelThreshold = 20;

    private void OnGUI()
    {
        GUILayout.Label("Sprint 10: Fire Decay & Scoring Configuration", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Applies progressive fire decay settings to all SO_LevelConfig assets.\n" +
            "Levels 1-5: Easy (slower decay)\n" +
            "Levels 6-19: Normal\n" +
            "Levels 20+: Hard (faster decay)",
            MessageType.Info);

        EditorGUILayout.Space();

        _defaultFireDecaySpeed = EditorGUILayout.FloatField("Default Fire Decay Speed", _defaultFireDecaySpeed);
        _easyFireDecayMultiplier = EditorGUILayout.FloatField("Easy Decay Multiplier (levels 1-5)", _easyFireDecayMultiplier);
        _hardFireDecayMultiplier = EditorGUILayout.FloatField("Hard Decay Multiplier (levels 20+)", _hardFireDecayMultiplier);
        _easyLevelThreshold = EditorGUILayout.IntField("Easy Level Threshold", _easyLevelThreshold);
        _hardLevelThreshold = EditorGUILayout.IntField("Hard Level Threshold", _hardLevelThreshold);

        EditorGUILayout.Space();

        if (GUILayout.Button("Apply to All Level Configs"))
        {
            ApplyToAllLevels();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("List All Level Configs"))
        {
            ListAllLevelConfigs();
        }

        EditorGUILayout.Space(20);

        // Sprint 10 UI Setup section
        GUILayout.Label("Sprint 10 UI Setup", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Creates or wires Sprint 10 UI components:\n" +
            "- ScorePopupUI: Floating score feedback\n" +
            "- ComboDisplayUI: Combo counter and bonus points",
            MessageType.Info);

        EditorGUILayout.Space();

        if (GUILayout.Button("Create Sprint 10 UI (Score Popup + Combo Display)"))
        {
            CreateSprint10UI();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Wire Existing Sprint 10 UI"))
        {
            WireExistingSprint10UI();
        }
    }

    private void ApplyToAllLevels()
    {
        string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
        int count = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var config = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
            if (config == null) continue;

            Undo.RecordObject(config, "Sprint 10 Scoring Setup");

            // Set fire decay speed if not already overridden
            if (config.fireDecaySpeed == 0f)
            {
                config.fireDecaySpeed = _defaultFireDecaySpeed;
            }

            // Set fire decay multiplier based on level number
            if (config.levelNumber <= _easyLevelThreshold)
            {
                config.fireDecayMultiplier = _easyFireDecayMultiplier;
            }
            else if (config.levelNumber >= _hardLevelThreshold)
            {
                config.fireDecayMultiplier = _hardFireDecayMultiplier;
            }
            else
            {
                config.fireDecayMultiplier = 1f;
            }

            EditorUtility.SetDirty(config);
            count++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Sprint10ScoringSetup] Applied scoring config to {count} level assets.");
        EditorUtility.DisplayDialog("Sprint 10 Setup",
            $"Applied fire decay settings to {count} level config(s).", "OK");
    }

    private void ListAllLevelConfigs()
    {
        string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");

        Debug.Log($"[Sprint10ScoringSetup] Found {guids.Length} SO_LevelConfig assets:");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var config = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
            if (config == null) continue;

            Debug.Log($"  Level {config.levelNumber}: " +
                      $"fireDecaySpeed={config.fireDecaySpeed}, " +
                      $"fireDecayMultiplier={config.fireDecayMultiplier}, " +
                      $"star1={config.star1Threshold}, " +
                      $"star2={config.star2Threshold}, " +
                      $"star3={config.star3Threshold}");
        }
    }

    #region Sprint 10 UI Setup

    private void CreateSprint10UI()
    {
        // Create Canvas
        GameObject canvasObj = new GameObject("Sprint10UI_Canvas");
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create Sprint 10 UI");

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // Create UI components
        CreateScorePopupUI(canvasObj);
        CreateComboDisplayUI(canvasObj);

        Selection.activeGameObject = canvasObj;
        Debug.Log("[Sprint10ScoringSetup] Sprint 10 UI created successfully.");
        EditorUtility.DisplayDialog("Sprint 10 UI Setup",
            "Sprint 10 UI (Score Popup + Combo Display) created successfully!", "OK");
    }

    private void CreateScorePopupUI(GameObject canvas)
    {
        // Create ScorePopupUI root
        GameObject scorePopupObj = new GameObject("ScorePopupUI");
        scorePopupObj.transform.SetParent(canvas.transform, false);

        RectTransform scorePopupRect = scorePopupObj.AddComponent<RectTransform>();
        scorePopupRect.anchorMin = Vector2.zero;
        scorePopupRect.anchorMax = Vector2.one;
        scorePopupRect.sizeDelta = Vector2.zero;
        scorePopupRect.anchoredPosition = Vector2.zero;

        ScorePopupUI scorePopupUI = scorePopupObj.AddComponent<ScorePopupUI>();

        // Create PopupContainer
        GameObject containerObj = new GameObject("PopupContainer");
        containerObj.transform.SetParent(scorePopupObj.transform, false);

        RectTransform containerRect = containerObj.AddComponent<RectTransform>();
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.sizeDelta = Vector2.zero;
        containerRect.anchoredPosition = Vector2.zero;

        // Create PopupTextPrefab
        GameObject prefabObj = new GameObject("PopupTextPrefab");
        prefabObj.transform.SetParent(scorePopupObj.transform, false);

        RectTransform prefabRect = prefabObj.AddComponent<RectTransform>();
        prefabRect.sizeDelta = new Vector2(200, 100);

        TextMeshProUGUI prefabText = prefabObj.AddComponent<TextMeshProUGUI>();
        prefabText.fontSize = 36;
        prefabText.alignment = TextAlignmentOptions.Center;
        prefabText.color = Color.yellow;
        prefabText.text = "+100";

        prefabObj.SetActive(false);

        // Wire using SerializedObject
        SerializedObject so = new SerializedObject(scorePopupUI);

        var popupPrefabProp = so.FindProperty("_popupPrefab");
        if (popupPrefabProp != null) popupPrefabProp.objectReferenceValue = prefabText;

        var popupContainerProp = so.FindProperty("_popupContainer");
        if (popupContainerProp != null) popupContainerProp.objectReferenceValue = containerRect;

        var poolSizeProp = so.FindProperty("_poolSize");
        if (poolSizeProp != null) poolSizeProp.intValue = 5;

        so.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log("[Sprint10ScoringSetup] ScorePopupUI created and wired.");
    }

    private void CreateComboDisplayUI(GameObject canvas)
    {
        // Create ComboDisplayUI root
        GameObject comboDisplayObj = new GameObject("ComboDisplayUI");
        comboDisplayObj.transform.SetParent(canvas.transform, false);

        RectTransform comboDisplayRect = comboDisplayObj.AddComponent<RectTransform>();
        comboDisplayRect.anchorMin = new Vector2(0.5f, 1f);
        comboDisplayRect.anchorMax = new Vector2(0.5f, 1f);
        comboDisplayRect.pivot = new Vector2(0.5f, 1f);
        comboDisplayRect.anchoredPosition = new Vector2(0, -200);
        comboDisplayRect.sizeDelta = new Vector2(400, 150);

        ComboDisplayUI comboDisplayUI = comboDisplayObj.AddComponent<ComboDisplayUI>();
        CanvasGroup canvasGroup = comboDisplayObj.AddComponent<CanvasGroup>();

        // Create ComboText
        GameObject comboTextObj = new GameObject("ComboText");
        comboTextObj.transform.SetParent(comboDisplayObj.transform, false);

        RectTransform comboTextRect = comboTextObj.AddComponent<RectTransform>();
        comboTextRect.anchorMin = new Vector2(0, 0.5f);
        comboTextRect.anchorMax = new Vector2(1, 1);
        comboTextRect.sizeDelta = Vector2.zero;
        comboTextRect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI comboText = comboTextObj.AddComponent<TextMeshProUGUI>();
        comboText.fontSize = 48;
        comboText.alignment = TextAlignmentOptions.Center;
        comboText.fontStyle = FontStyles.Bold;
        comboText.color = new Color(1f, 0.84f, 0f); // Gold
        comboText.text = "COMBO x2";

        // Create BonusPointsText
        GameObject bonusTextObj = new GameObject("BonusPointsText");
        bonusTextObj.transform.SetParent(comboDisplayObj.transform, false);

        RectTransform bonusTextRect = bonusTextObj.AddComponent<RectTransform>();
        bonusTextRect.anchorMin = new Vector2(0, 0);
        bonusTextRect.anchorMax = new Vector2(1, 0.5f);
        bonusTextRect.sizeDelta = Vector2.zero;
        bonusTextRect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI bonusText = bonusTextObj.AddComponent<TextMeshProUGUI>();
        bonusText.fontSize = 28;
        bonusText.alignment = TextAlignmentOptions.Center;
        bonusText.color = Color.white;
        bonusText.text = "+250 points";

        // Wire using SerializedObject
        SerializedObject so = new SerializedObject(comboDisplayUI);

        var comboTextProp = so.FindProperty("_comboText");
        if (comboTextProp != null) comboTextProp.objectReferenceValue = comboText;

        var bonusPointsTextProp = so.FindProperty("_bonusPointsText");
        if (bonusPointsTextProp != null) bonusPointsTextProp.objectReferenceValue = bonusText;

        var canvasGroupProp = so.FindProperty("_canvasGroup");
        if (canvasGroupProp != null) canvasGroupProp.objectReferenceValue = canvasGroup;

        so.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log("[Sprint10ScoringSetup] ComboDisplayUI created and wired.");
    }

    private void WireExistingSprint10UI()
    {
        int wiredCount = 0;

        // Find and wire ScorePopupUI
        ScorePopupUI scorePopupUI = FindObjectOfType<ScorePopupUI>();
        if (scorePopupUI != null)
        {
            Transform containerTransform = scorePopupUI.transform.Find("PopupContainer");
            Transform prefabTransform = scorePopupUI.transform.Find("PopupTextPrefab");

            if (containerTransform != null && prefabTransform != null)
            {
                SerializedObject so = new SerializedObject(scorePopupUI);

                var popupPrefabProp = so.FindProperty("_popupPrefab");
                if (popupPrefabProp != null)
                {
                    popupPrefabProp.objectReferenceValue = prefabTransform.GetComponent<TextMeshProUGUI>();
                }

                var popupContainerProp = so.FindProperty("_popupContainer");
                if (popupContainerProp != null)
                {
                    popupContainerProp.objectReferenceValue = containerTransform.GetComponent<RectTransform>();
                }

                var poolSizeProp = so.FindProperty("_poolSize");
                if (poolSizeProp != null && poolSizeProp.intValue == 0)
                {
                    poolSizeProp.intValue = 5;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                wiredCount++;
                Debug.Log("[Sprint10ScoringSetup] ScorePopupUI wired successfully.");
            }
            else
            {
                Debug.LogWarning("[Sprint10ScoringSetup] ScorePopupUI found but missing children (PopupContainer, PopupTextPrefab).");
            }
        }

        // Find and wire ComboDisplayUI
        ComboDisplayUI comboDisplayUI = FindObjectOfType<ComboDisplayUI>();
        if (comboDisplayUI != null)
        {
            Transform comboTextTransform = comboDisplayUI.transform.Find("ComboText");
            Transform bonusTextTransform = comboDisplayUI.transform.Find("BonusPointsText");
            CanvasGroup canvasGroup = comboDisplayUI.GetComponent<CanvasGroup>();

            if (comboTextTransform != null && bonusTextTransform != null)
            {
                SerializedObject so = new SerializedObject(comboDisplayUI);

                var comboTextProp = so.FindProperty("_comboText");
                if (comboTextProp != null)
                {
                    comboTextProp.objectReferenceValue = comboTextTransform.GetComponent<TextMeshProUGUI>();
                }

                var bonusPointsTextProp = so.FindProperty("_bonusPointsText");
                if (bonusPointsTextProp != null)
                {
                    bonusPointsTextProp.objectReferenceValue = bonusTextTransform.GetComponent<TextMeshProUGUI>();
                }

                var canvasGroupProp = so.FindProperty("_canvasGroup");
                if (canvasGroupProp != null)
                {
                    canvasGroupProp.objectReferenceValue = canvasGroup;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                wiredCount++;
                Debug.Log("[Sprint10ScoringSetup] ComboDisplayUI wired successfully.");
            }
            else
            {
                Debug.LogWarning("[Sprint10ScoringSetup] ComboDisplayUI found but missing children (ComboText, BonusPointsText).");
            }
        }

        if (wiredCount > 0)
        {
            EditorUtility.DisplayDialog("Sprint 10 UI Wiring",
                $"Successfully wired {wiredCount} UI component(s).", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Sprint 10 UI Wiring",
                "No Sprint 10 UI components found in scene. Create them first using 'Create Sprint 10 UI' button.", "OK");
        }
    }

    #endregion
}
