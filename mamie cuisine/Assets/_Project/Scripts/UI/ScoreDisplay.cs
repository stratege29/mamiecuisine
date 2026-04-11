using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using DG.Tweening;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Animated score counter for the HUD.
    ///
    /// On each ScoreChangedEvent:
    ///   - Score rolls from previous value to new value (DOTween counter, 0.4s)
    ///   - PunchScale 1.2x on the label
    ///   - Text color flashes yellow for 0.2s then returns to white
    ///
    /// Attach to the score Text in the HUD.
    /// Phase 1 — task 1.3.1.
    /// </summary>
    public class ScoreDisplay : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TextMeshProUGUI _scoreText;

        [Header("Tuning")]
        [SerializeField] private float _rollDuration  = 0.4f;
        [SerializeField] private float _flashDuration = 0.2f;
        [SerializeField] private float _punchStrength = 0.2f;
        [SerializeField] private float _punchDuration = 0.3f;
        [SerializeField] private Color _flashColor    = new Color(1f, 0.9f, 0f); // gold-yellow

        private int   _displayedScore;
        private Tween _rollTween;
        private Tween _punchTween;
        private Tween _flashTween;

        private void Awake()
        {
            if (_scoreText == null)
                _scoreText = GetComponent<TextMeshProUGUI>();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.ScoreChangedEvent>(OnScoreChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.ScoreChangedEvent>(OnScoreChanged);
        }

        private void OnDestroy()
        {
            _rollTween?.Kill();
            _punchTween?.Kill();
            _flashTween?.Kill();
        }

        /// <summary>
        /// Force-sets the displayed score without animation (call at level start).
        /// </summary>
        public void SetScore(int score)
        {
            _displayedScore = score;
            if (_scoreText != null)
                _scoreText.text = score.ToString("N0");
        }

        private void OnScoreChanged(GameEvents.ScoreChangedEvent evt)
        {
            AnimateToScore(evt.PreviousScore, evt.NewScore);
        }

        private void AnimateToScore(int from, int to)
        {
            if (_scoreText == null) return;

            // Kill any in-progress roll first
            _rollTween?.Kill();

            int current = from;
            _rollTween = DOTween.To(
                    () => current,
                    x => { current = x; _scoreText.text = x.ToString("N0"); },
                    to,
                    _rollDuration)
                .SetEase(Ease.OutCubic)
                .SetAutoKill(true);

            _displayedScore = to;

            // Punch scale
            _punchTween?.Kill();
            transform.localScale = Vector3.one;
            _punchTween = transform.DOPunchScale(Vector3.one * _punchStrength, _punchDuration, 1, 0.5f)
                                   .SetAutoKill(true);

            // Color flash
            _flashTween?.Kill();
            _scoreText.color = _flashColor;
            _flashTween = DOTween.To(
                    () => _scoreText.color,
                    c => _scoreText.color = c,
                    Color.white,
                    _flashDuration)
                .SetEase(Ease.OutCubic)
                .SetAutoKill(true);
        }
    }
}
