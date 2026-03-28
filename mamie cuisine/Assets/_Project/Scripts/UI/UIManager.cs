using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Singleton managing all Canvas layers for Mamie Cuisine.
    /// Guarantees Z-ordering: Background < Gameplay < HUD < Popup < Overlay.
    ///
    /// Each managed Canvas needs a CanvasGroup for alpha/interactability control
    /// (UIManager adds one automatically if absent).
    ///
    /// Responds to GameStateChangedEvent and PauseStateChangedEvent to show/hide
    /// appropriate layers automatically.
    ///
    /// Usage:
    ///   UIManager.Instance.ShowLayer(CanvasLayer.Popup);
    ///   UIManager.Instance.FadeInLayer(CanvasLayer.Overlay, 0.3f, () => Debug.Log("done"));
    ///   UIManager.Instance.HideLayer(CanvasLayer.HUD);
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        // Layer Enum
        // -----------------------------------------------------------------------

        public enum CanvasLayer
        {
            Background = 0,
            Gameplay   = 1,
            HUD        = 2,
            Popup      = 3,
            Overlay    = 4
        }

        // -----------------------------------------------------------------------
        // Singleton
        // -----------------------------------------------------------------------

        private static UIManager _instance;
        public static UIManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindFirstObjectByType<UIManager>();
                return _instance;
            }
        }

        // -----------------------------------------------------------------------
        // Inspector
        // -----------------------------------------------------------------------

        [Header("Canvas Layer Roots")]
        [SerializeField] private Canvas _backgroundCanvas;
        [SerializeField] private Canvas _gameplayCanvas;
        [SerializeField] private Canvas _hudCanvas;
        [SerializeField] private Canvas _popupCanvas;
        [SerializeField] private Canvas _overlayCanvas;

        [Header("Sorting Orders")]
        [SerializeField] private int _backgroundOrder = 0;
        [SerializeField] private int _gameplayOrder   = 10;
        [SerializeField] private int _hudOrder        = 20;
        [SerializeField] private int _popupOrder      = 30;
        [SerializeField] private int _overlayOrder    = 40;

        [Header("Transition")]
        [SerializeField] private float _defaultFadeDuration = 0.20f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        // -----------------------------------------------------------------------
        // Private state
        // -----------------------------------------------------------------------

        private readonly Dictionary<CanvasLayer, Canvas>      _canvases     = new();
        private readonly Dictionary<CanvasLayer, CanvasGroup> _groups       = new();
        private readonly Dictionary<CanvasLayer, Tween>       _activeTweens = new();

        // -----------------------------------------------------------------------
        // Unity lifecycle
        // -----------------------------------------------------------------------

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            RegisterLayer(CanvasLayer.Background, _backgroundCanvas, _backgroundOrder);
            RegisterLayer(CanvasLayer.Gameplay,   _gameplayCanvas,   _gameplayOrder);
            RegisterLayer(CanvasLayer.HUD,        _hudCanvas,        _hudOrder);
            RegisterLayer(CanvasLayer.Popup,      _popupCanvas,      _popupOrder);
            RegisterLayer(CanvasLayer.Overlay,    _overlayCanvas,    _overlayOrder);

            // Hide everything during Boot — layers are revealed when MainMenu state fires.
            HideLayer(CanvasLayer.Background);
            HideLayer(CanvasLayer.Gameplay);
            HideLayer(CanvasLayer.HUD);
            HideLayer(CanvasLayer.Popup);
            HideLayer(CanvasLayer.Overlay);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
        }

        private void OnDestroy()
        {
            foreach (var t in _activeTweens.Values)
                t?.Kill();
        }

        // -----------------------------------------------------------------------
        // Public API — instant
        // -----------------------------------------------------------------------

        /// <summary>Show a layer instantly (alpha 1, interactable).</summary>
        public void ShowLayer(CanvasLayer layer)
        {
            SetAlphaInstant(layer, 1f);
            SetInteractable(layer, true);
            if (_enableDebugLogs) Debug.Log($"[UIManager] ShowLayer: {layer}");
        }

        /// <summary>Hide a layer instantly (alpha 0, non-interactable).</summary>
        public void HideLayer(CanvasLayer layer)
        {
            SetAlphaInstant(layer, 0f);
            SetInteractable(layer, false);
            if (_enableDebugLogs) Debug.Log($"[UIManager] HideLayer: {layer}");
        }

        // -----------------------------------------------------------------------
        // Public API — animated
        // -----------------------------------------------------------------------

        /// <summary>Fade a layer in over duration seconds.</summary>
        public void FadeInLayer(CanvasLayer layer, float duration = -1f, Action onComplete = null)
        {
            if (duration < 0f) duration = _defaultFadeDuration;
            if (!_groups.TryGetValue(layer, out var group)) return;
            SetInteractable(layer, true);
            KillFadeTween(layer);
            _activeTweens[layer] = DOTween.To(() => group.alpha, a => group.alpha = a, 1f, duration)
                                        .SetEase(Ease.Linear)
                                        .SetAutoKill(true)
                                        .OnComplete(() => onComplete?.Invoke());
            if (_enableDebugLogs) Debug.Log($"[UIManager] FadeInLayer: {layer} ({duration}s)");
        }

        /// <summary>Fade a layer out over duration seconds. Sets non-interactable on complete.</summary>
        public void FadeOutLayer(CanvasLayer layer, float duration = -1f, Action onComplete = null)
        {
            if (duration < 0f) duration = _defaultFadeDuration;
            if (!_groups.TryGetValue(layer, out var group)) return;
            KillFadeTween(layer);
            _activeTweens[layer] = DOTween.To(() => group.alpha, a => group.alpha = a, 0f, duration)
                                        .SetEase(Ease.Linear)
                                        .SetAutoKill(true)
                                        .OnComplete(() =>
                                        {
                                            SetInteractable(layer, false);
                                            onComplete?.Invoke();
                                        });
            if (_enableDebugLogs) Debug.Log($"[UIManager] FadeOutLayer: {layer} ({duration}s)");
        }

        // -----------------------------------------------------------------------
        // Public API — queries
        // -----------------------------------------------------------------------

        /// <summary>True if the layer's CanvasGroup alpha > 0.5.</summary>
        public bool IsLayerVisible(CanvasLayer layer)
        {
            if (_groups.TryGetValue(layer, out var g)) return g.alpha > 0.5f;
            return false;
        }

        /// <summary>Returns the Canvas for a given layer, or null if not registered.</summary>
        public Canvas GetCanvas(CanvasLayer layer)
        {
            _canvases.TryGetValue(layer, out var c);
            return c;
        }

        // -----------------------------------------------------------------------
        // Event handlers
        // -----------------------------------------------------------------------

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (_enableDebugLogs)
                Debug.Log($"[UIManager] State: {evt.PreviousState} → {evt.NewState}");

            switch (evt.NewState)
            {
                case GameState.Boot:
                    HideLayer(CanvasLayer.Background);
                    HideLayer(CanvasLayer.Gameplay);
                    HideLayer(CanvasLayer.HUD);
                    HideLayer(CanvasLayer.Popup);
                    HideLayer(CanvasLayer.Overlay);
                    break;

                case GameState.MainMenu:
                    ShowLayer(CanvasLayer.Background);
                    ShowLayer(CanvasLayer.HUD);
                    HideLayer(CanvasLayer.Popup);
                    FadeOutLayer(CanvasLayer.Overlay);
                    break;

                case GameState.Market:
                case GameState.Kitchen:
                    ShowLayer(CanvasLayer.Gameplay);
                    ShowLayer(CanvasLayer.HUD);
                    HideLayer(CanvasLayer.Popup);
                    FadeOutLayer(CanvasLayer.Overlay);
                    break;

                case GameState.Loading:
                    FadeInLayer(CanvasLayer.Overlay);
                    HideLayer(CanvasLayer.Popup);
                    break;

                case GameState.Results:
                    HideLayer(CanvasLayer.HUD);
                    FadeOutLayer(CanvasLayer.Overlay);
                    break;
            }
        }

        private void OnPauseStateChanged(GameEvents.PauseStateChangedEvent evt)
        {
            if (evt.IsPaused)
                FadeInLayer(CanvasLayer.Overlay);
            // Resume is handled by PauseMenuUI (countdown overlay then hide)
        }

        // -----------------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------------

        private void RegisterLayer(CanvasLayer layer, Canvas canvas, int sortingOrder)
        {
            if (canvas == null)
            {
                if (_enableDebugLogs)
                    Debug.LogWarning($"[UIManager] Canvas for layer {layer} is not assigned.");
                return;
            }

            canvas.overrideSorting = true;
            canvas.sortingOrder    = sortingOrder;

            var group = canvas.GetComponent<CanvasGroup>() ?? canvas.gameObject.AddComponent<CanvasGroup>();

            _canvases[layer] = canvas;
            _groups[layer]   = group;
        }

        private void SetAlphaInstant(CanvasLayer layer, float alpha)
        {
            KillFadeTween(layer);
            if (_groups.TryGetValue(layer, out var g)) g.alpha = alpha;
        }

        private void SetInteractable(CanvasLayer layer, bool interactable)
        {
            if (_groups.TryGetValue(layer, out var g))
            {
                g.interactable   = interactable;
                g.blocksRaycasts = interactable;
            }
        }

        private void KillFadeTween(CanvasLayer layer)
        {
            if (_activeTweens.TryGetValue(layer, out var t))
            {
                t?.Kill();
                _activeTweens.Remove(layer);
            }
        }
    }
}
