using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Speech bubble displayed above the power-up slots during gameplay.
    /// Lives on a dedicated MamieBubble_Canvas (always active, independent of HUDs).
    /// Subscribes to VoiceCommentEvent — works in both Market and Kitchen phases.
    ///
    /// IMPORTANT: This script must be on the Canvas root (always active).
    /// The _bubbleGroup child is what gets shown/hidden via CanvasGroup alpha.
    /// Never SetActive(false) on this script's gameObject or events are lost.
    /// </summary>
    public class MamieBubbleUI : MonoBehaviour
    {
        [Header("Bubble")]
        [SerializeField] private CanvasGroup _bubbleGroup;
        [SerializeField] private Image _bubbleBackground;
        [SerializeField] private Image _bubbleTail;

        [Header("Text")]
        [SerializeField] private Text _bubbleText;

        [Header("Timing")]
        [SerializeField] private float _typingSpeed = 30f;
        [SerializeField] private float _displayDuration = 3f;
        [SerializeField] private float _fadeInDuration = 0.15f;
        [SerializeField] private float _fadeOutDuration = 0.3f;

        [Header("Colors")]
        [SerializeField] private Color _bubbleColor = new Color(0.95f, 0.92f, 0.85f, 0.95f);
        [SerializeField] private Color _textColor   = new Color(0.20f, 0.12f, 0.05f, 1.00f);

        private Coroutine _activeRoutine;

        private void Awake()
        {
            ApplyColors();
            HideBubble();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        private void OnVoiceComment(GameEvents.VoiceCommentEvent evt)
        {
            if (string.IsNullOrEmpty(evt.PhraseText)) return;

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
                KillBubbleTweens();
                HideBubble();
            }

            _activeRoutine = StartCoroutine(ShowBubble(evt.PhraseText));
        }

        private IEnumerator ShowBubble(string phrase)
        {
            if (_bubbleGroup == null) yield break;

            // Show container and reset
            _bubbleGroup.alpha = 0f;
            _bubbleGroup.blocksRaycasts = false;
            _bubbleGroup.interactable = false;

            if (_bubbleText != null)
                _bubbleText.text = string.Empty;

            // Fade in
            KillBubbleTweens();
            _bubbleGroup.DOFade(1f, _fadeInDuration).SetEase(Ease.OutQuad);
            yield return new WaitForSeconds(_fadeInDuration);

            // Type text letter-by-letter
            int visibleCount = 0;
            float charAccumulator = 0f;
            int totalChars = phrase.Length;

            while (visibleCount < totalChars)
            {
                charAccumulator += _typingSpeed * Time.deltaTime;
                int newCount = Mathf.Min(Mathf.FloorToInt(charAccumulator), totalChars);
                if (newCount > visibleCount)
                {
                    visibleCount = newCount;
                    if (_bubbleText != null)
                        _bubbleText.text = phrase.Substring(0, visibleCount);
                }
                yield return null;
            }

            // Ensure full phrase displayed
            if (_bubbleText != null)
                _bubbleText.text = phrase;

            // Hold
            float elapsed = 0f;
            while (elapsed < _displayDuration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Fade out
            KillBubbleTweens();
            _bubbleGroup.DOFade(0f, _fadeOutDuration).SetEase(Ease.InQuad);
            yield return new WaitForSeconds(_fadeOutDuration);

            HideBubble();
            _activeRoutine = null;
        }

        private void HideBubble()
        {
            if (_bubbleGroup == null) return;
            _bubbleGroup.alpha = 0f;
            _bubbleGroup.blocksRaycasts = false;
            _bubbleGroup.interactable = false;
            if (_bubbleText != null)
                _bubbleText.text = string.Empty;
        }

        private void KillBubbleTweens()
        {
            if (_bubbleGroup != null)
                DOTween.Kill(_bubbleGroup);
        }

        private void ApplyColors()
        {
            if (_bubbleBackground != null)
                _bubbleBackground.color = _bubbleColor;
            if (_bubbleTail != null)
                _bubbleTail.color = _bubbleColor;
            if (_bubbleText != null)
                _bubbleText.color = _textColor;
        }
    }
}
