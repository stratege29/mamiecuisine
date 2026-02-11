using UnityEngine;
using UnityEngine.InputSystem;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Debug control panel using OnGUI. Allows regenerating grid, changing size, removing tiles.
    /// Toggle with F2.
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
        [SerializeField] private bool _showPanel = true;
        [SerializeField] private GridController _gridController;

        private int _cols = 7;
        private int _rows = 8;
        private int _numTileTypes = 3;
        private GUIStyle _bgStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;
        private bool _stylesInitialized;

        private void Start()
        {
            if (_gridController == null)
                _gridController = FindAnyObjectByType<GridController>();

            if (_gridController != null)
            {
                _cols = _gridController.Cols;
                _rows = _gridController.Rows;
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f2Key.wasPressedThisFrame)
                _showPanel = !_showPanel;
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
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };
            _labelStyle.normal.textColor = Color.white;

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            _stylesInitialized = true;
        }

        private void OnGUI()
        {
            if (!_showPanel) return;
            InitStyles();

            if (_gridController == null)
                _gridController = FindAnyObjectByType<GridController>();

            float panelW = 240f;
            float panelH = 300f;
            float x = Screen.width - panelW - 10f;
            float y = 10f;
            float padding = 10f;
            float lineH = 26f;
            float sliderH = 20f;

            GUI.Box(new Rect(x, y, panelW, panelH), GUIContent.none, _bgStyle);

            float cx = x + padding;
            float cy = y + padding;
            float contentW = panelW - padding * 2;

            GUI.Label(new Rect(cx, cy, contentW, lineH), "DEBUG PANEL", _labelStyle);
            cy += lineH + 4;

            bool isAnimating = _gridController != null && _gridController.IsAnimating;

            // Regenerate button
            GUI.enabled = !isAnimating && _gridController != null;
            if (GUI.Button(new Rect(cx, cy, contentW, lineH), "Regenerate Grid", _buttonStyle))
            {
                _gridController.RegenerateGrid();
            }
            cy += lineH + 8;

            // Columns slider
            GUI.enabled = true;
            GUI.Label(new Rect(cx, cy, contentW, sliderH),
                $"Columns: {_cols}", _labelStyle);
            cy += sliderH;
            _cols = Mathf.RoundToInt(GUI.HorizontalSlider(
                new Rect(cx, cy, contentW, sliderH), _cols, 4, 10));
            cy += sliderH + 4;

            // Rows slider
            GUI.Label(new Rect(cx, cy, contentW, sliderH),
                $"Rows: {_rows}", _labelStyle);
            cy += sliderH;
            _rows = Mathf.RoundToInt(GUI.HorizontalSlider(
                new Rect(cx, cy, contentW, sliderH), _rows, 4, 12));
            cy += sliderH + 4;

            // Tile types slider
            GUI.Label(new Rect(cx, cy, contentW, sliderH),
                $"Tile Types: {_numTileTypes}", _labelStyle);
            cy += sliderH;
            _numTileTypes = Mathf.RoundToInt(GUI.HorizontalSlider(
                new Rect(cx, cy, contentW, sliderH), _numTileTypes, 2, 7));
            cy += sliderH + 8;

            // Apply size button
            GUI.enabled = !isAnimating && _gridController != null;
            if (GUI.Button(new Rect(cx, cy, contentW, lineH), "Apply Size", _buttonStyle))
            {
                _gridController.SetGridSize(_cols, _rows, _numTileTypes);
            }
            cy += lineH + 8;

            // Remove random tile button
            if (GUI.Button(new Rect(cx, cy, contentW, lineH), "Remove Random Tile", _buttonStyle))
            {
                RemoveRandomTile();
            }

            GUI.enabled = true;
        }

        private void RemoveRandomTile()
        {
            if (_gridController == null || _gridController.GridData == null) return;

            var grid = _gridController.GridData;
            // Collect non-empty positions
            var positions = new System.Collections.Generic.List<Vector2Int>();
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    if (!grid.GetCell(c, r).IsEmpty)
                        positions.Add(new Vector2Int(c, r));
                }
            }

            if (positions.Count > 0)
            {
                var pos = positions[Random.Range(0, positions.Count)];
                _gridController.RemoveTileAt(pos);
            }
        }
    }
}
