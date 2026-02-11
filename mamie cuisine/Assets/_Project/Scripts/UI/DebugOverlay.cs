using UnityEngine;
using UnityEngine.InputSystem;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Lightweight debug overlay using OnGUI. Shows FPS, grid info, and state.
    /// Toggle with F1.
    /// </summary>
    public class DebugOverlay : MonoBehaviour
    {
        [SerializeField] private bool _showOverlay = true;
        [SerializeField] private GridController _gridController;

        private float _deltaTime;
        private GUIStyle _bgStyle;
        private GUIStyle _labelStyle;
        private bool _stylesInitialized;

        private void Update()
        {
            _deltaTime += (Time.unscaledDeltaTime - _deltaTime) * 0.1f;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                _showOverlay = !_showOverlay;
        }

        private void InitStyles()
        {
            if (_stylesInitialized) return;

            _bgStyle = new GUIStyle(GUI.skin.box);
            var bgTex = new Texture2D(1, 1);
            bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.75f));
            bgTex.Apply();
            _bgStyle.normal.background = bgTex;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            _labelStyle.normal.textColor = Color.white;

            _stylesInitialized = true;
        }

        private void OnGUI()
        {
            if (!_showOverlay) return;
            InitStyles();

            if (_gridController == null)
                _gridController = FindAnyObjectByType<GridController>();

            float fps = 1.0f / _deltaTime;
            float x = 10f;
            float y = 10f;
            float w = 220f;
            float lineH = 22f;
            float padding = 6f;

            int lines = 4;
            float boxH = padding * 2 + lines * lineH;

            GUI.Box(new Rect(x, y, w, boxH), GUIContent.none, _bgStyle);

            float cy = y + padding;

            GUI.Label(new Rect(x + padding, cy, w, lineH),
                $"FPS: {fps:0.0}", _labelStyle);
            cy += lineH;

            if (_gridController != null)
            {
                GUI.Label(new Rect(x + padding, cy, w, lineH),
                    $"Grid: {_gridController.Cols}x{_gridController.Rows}", _labelStyle);
                cy += lineH;

                int tileCount = _gridController.GridData != null
                    ? _gridController.GridData.CountNonEmptyCells()
                    : 0;
                GUI.Label(new Rect(x + padding, cy, w, lineH),
                    $"Tiles: {tileCount}", _labelStyle);
                cy += lineH;

                string state = _gridController.IsAnimating ? "Animating" : "Idle";
                GUI.Label(new Rect(x + padding, cy, w, lineH),
                    $"State: {state}", _labelStyle);
            }
            else
            {
                GUI.Label(new Rect(x + padding, cy, w, lineH),
                    "GridController: not found", _labelStyle);
            }
        }
    }
}
