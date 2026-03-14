using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Renders a rising liquid overlay on the beverage grid.
    /// - Semi-transparent colored quad that rises from the bottom of the grid
    /// - Tints submerged tiles with a water color
    /// - Placed as a child of the BeverageGridController (world space)
    /// </summary>
    public class BeverageLiquidOverlay : MonoBehaviour
    {
        [Header("Liquid Visual")]
        [SerializeField] private Color _liquidColor = new Color(0.2f, 0.5f, 1f, 0.35f);
        [SerializeField] private Color _dangerColor = new Color(1f, 0.2f, 0.1f, 0.4f);
        [SerializeField] private float _dangerThreshold = 0.75f;
        [SerializeField] private float _lerpSpeed = 4f;

        [Header("Submerged Tile Tint")]
        [SerializeField] private Color _submergedTint = new Color(0.5f, 0.7f, 1f, 1f);

        private SpriteRenderer _liquidQuad;
        private GridView _gridView;
        private GridData _gridData;
        private float _targetLevel;
        private float _currentLevel;
        private bool _isActive;

        /// <summary>
        /// Called by BeverageGridController after the grid is set up.
        /// Activates the overlay immediately (no need to wait for StageStartedEvent).
        /// </summary>
        public void Initialize(GridView gridView, GridData gridData, Color beverageLiquidColor)
        {
            _gridView = gridView;
            _gridData = gridData;
            _liquidColor = new Color(beverageLiquidColor.r, beverageLiquidColor.g, beverageLiquidColor.b, 0.3f);
            _dangerColor = new Color(
                Mathf.Min(1f, beverageLiquidColor.r + 0.4f),
                beverageLiquidColor.g * 0.3f,
                beverageLiquidColor.b * 0.3f,
                0.4f);

            CreateLiquidQuad();
            _isActive = true;
            _targetLevel = 0f;
            _currentLevel = 0f;
            UpdateQuadVisual();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.LiquidLevelChangedEvent>(OnLiquidLevelChanged);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.LiquidLevelChangedEvent>(OnLiquidLevelChanged);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt)
        {
            if (evt.StageType != "Beverage") return;
            _isActive = false;
            if (_liquidQuad != null)
                _liquidQuad.enabled = false;
        }

        private void OnLiquidLevelChanged(GameEvents.LiquidLevelChangedEvent evt)
        {
            _targetLevel = evt.CurrentLevel;
        }

        private void Update()
        {
            if (!_isActive || _gridView == null) return;

            _currentLevel = Mathf.Lerp(_currentLevel, _targetLevel, Time.deltaTime * _lerpSpeed);
            UpdateQuadVisual();
            TintSubmergedTiles();
        }

        private void CreateLiquidQuad()
        {
            if (_liquidQuad != null) return;

            var quadGO = new GameObject("LiquidOverlay");
            quadGO.transform.SetParent(transform, false);

            _liquidQuad = quadGO.AddComponent<SpriteRenderer>();
            _liquidQuad.sprite = CreateSquareSprite();
            _liquidQuad.color = _liquidColor;
            _liquidQuad.sortingOrder = 5; // Above tiles (default 0)
        }

        private void UpdateQuadVisual()
        {
            if (_liquidQuad == null || _gridView == null) return;

            float totalW = _gridView.TotalWidth + _gridView.CellStep * 0.5f;
            float totalH = _gridView.TotalHeight;
            float gridBottomY = -totalH / 2f;

            float fillHeight = Mathf.Max(totalH * _currentLevel, 0.01f);

            // Scale and position the quad — z=-0.1 to render in front of tiles
            _liquidQuad.transform.localScale = new Vector3(totalW, fillHeight, 1f);
            _liquidQuad.transform.localPosition = new Vector3(0f, gridBottomY + fillHeight / 2f, -0.1f);

            // Color shifts to danger as it rises
            Color targetColor = _currentLevel >= _dangerThreshold
                ? Color.Lerp(_liquidColor, _dangerColor, (_currentLevel - _dangerThreshold) / (1f - _dangerThreshold))
                : _liquidColor;
            _liquidQuad.color = targetColor;

            _liquidQuad.enabled = _currentLevel > 0.01f;
        }

        private void TintSubmergedTiles()
        {
            if (_gridView == null || _gridData == null) return;

            float totalH = _gridView.TotalHeight;
            float waterLocalY = (-totalH / 2f) + totalH * _currentLevel;

            for (int c = 0; c < _gridData.Cols; c++)
            {
                for (int r = 0; r < _gridData.Rows; r++)
                {
                    var pos = new Vector2Int(c, r);
                    var view = _gridView.GetTileViewAt(pos);
                    if (view == null) continue;

                    // Tile Y in local space relative to grid center
                    float tileLocalY = _gridView.GridToWorldPosition(c, r).y - transform.position.y;
                    bool isSubmerged = tileLocalY < waterLocalY;

                    var sr = view.GetComponent<SpriteRenderer>();
                    if (sr == null) continue;

                    if (isSubmerged)
                    {
                        Color baseColor = TileTypeHelper.GetColorForType(view.TileType);
                        float depth = Mathf.Clamp01((waterLocalY - tileLocalY) / (_gridView.CellStep * 2f));
                        sr.color = Color.Lerp(baseColor, _submergedTint, depth * 0.5f);
                    }
                    else
                    {
                        sr.color = TileTypeHelper.GetColorForType(view.TileType);
                    }
                }
            }
        }

        private static Sprite _squareSprite;
        private static Sprite CreateSquareSprite()
        {
            if (_squareSprite != null) return _squareSprite;

            var tex = new Texture2D(4, 4);
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();

            _squareSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f, 4f);
            _squareSprite.name = "LiquidSquare";
            return _squareSprite;
        }
    }
}
