using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>
    /// OnGUI-based debug panel for testing level flow and game state during development.
    /// Toggle with F3 key. Provides read-only state info and cheat buttons for rapid testing.
    ///
    /// Only included in Editor and Development builds.
    /// </summary>
    public class LevelDebugPanel : MonoBehaviour
    {
        #region Private Fields

        private bool _isVisible = false;
        private GUIStyle _boxStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;
        private bool _stylesInitialized = false;

        #endregion

        #region Unity Lifecycle

        private void Update()
        {
            // Toggle panel visibility with F3 key
            if (Input.GetKeyDown(KeyCode.F3))
            {
                _isVisible = !_isVisible;
            }
        }

        private void OnGUI()
        {
            if (!_isVisible)
                return;

            // Initialize styles on first OnGUI call (can't init in Awake/Start)
            if (!_stylesInitialized)
            {
                InitializeStyles();
            }

            // Compute panel rect each frame (Screen.width changes with window resize)
            Rect panelRect = new Rect(Screen.width - 300, 20, 280, 350);

            // Draw semi-transparent dark background box
            GUILayout.BeginArea(panelRect);
            GUI.Box(new Rect(0, 0, panelRect.width, panelRect.height), "LEVEL DEBUG PANEL", _boxStyle);

            GUILayout.BeginVertical();
            GUILayout.Space(25); // Space for box title

            DrawStateInfo();
            GUILayout.Space(10);
            DrawCheatButtons();

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        #endregion

        #region GUI Drawing

        /// <summary>
        /// Initializes GUI styles with semi-transparent backgrounds and readable text.
        /// </summary>
        private void InitializeStyles()
        {
            // Box style: dark semi-transparent background
            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = MakeTex(2, 2, new Color(0.1f, 0.1f, 0.1f, 0.85f));
            _boxStyle.alignment = TextAnchor.UpperCenter;
            _boxStyle.fontSize = 12;
            _boxStyle.fontStyle = FontStyle.Bold;
            _boxStyle.normal.textColor = Color.white;

            // Label style: white text
            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.normal.textColor = Color.white;
            _labelStyle.fontSize = 11;
            _labelStyle.wordWrap = true;

            // Button style: slightly lighter background
            _buttonStyle = new GUIStyle(GUI.skin.button);
            _buttonStyle.normal.background = MakeTex(2, 2, new Color(0.3f, 0.3f, 0.3f, 0.9f));
            _buttonStyle.hover.background = MakeTex(2, 2, new Color(0.4f, 0.4f, 0.4f, 0.9f));
            _buttonStyle.active.background = MakeTex(2, 2, new Color(0.2f, 0.2f, 0.2f, 0.9f));
            _buttonStyle.normal.textColor = Color.white;
            _buttonStyle.fontSize = 11;

            _stylesInitialized = true;
        }

        /// <summary>
        /// Draws read-only state information (flow state, game state, cauris, fire).
        /// </summary>
        private void DrawStateInfo()
        {
            GUILayout.Label("<b>CURRENT STATE</b>", _labelStyle);

            // Flow State
            var levelFlowManager = FindFirstObjectByType<LevelFlowManager>();
            string flowState = levelFlowManager != null
                ? levelFlowManager.CurrentFlowState.ToString()
                : "N/A (No LevelFlowManager)";
            GUILayout.Label($"Flow State: {flowState}", _labelStyle);

            // Game State
            string gameState = GameManager.Instance != null
                ? GameManager.Instance.CurrentState.ToString()
                : "N/A (No GameManager)";
            GUILayout.Label($"Game State: {gameState}", _labelStyle);

            // Cauris Balance
            int caurisBalance = GameSessionService.CaurisBalance;
            GUILayout.Label($"Cauris Balance: {caurisBalance}", _labelStyle);

            // Fire Value (only if in Kitchen phase)
            var kitchenManager = FindFirstObjectByType<KitchenGameManager>();
            if (kitchenManager != null && kitchenManager.FireGauge != null)
            {
                GUILayout.Label($"Fire Value: {kitchenManager.FireGauge.CurrentValue:F1}", _labelStyle);
            }
            else
            {
                GUILayout.Label("Fire Value: N/A (Not in Kitchen)", _labelStyle);
            }
        }

        /// <summary>
        /// Draws cheat buttons for rapid testing.
        /// </summary>
        private void DrawCheatButtons()
        {
            GUILayout.Label("<b>CHEATS</b>", _labelStyle);

            // Add 500 Cauris
            if (GUILayout.Button("Add 500 Cauris", _buttonStyle))
            {
                GameSessionService.CaurisBalance += 500;
                Debug.Log("[LevelDebugPanel] Cheat: Added 500 Cauris. New balance: " + GameSessionService.CaurisBalance);
            }

            // Skip to Kitchen
            if (GUILayout.Button("Skip to Kitchen", _buttonStyle))
            {
                var levelFlowManager = FindFirstObjectByType<LevelFlowManager>();
                if (levelFlowManager != null)
                {
                    levelFlowManager.SendMessage("OnRecapContinueClicked", SendMessageOptions.DontRequireReceiver);
                    Debug.Log("[LevelDebugPanel] Cheat: Forced skip to Kitchen");
                }
                else
                {
                    Debug.LogWarning("[LevelDebugPanel] Cannot skip to Kitchen: No LevelFlowManager found");
                }
            }

            // Force Victory
            if (GUILayout.Button("Force Victory", _buttonStyle))
            {
                var levelFlowManager = FindFirstObjectByType<LevelFlowManager>();
                if (levelFlowManager != null)
                {
                    levelFlowManager.SendMessage("OnVictoryContinue", SendMessageOptions.DontRequireReceiver);
                    Debug.Log("[LevelDebugPanel] Cheat: Forced Victory");
                }
                else
                {
                    Debug.LogWarning("[LevelDebugPanel] Cannot force Victory: No LevelFlowManager found");
                }
            }

            // Force Defeat
            if (GUILayout.Button("Force Defeat", _buttonStyle))
            {
                var levelFlowManager = FindFirstObjectByType<LevelFlowManager>();
                if (levelFlowManager != null)
                {
                    levelFlowManager.SendMessage("OnReturnToMap", SendMessageOptions.DontRequireReceiver);
                    Debug.Log("[LevelDebugPanel] Cheat: Forced Defeat / Return to Map");
                }
                else
                {
                    Debug.LogWarning("[LevelDebugPanel] Cannot force Defeat: No LevelFlowManager found");
                }
            }
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Creates a simple 1-pixel texture with the specified color.
        /// Used for GUI backgrounds.
        /// </summary>
        private Texture2D MakeTex(int width, int height, Color color)
        {
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            Texture2D texture = new Texture2D(width, height);
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        #endregion
    }
#endif
}
