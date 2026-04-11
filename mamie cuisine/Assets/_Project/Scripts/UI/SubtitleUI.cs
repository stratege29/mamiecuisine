using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Subtitle system for Mamie voice comments and hostess dialogues.
    /// Displays text at the bottom of the screen, non-intrusive to gameplay.
    ///
    /// Features:
    /// - On/Off toggle via PlayerPrefs ("SubtitlesEnabled")
    /// - Adjustable font size via PlayerPrefs ("SubtitleSize")
    /// - Positioned at bottom of screen, above safe area
    /// - Auto-hides after duration
    /// - Subscribes to SubtitleEvent and VoiceCommentEvent
    /// </summary>
    public class SubtitleUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] private GameObject _subtitlePanel;
        [SerializeField] private TextMeshProUGUI _subtitleText;
        [SerializeField] private CanvasGroup _canvasGroup;

        [Header("Settings")]
        [SerializeField] [Tooltip("Default font size for subtitles")]
        private int _defaultFontSize = 24;

        [SerializeField] [Tooltip("Small font size option")]
        private int _smallFontSize = 18;

        [SerializeField] [Tooltip("Large font size option")]
        private int _largeFontSize = 32;

        [SerializeField] [Tooltip("Fade duration for show/hide (seconds)")]
        private float _fadeDuration = 0.2f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Coroutine _hideCoroutine;
        private Coroutine _fadeCoroutine;
        private bool _subtitlesEnabled;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_subtitlePanel != null)
            {
                _subtitlePanel.SetActive(false);
            }

            EnsureReadableStyle();
            LoadSettings();
        }

        /// <summary>
        /// Forces a readable subtitle style regardless of how the panel was
        /// authored in the scene: semi-opaque dark background + white TMP with
        /// outline + word wrap. Previously the text was rendered dark-on-black
        /// with no background, which made Mamie's lines unreadable in-game.
        /// </summary>
        private void EnsureReadableStyle()
        {
            // 1. Panel background: add an Image if missing, ensure it is visible.
            if (_subtitlePanel != null)
            {
                var bg = _subtitlePanel.GetComponent<Image>();
                if (bg == null) bg = _subtitlePanel.AddComponent<Image>();
                // Only override if the current color is essentially transparent.
                if (bg.color.a < 0.35f)
                    bg.color = new Color(0f, 0f, 0f, 0.72f);
                bg.raycastTarget = false;
            }

            // 2. Text: white + wrap + comfortable size.
            if (_subtitleText != null)
            {
                _subtitleText.color            = Color.white;
                _subtitleText.alignment        = TextAlignmentOptions.Center;
                _subtitleText.textWrappingMode = TextWrappingModes.Normal;
                _subtitleText.overflowMode     = TextOverflowModes.Overflow;
                _subtitleText.raycastTarget    = false;

                // fontMaterial access forces a per-instance material so
                // outlineWidth is safe to set (same caveat as UITypography).
                try
                {
                    var _ = _subtitleText.fontMaterial;
                    _subtitleText.outlineWidth = 0.2f;
                    _subtitleText.outlineColor = new Color(0f, 0f, 0f, 1f);
                }
                catch { /* outline is cosmetic, swallow */ }
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.SubtitleEvent>(OnSubtitleEvent);
            GameEvents.Subscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.SubtitleEvent>(OnSubtitleEvent);
            GameEvents.Unsubscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows subtitle text with optional auto-hide duration.
        /// </summary>
        public void ShowSubtitle(string text, float duration = 0f)
        {
            if (!_subtitlesEnabled) return;

            if (_hideCoroutine != null)
            {
                StopCoroutine(_hideCoroutine);
                _hideCoroutine = null;
            }

            if (_subtitleText != null)
            {
                _subtitleText.text = text;
            }

            if (_subtitlePanel != null)
            {
                _subtitlePanel.SetActive(true);
            }

            FadeIn();

            if (duration > 0f)
            {
                _hideCoroutine = StartCoroutine(HideAfterDelay(duration));
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[SubtitleUI] Showing: \"{text}\" (duration: {duration}s)");
            }
        }

        /// <summary>
        /// Hides subtitle immediately.
        /// </summary>
        public void HideSubtitle()
        {
            if (_hideCoroutine != null)
            {
                StopCoroutine(_hideCoroutine);
                _hideCoroutine = null;
            }

            FadeOut();

            if (_enableDebugLogs)
            {
                Debug.Log("[SubtitleUI] Hidden.");
            }
        }

        /// <summary>
        /// Enables or disables subtitles.
        /// </summary>
        public void SetEnabled(bool enabled)
        {
            _subtitlesEnabled = enabled;
            PlayerPrefs.SetInt("SubtitlesEnabled", enabled ? 1 : 0);
            PlayerPrefs.Save();

            if (!enabled)
            {
                HideSubtitle();
            }
        }

        /// <summary>
        /// Sets the subtitle font size. 0=small, 1=default, 2=large.
        /// </summary>
        public void SetSize(int sizeIndex)
        {
            int fontSize = sizeIndex switch
            {
                0 => _smallFontSize,
                2 => _largeFontSize,
                _ => _defaultFontSize
            };

            if (_subtitleText != null)
            {
                _subtitleText.fontSize = fontSize;
            }

            PlayerPrefs.SetInt("SubtitleSize", sizeIndex);
            PlayerPrefs.Save();
        }

        #endregion

        #region Event Handlers

        private void OnSubtitleEvent(GameEvents.SubtitleEvent evt)
        {
            if (evt.Show)
            {
                ShowSubtitle(evt.Text, evt.Duration);
            }
            else
            {
                HideSubtitle();
            }
        }

        private void OnVoiceComment(GameEvents.VoiceCommentEvent evt)
        {
            ShowSubtitle(evt.PhraseText, GameConstants.SUBTITLE_DEFAULT_DURATION);
        }

        #endregion

        #region Private Methods

        private void LoadSettings()
        {
            _subtitlesEnabled = PlayerPrefs.GetInt("SubtitlesEnabled", 1) == 1;

            int sizeIndex = PlayerPrefs.GetInt("SubtitleSize", 1);
            int fontSize = sizeIndex switch
            {
                0 => _smallFontSize,
                2 => _largeFontSize,
                _ => _defaultFontSize
            };

            if (_subtitleText != null)
            {
                _subtitleText.fontSize = fontSize;
            }
        }

        private void FadeIn()
        {
            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
            }
            _fadeCoroutine = StartCoroutine(FadeCanvasGroup(1f));
        }

        private void FadeOut()
        {
            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
            }
            _fadeCoroutine = StartCoroutine(FadeCanvasGroup(0f));
        }

        private IEnumerator FadeCanvasGroup(float targetAlpha)
        {
            if (_canvasGroup == null)
            {
                if (targetAlpha <= 0f && _subtitlePanel != null)
                {
                    _subtitlePanel.SetActive(false);
                }
                yield break;
            }

            float startAlpha = _canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < _fadeDuration)
            {
                elapsed += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / _fadeDuration);
                yield return null;
            }

            _canvasGroup.alpha = targetAlpha;

            if (targetAlpha <= 0f && _subtitlePanel != null)
            {
                _subtitlePanel.SetActive(false);
            }

            _fadeCoroutine = null;
        }

        private IEnumerator HideAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            FadeOut();
            _hideCoroutine = null;
        }

        #endregion
    }
}
