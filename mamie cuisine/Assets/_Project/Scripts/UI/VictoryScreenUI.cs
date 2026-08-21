using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Gameplay;
using MamieCuisine.Audio;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// World-class juicy victory screen with orchestrated celebration sequence.
    ///
    /// Timeline:
    ///   t=0.0  Gold screen flash + heavy haptic + background fade in
    ///   t=0.3  "BRAVO!" slam from top with bounce + screen shake
    ///   t=0.7  Dish name elastic pop-in
    ///   t=1.0  Score counter rolls 0 → final + stage breakdown slides in
    ///   t=1.8  Star 1 slam (scale 0→2.5→1) + flash + haptic + SFX
    ///   t=2.2  Star 2 slam + escalated pitch
    ///   t=2.6  Star 3 slam + golden flash + confetti burst
    ///   t=3.0  Cauris counter fly-roll + coin SFX
    ///   t=3.5  Buttons slide in from bottom + gentle pulse
    ///
    /// All UI elements are prefab-placed (no runtime UI creation).
    /// Receives data via ShowVictory(VictoryData) SendMessage call.
    /// </summary>
    public class VictoryScreenUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Root")]
        [SerializeField] private CanvasGroup _rootCanvasGroup;
        [SerializeField] private RectTransform _panelRect;

        [Header("Text Labels")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private RectTransform _titleRect;
        [SerializeField] private TextMeshProUGUI _dishNameText;
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _caurisText;

        [Header("Dish Display")]
        [SerializeField] private Image _dishImage;
        [SerializeField] private RectTransform _dishImageRect;
        [SerializeField] private Image _dishGlow;
        [SerializeField] private RectTransform _dishGlowRect;

        [Header("Stage Breakdown")]
        [SerializeField] private TextMeshProUGUI _kitchenScoreText;
        [SerializeField] private TextMeshProUGUI _kitchenFireText;
        [SerializeField] private TextMeshProUGUI _kitchenCascadeText;
        [SerializeField] private RectTransform _breakdownSection;
        [SerializeField] private TextMeshProUGUI _mamieScoreText;
        [SerializeField] private GameObject _mamieBreakdownSection;

        [Header("Star Display")]
        [SerializeField] private RectTransform[] _starTransforms = new RectTransform[3];
        [SerializeField] private Image[] _starImages = new Image[3];
        [Tooltip("Inactive (grey) sprite for unearned stars")]
        [SerializeField] private Sprite _starInactiveSprite;
        [Tooltip("Active (gold) sprite for earned stars")]
        [SerializeField] private Sprite _starActiveSprite;

        [Header("Cauris Display")]
        [SerializeField] private RectTransform _caurisSection;
        [Tooltip("Pre-placed cauris coin icons for fly-in animation (6-8 recommended)")]
        [SerializeField] private RectTransform[] _caurisFlyIcons;
        [Tooltip("Position the coins fly FROM (center of screen)")]
        [SerializeField] private RectTransform _caurisFlyOrigin;
        [Tooltip("Position the coins fly TO (the cauris counter)")]
        [SerializeField] private RectTransform _caurisFlyTarget;

        [Header("Buttons")]
        [SerializeField] private Button _continueButton;
        [SerializeField] private RectTransform _continueButtonRect;
        [SerializeField] private Button _nextLevelButton;
        [SerializeField] private RectTransform _nextLevelButtonRect;

        [Header("Confetti")]
        [Tooltip("ParticleSystem placed on this Canvas for confetti celebration")]
        [SerializeField] private ParticleSystem _confettiParticles;
        [Tooltip("Lighter confetti for 1-2 star victories")]
        [SerializeField] private ParticleSystem _confettiLightParticles;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip _sfxStarDing;
        [SerializeField] private AudioClip _sfxCaurisCoin;
        [SerializeField] private AudioClip _sfxBravoSlam;
        [SerializeField] private AudioClip _sfxPerfect;

        [Header("Timing (seconds)")]
        [SerializeField] private float _flashDelay = 0.0f;
        [SerializeField] private float _titleDelay = 0.3f;
        [SerializeField] private float _dishNameDelay = 0.7f;
        [SerializeField] private float _scoreDelay = 1.0f;
        [SerializeField] private float _scoreDuration = 0.8f;
        [SerializeField] private float _firstStarDelay = 1.8f;
        [SerializeField] private float _starInterval = 0.4f;
        [SerializeField] private float _caurisDelay = 3.0f;
        [SerializeField] private float _buttonsDelay = 3.5f;

        #endregion

        #region Private State

        private VictoryData _currentData;
        private Sequence _masterSequence;

        // Gold flash color for screen flash events
        private static readonly Color GoldFlash = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color WhiteFlash = new Color(1f, 1f, 1f, 1f);

        // Star SFX pitch escalation
        private static readonly float[] StarPitches = { 1.0f, 1.15f, 1.3f };

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_continueButton != null)
                _continueButton.onClick.AddListener(OnContinueClicked);

            if (_nextLevelButton != null)
                _nextLevelButton.onClick.AddListener(OnNextLevelClicked);

            // Hide everything at start
            HideAllElements();
        }

        private bool _victoryVisible;

        private void Update()
        {
            if (!_victoryVisible) return;

            var mouse = Mouse.current;
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (!clicked)
            {
                var touch = Touchscreen.current;
                if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                    clicked = true;
            }
            if (!clicked) return;

            // Never intercept a tap that lands ON a UI element: the EventSystem
            // delivers that click to the element itself. Without this guard, a
            // tap on "Niveau Suivant" (bottom zone) was swallowed by this
            // handler and routed to Continue → back to the map.
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            if (eventSystem != null && eventSystem.IsPointerOverGameObject()) return;
            var touchNow = Touchscreen.current;
            if (eventSystem != null && touchNow != null && touchNow.primaryTouch.press.isPressed
                && eventSystem.IsPointerOverGameObject(touchNow.primaryTouch.touchId.ReadValue()))
                return;

            if (_continueButton != null && _continueButton.interactable)
            {
                Vector2 pos = mouse != null ? mouse.position.ReadValue()
                    : Touchscreen.current.primaryTouch.position.ReadValue();

                if (pos.y < Screen.height * 0.4f)
                {
                    OnContinueClicked();
                    return;
                }
            }
        }

        private void OnDestroy()
        {
            KillSequence();

            if (_continueButton != null)
                _continueButton.onClick.RemoveListener(OnContinueClicked);

            if (_nextLevelButton != null)
                _nextLevelButton.onClick.RemoveListener(OnNextLevelClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Displays the victory screen with full juicy celebration sequence.
        /// Called via SendMessage from LevelFlowManager.
        /// </summary>
        public void ShowVictory(VictoryData data)
        {
            if (data == null)
            {
                Debug.LogError("[VictoryScreenUI] ShowVictory called with null data");
                return;
            }

            _currentData = data;
            _victoryVisible = true;

            // Activate the screen (elements hidden individually)
            gameObject.SetActive(true);

            // Prepare all elements in hidden state
            HideAllElements();
            PrepareTexts(data);

            // Build and play the master celebration sequence
            KillSequence();
            _masterSequence = BuildCelebrationSequence(data);
            _masterSequence.Play();

            // Diagnostic: warn about missing star references
            for (int i = 0; i < _starTransforms.Length; i++)
            {
                if (_starTransforms[i] == null)
                    Debug.LogWarning($"[VictoryScreenUI] _starTransforms[{i}] is null! Stars won't display. " +
                        "Run 'Mamie Cuisine > Victory > Wire Victory References Only'.");
            }
            if (_starActiveSprite == null)
                Debug.LogWarning("[VictoryScreenUI] _starActiveSprite is null! Earned stars will render as gold rectangles.");
            if (_starInactiveSprite == null)
                Debug.LogWarning("[VictoryScreenUI] _starInactiveSprite is null! Unearned stars will render as grey rectangles.");

            Debug.Log($"[VictoryScreenUI] Victory celebration started: {data.DishName}, Score: {data.Score}, " +
                      $"Stars: {data.Stars}, Cauris: +{data.CaurisEarned}");
        }

        #endregion

        #region Celebration Sequence Builder

        private Sequence BuildCelebrationSequence(VictoryData data)
        {
            int starsToShow = Mathf.Clamp(data.Stars, 0, 3);
            Sequence seq = DOTween.Sequence();

            // ── t=0.0: Gold flash + haptic + background fade in ──────────────
            seq.InsertCallback(_flashDelay, () =>
            {
                GameEvents.Publish(new GameEvents.ScreenFlashEvent
                {
                    FlashColor = GoldFlash,
                    Alpha = 0.35f,
                    Duration = 0.25f
                });
                HapticsManager.Heavy();
            });

            // Background fade in
            if (_rootCanvasGroup != null)
            {
                _rootCanvasGroup.alpha = 0f;
                seq.Insert(_flashDelay,
                    DOTween.To(() => _rootCanvasGroup.alpha, a => _rootCanvasGroup.alpha = a, 1f, 0.3f)
                           .SetEase(Ease.OutCubic));
            }

            // Panel scale pop
            if (_panelRect != null)
            {
                _panelRect.localScale = Vector3.one * 0.8f;
                seq.Insert(_flashDelay,
                    _panelRect.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack));
            }

            // ── t=0.3: "BRAVO!" slam from top ───────────────────────────────
            seq.InsertCallback(_titleDelay, () =>
            {
                PlaySFX(_sfxBravoSlam, 1f, 1f);
                HapticsManager.Medium();
            });

            if (_titleRect != null)
            {
                Vector2 titleEnd = _titleRect.anchoredPosition;
                _titleRect.anchoredPosition = titleEnd + Vector2.up * 400f;
                _titleText.gameObject.SetActive(true);

                seq.Insert(_titleDelay,
                    DOTween.To(() => _titleRect.anchoredPosition,
                               v => _titleRect.anchoredPosition = v,
                               titleEnd, 0.45f)
                           .SetEase(Ease.OutBounce));

                // Punch scale on landing
                seq.Insert(_titleDelay + 0.45f,
                    _titleRect.DOPunchScale(Vector3.one * 0.15f, 0.3f, 2, 0.5f));

                // Subtle screen shake on slam
                seq.InsertCallback(_titleDelay + 0.35f, () =>
                {
                    if (_panelRect != null)
                        TweenPresets.ShakeAnchoredPosition(_panelRect, 5f, 0.2f);
                });
            }

            // ── t=0.7: Dish name elastic pop-in ─────────────────────────────
            if (_dishNameText != null)
            {
                _dishNameText.transform.localScale = Vector3.zero;
                _dishNameText.gameObject.SetActive(true);

                seq.Insert(_dishNameDelay,
                    _dishNameText.transform.DOScale(Vector3.one, 0.5f)
                                           .SetEase(Ease.OutElastic));
            }

            // ── t=0.9: Dish image dramatic entrance ─────────────────────
            if (_dishImageRect != null && _dishImage != null && _dishImage.sprite != null)
            {
                _dishImageRect.gameObject.SetActive(true);
                _dishImageRect.localScale = Vector3.zero;
                _dishImage.color = new Color(1f, 1f, 1f, 0f);

                // Scale slam: 0 → 1.3 → 1.0 with rotation wiggle
                Sequence dishSeq = DOTween.Sequence();
                dishSeq.Append(
                    _dishImageRect.DOScale(Vector3.one * 1.3f, 0.25f)
                                  .SetEase(Ease.OutQuad));
                dishSeq.Join(
                    _dishImage.DOFade(1f, 0.15f));
                dishSeq.Append(
                    _dishImageRect.DOScale(Vector3.one, 0.4f)
                                  .SetEase(Ease.OutElastic));
                // Subtle rotation wiggle
                dishSeq.Insert(0.2f,
                    _dishImageRect.DORotate(new Vector3(0, 0, -5f), 0.1f)
                                  .SetEase(Ease.OutQuad)
                                  .SetLoops(4, LoopType.Yoyo));
                // Punch on settle
                dishSeq.Append(
                    _dishImageRect.DOPunchScale(Vector3.one * 0.08f, 0.3f, 2, 0.5f));

                seq.Insert(_dishNameDelay + 0.2f, dishSeq);

                // Screen flash on dish reveal
                seq.InsertCallback(_dishNameDelay + 0.35f, () =>
                {
                    GameEvents.Publish(new GameEvents.ScreenFlashEvent
                    {
                        FlashColor = WhiteFlash,
                        Alpha = 0.2f,
                        Duration = 0.15f
                    });
                    HapticsManager.Medium();
                });

                // Glow behind dish: continuous slow rotation + pulse
                if (_dishGlowRect != null && _dishGlow != null)
                {
                    _dishGlowRect.gameObject.SetActive(true);
                    _dishGlow.color = new Color(1f, 0.85f, 0.2f, 0f);
                    _dishGlowRect.localScale = Vector3.one * 0.5f;

                    seq.Insert(_dishNameDelay + 0.3f,
                        _dishGlow.DOFade(0.4f, 0.4f));
                    seq.Insert(_dishNameDelay + 0.3f,
                        _dishGlowRect.DOScale(Vector3.one * 1.2f, 0.5f)
                                     .SetEase(Ease.OutCubic));
                    // Continuous slow rotation
                    seq.InsertCallback(_dishNameDelay + 0.5f, () =>
                    {
                        _dishGlowRect.DORotate(new Vector3(0, 0, 360f), 8f, RotateMode.FastBeyond360)
                                     .SetEase(Ease.Linear)
                                     .SetLoops(-1, LoopType.Restart);
                    });
                    // Gentle glow pulse
                    seq.InsertCallback(_dishNameDelay + 0.7f, () =>
                    {
                        _dishGlow.DOFade(0.25f, 1.2f)
                                 .SetEase(Ease.InOutSine)
                                 .SetLoops(-1, LoopType.Yoyo);
                    });
                }
            }

            // ── t=1.0: Score counter rolls 0 → final ────────────────────────
            if (_scoreText != null)
            {
                _scoreText.gameObject.SetActive(true);
                _scoreText.text = "Score: 0";

                int targetScore = data.Score;
                int currentScore = 0;
                seq.Insert(_scoreDelay,
                    DOTween.To(() => currentScore,
                               x =>
                               {
                                   currentScore = x;
                                   _scoreText.text = $"Score: {x:N0}";
                               },
                               targetScore, _scoreDuration)
                           .SetEase(Ease.OutCubic));

                // Punch on counter finish
                seq.Insert(_scoreDelay + _scoreDuration,
                    _scoreText.transform.DOPunchScale(Vector3.one * 0.1f, 0.2f, 1, 0.5f));
            }

            // Stage breakdown slide in from left
            if (_breakdownSection != null)
            {
                Vector2 breakdownEnd = _breakdownSection.anchoredPosition;
                _breakdownSection.anchoredPosition = breakdownEnd + Vector2.left * 300f;
                _breakdownSection.gameObject.SetActive(true);

                seq.Insert(_scoreDelay + 0.2f,
                    DOTween.To(() => _breakdownSection.anchoredPosition,
                               v => _breakdownSection.anchoredPosition = v,
                               breakdownEnd, 0.4f)
                           .SetEase(Ease.OutCubic));
            }

            // ── t=1.8+: Stars slam one by one ───────────────────────────────
            for (int i = 0; i < 3; i++)
            {
                float starTime = _firstStarDelay + i * _starInterval;
                bool earned = i < starsToShow;
                int starIndex = i; // Capture for lambda

                if (_starTransforms[i] == null) continue;

                // Start invisible
                _starTransforms[i].localScale = Vector3.zero;
                _starTransforms[i].gameObject.SetActive(true);

                // Set correct sprite
                if (_starImages[i] != null)
                {
                    Sprite targetSprite = earned ? _starActiveSprite : _starInactiveSprite;
                    _starImages[i].sprite = targetSprite;

                    if (targetSprite != null)
                    {
                        // Normal mode: tint the sprite
                        _starImages[i].preserveAspect = true;
                        _starImages[i].color = earned ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                    }
                    else
                    {
                        // Fallback: no sprite available — render as colored rectangle
                        _starImages[i].preserveAspect = false;
                        _starImages[i].color = earned ? GoldFlash : new Color(0.45f, 0.42f, 0.38f, 0.4f);
                        Debug.LogWarning($"[VictoryScreenUI] Star {i} sprite is null " +
                            $"({(earned ? "_starActiveSprite" : "_starInactiveSprite")} missing). " +
                            "Assign sprites in Inspector or run 'Mamie Cuisine > Victory > Wire Victory References Only'.");
                    }
                }

                if (earned)
                {
                    // ── EARNED STAR: dramatic slam ──
                    // Scale: 0 → 2.5 (fast) → 1.0 (elastic settle)
                    Sequence starSeq = DOTween.Sequence();
                    starSeq.Append(
                        _starTransforms[i].DOScale(Vector3.one * 2.5f, 0.12f)
                                          .SetEase(Ease.OutQuad));
                    starSeq.Append(
                        _starTransforms[i].DOScale(Vector3.one, 0.35f)
                                          .SetEase(Ease.OutElastic));
                    // Rotation wiggle on settle
                    starSeq.Insert(0.12f,
                        _starTransforms[i].DORotate(new Vector3(0, 0, -10f), 0.08f)
                                          .SetEase(Ease.OutQuad)
                                          .SetLoops(4, LoopType.Yoyo));

                    seq.Insert(starTime, starSeq);

                    // Flash + haptic + SFX per star
                    float pitch = StarPitches[Mathf.Min(starIndex, StarPitches.Length - 1)];
                    seq.InsertCallback(starTime, () =>
                    {
                        PlaySFX(_sfxStarDing, 1f, pitch);

                        GameEvents.Publish(new GameEvents.ScreenFlashEvent
                        {
                            FlashColor = WhiteFlash,
                            Alpha = 0.15f,
                            Duration = 0.1f
                        });
                    });

                    // Haptic escalation: light → medium → heavy
                    seq.InsertCallback(starTime, () =>
                    {
                        switch (starIndex)
                        {
                            case 0: HapticsManager.Light(); break;
                            case 1: HapticsManager.Medium(); break;
                            case 2: HapticsManager.Heavy(); break;
                        }
                    });

                    // 3rd star: golden moment + confetti burst
                    if (starIndex == 2)
                    {
                        seq.InsertCallback(starTime + 0.15f, () =>
                        {
                            GameEvents.Publish(new GameEvents.ScreenFlashEvent
                            {
                                FlashColor = GoldFlash,
                                Alpha = 0.3f,
                                Duration = 0.2f
                            });
                            HapticsManager.Success();
                            PlaySFX(_sfxPerfect, 1f, 1f);

                            if (_confettiParticles != null)
                            {
                                _confettiParticles.Clear();
                                _confettiParticles.Play();
                            }
                        });
                    }
                }
                else
                {
                    // ── UNEARNED STAR: gentle fade-in ──
                    seq.Insert(starTime,
                        _starTransforms[i].DOScale(Vector3.one, 0.3f)
                                          .SetEase(Ease.OutCubic));
                }
            }

            // Light confetti for 1-2 star victories
            if (starsToShow > 0 && starsToShow < 3)
            {
                float confettiTime = _firstStarDelay + (starsToShow - 1) * _starInterval + 0.15f;
                seq.InsertCallback(confettiTime, () =>
                {
                    if (_confettiLightParticles != null)
                    {
                        _confettiLightParticles.Clear();
                        _confettiLightParticles.Play();
                    }
                });
            }

            // ── t=3.0: Cauris fly-in + counter roll ─────────────────────────
            float caurisTime = _caurisDelay;
            if (_caurisText != null && data.CaurisEarned > 0)
            {
                _caurisText.gameObject.SetActive(true);
                _caurisText.text = "+0 Cauris";

                // Fly pre-placed coin icons from origin to target
                if (_caurisFlyIcons != null && _caurisFlyOrigin != null && _caurisFlyTarget != null)
                {
                    int iconCount = Mathf.Min(_caurisFlyIcons.Length, 8);
                    for (int i = 0; i < iconCount; i++)
                    {
                        if (_caurisFlyIcons[i] == null) continue;

                        // Capture loop variable for lambda safety
                        int idx = i;
                        float iconDelay = caurisTime + idx * 0.06f;
                        RectTransform coin = _caurisFlyIcons[idx];

                        // Position at origin, hidden
                        coin.anchoredPosition = _caurisFlyOrigin.anchoredPosition;
                        coin.localScale = Vector3.zero;
                        coin.gameObject.SetActive(true);

                        // Random offset for organic feel
                        Vector2 randomOffset = new Vector2(
                            Random.Range(-30f, 30f),
                            Random.Range(-30f, 30f));

                        Sequence coinSeq = DOTween.Sequence();

                        // Pop in at origin
                        coinSeq.Append(
                            coin.DOScale(Vector3.one, 0.1f)
                                .SetEase(Ease.OutBack));

                        // Fly to target
                        Vector2 target = _caurisFlyTarget.anchoredPosition;
                        coinSeq.Append(
                            DOTween.To(() => coin.anchoredPosition,
                                       v => coin.anchoredPosition = v,
                                       target + randomOffset * 0.3f, 0.3f)
                                   .SetEase(Ease.InQuad));

                        // Scale down on arrival
                        coinSeq.Insert(0.1f + 0.2f,
                            coin.DOScale(Vector3.zero, 0.12f)
                                .SetEase(Ease.InBack));

                        // SFX + haptic on landing
                        coinSeq.AppendCallback(() =>
                        {
                            PlaySFX(_sfxCaurisCoin, 0.6f, 1f + idx * 0.05f);
                            HapticsManager.Light();
                        });

                        seq.Insert(iconDelay, coinSeq);
                    }
                }

                // Counter rolls up synchronized with coin arrivals
                int currentCauris = 0;
                int targetCauris = data.CaurisEarned;
                float counterStart = caurisTime + 0.25f;
                float counterDuration = Mathf.Max(0.4f, _caurisFlyIcons != null ? _caurisFlyIcons.Length * 0.06f + 0.2f : 0.5f);

                seq.Insert(counterStart,
                    DOTween.To(() => currentCauris,
                               x =>
                               {
                                   currentCauris = x;
                                   _caurisText.text = $"+{x:N0} Cauris";
                               },
                               targetCauris, counterDuration)
                           .SetEase(Ease.OutCubic));

                // Punch the cauris text on complete
                seq.Insert(counterStart + counterDuration,
                    _caurisText.transform.DOPunchScale(Vector3.one * 0.15f, 0.3f, 2, 0.5f));
            }
            else if (_caurisText != null)
            {
                // Zero cauris: just show quietly
                seq.InsertCallback(caurisTime, () =>
                {
                    _caurisText.gameObject.SetActive(true);
                    _caurisText.text = "+0 Cauris";
                    TweenPresets.PopIn(_caurisText.transform);
                });
            }

            // Cauris section slide in
            if (_caurisSection != null && _caurisSection != _caurisText?.rectTransform)
            {
                Vector2 caurisEnd = _caurisSection.anchoredPosition;
                _caurisSection.anchoredPosition = caurisEnd + Vector2.right * 200f;
                _caurisSection.gameObject.SetActive(true);

                seq.Insert(caurisTime - 0.1f,
                    DOTween.To(() => _caurisSection.anchoredPosition,
                               v => _caurisSection.anchoredPosition = v,
                               caurisEnd, 0.35f)
                           .SetEase(Ease.OutCubic));
            }

            // ── t=3.5: Buttons slide in from bottom + pulse ─────────────────
            AppendButtonAnimation(seq, _continueButton, _continueButtonRect, _buttonsDelay);
            AppendButtonAnimation(seq, _nextLevelButton, _nextLevelButtonRect, _buttonsDelay + 0.12f);

            // Safety: ensure interactable after sequence
            seq.OnComplete(() =>
            {
                if (_continueButton != null) _continueButton.interactable = true;
                if (_nextLevelButton != null) _nextLevelButton.interactable = true;
            });

            seq.SetAutoKill(true);
            seq.SetUpdate(true); // Unscaled time (works even if TimeScale = 0)
            return seq;
        }

        #endregion

        #region Animation Helpers

        private void AppendButtonAnimation(Sequence seq, Button button, RectTransform rect, float time)
        {
            if (button == null || rect == null) return;

            button.interactable = false;
            button.gameObject.SetActive(true);

            Vector2 buttonEnd = rect.anchoredPosition;
            rect.anchoredPosition = buttonEnd + Vector2.down * 200f;
            rect.localScale = Vector3.one;

            // Slide in from bottom
            seq.Insert(time,
                DOTween.To(() => rect.anchoredPosition,
                           v => rect.anchoredPosition = v,
                           buttonEnd, 0.4f)
                       .SetEase(Ease.OutBack));

            // Gentle attention pulse after landing + enable button
            seq.InsertCallback(time + 0.5f, () =>
            {
                TweenPresets.StartPulse(rect, 0.03f, 0.8f);
                if (button != null) button.interactable = true;
            });
        }

        private void HideAllElements()
        {
            if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 0f;

            HideElement(_titleText);
            HideElement(_dishNameText);
            HideElement(_dishImage);
            if (_dishGlow != null) _dishGlow.gameObject.SetActive(false);
            HideElement(_scoreText);
            HideElement(_caurisText);
            HideElement(_kitchenScoreText);
            HideElement(_kitchenFireText);
            HideElement(_kitchenCascadeText);

            if (_breakdownSection != null)
                _breakdownSection.gameObject.SetActive(false);

            if (_mamieBreakdownSection != null)
                _mamieBreakdownSection.SetActive(false);

            for (int i = 0; i < _starTransforms.Length; i++)
            {
                if (_starTransforms[i] != null)
                {
                    _starTransforms[i].localScale = Vector3.zero;
                    _starTransforms[i].gameObject.SetActive(false);
                }
            }

            if (_caurisFlyIcons != null)
            {
                for (int i = 0; i < _caurisFlyIcons.Length; i++)
                {
                    if (_caurisFlyIcons[i] != null)
                        _caurisFlyIcons[i].gameObject.SetActive(false);
                }
            }

            if (_caurisSection != null)
                _caurisSection.gameObject.SetActive(false);

            HideButton(_continueButton);
            HideButton(_nextLevelButton);

            if (_confettiParticles != null) _confettiParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_confettiLightParticles != null) _confettiLightParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static void HideElement(Component comp)
        {
            if (comp != null)
                comp.gameObject.SetActive(false);
        }

        private static void HideButton(Button btn)
        {
            if (btn != null)
            {
                btn.gameObject.SetActive(false);
                btn.interactable = false;
            }
        }

        private void PrepareTexts(VictoryData data)
        {
            if (_titleText != null)
                _titleText.text = "BRAVO!";

            if (_dishNameText != null)
                _dishNameText.text = data.DishName;

            // Dish image
            if (_dishImage != null)
            {
                if (data.DishSprite != null)
                {
                    _dishImage.sprite = data.DishSprite;
                    _dishImage.color = Color.white;
                    _dishImage.preserveAspect = true;
                }
                else
                {
                    _dishImage.gameObject.SetActive(false);
                }
            }

            // Stage breakdown (shown as part of score section)
            if (_kitchenScoreText != null)
                _kitchenScoreText.text = $"Cuisine: {data.KitchenScore} pts";

            if (_kitchenFireText != null)
                _kitchenFireText.text = $"Feu moyen: {data.KitchenAvgFire:F0}%";

            if (_kitchenCascadeText != null)
                _kitchenCascadeText.text = $"Cascades x3+: {data.KitchenCascadeX3}";

            // Mamie breakdown hidden (MamieChallenge removed)
            if (_mamieBreakdownSection != null)
                _mamieBreakdownSection.SetActive(false);
        }

        private void PlaySFX(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(clip, volume, 5, pitch);
        }

        private void KillSequence()
        {
            if (_masterSequence != null && _masterSequence.IsActive())
            {
                _masterSequence.Kill();
                _masterSequence = null;
            }

            // Kill fade tween on root canvas group (AnimateOut)
            DOTween.Kill("victory_fadeout");
            if (_rootCanvasGroup != null) _rootCanvasGroup.DOKill();

            // Kill any lingering tweens on child elements
            if (_panelRect != null) _panelRect.DOKill();
            if (_titleRect != null) _titleRect.DOKill();
            if (_dishImageRect != null) _dishImageRect.DOKill();
            if (_dishGlowRect != null) _dishGlowRect.DOKill();
            if (_dishGlow != null) _dishGlow.DOKill();
            if (_continueButtonRect != null) TweenPresets.StopPulse(_continueButtonRect);
            if (_nextLevelButtonRect != null) TweenPresets.StopPulse(_nextLevelButtonRect);

            for (int i = 0; i < _starTransforms.Length; i++)
            {
                if (_starTransforms[i] != null)
                    _starTransforms[i].DOKill();
            }
        }

        #endregion

        #region Event Handlers

        private void OnContinueClicked()
        {
            Debug.Log("[VictoryScreenUI] Continue button clicked");

            // Button press feedback
            if (_continueButtonRect != null)
                TweenPresets.PunchScale(_continueButtonRect, 0.15f);
            HapticsManager.Light();

            var flowManager = FindFirstObjectByType<LevelFlowManager>();
            if (flowManager != null)
            {
                flowManager.SendMessage("OnVictoryContinue", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[VictoryScreenUI] LevelFlowManager not found in scene");
            }

            // Animate out
            AnimateOut();
        }

        private void OnNextLevelClicked()
        {
            Debug.Log("[VictoryScreenUI] Next level button clicked");

            if (_nextLevelButtonRect != null)
                TweenPresets.PunchScale(_nextLevelButtonRect, 0.15f);
            HapticsManager.Light();

            var flowManager = FindFirstObjectByType<LevelFlowManager>();
            if (flowManager != null)
            {
                flowManager.SendMessage("OnNextLevel", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[VictoryScreenUI] LevelFlowManager not found in scene");
            }

            AnimateOut();
        }

        private void AnimateOut()
        {
            _victoryVisible = false;
            KillSequence();

            // Disable buttons immediately to prevent double-tap
            if (_continueButton != null) _continueButton.interactable = false;
            if (_nextLevelButton != null) _nextLevelButton.interactable = false;

            // Stop confetti
            if (_confettiParticles != null) _confettiParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_confettiLightParticles != null) _confettiLightParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            if (_rootCanvasGroup != null)
            {
                DOTween.Kill("victory_fadeout");
                DOTween.To(() => _rootCanvasGroup.alpha, a => _rootCanvasGroup.alpha = a, 0f, 0.25f)
                       .SetId("victory_fadeout")
                       .SetEase(Ease.InCubic)
                       .SetUpdate(true)
                       .OnComplete(() => { if (this != null) gameObject.SetActive(false); });
            }
            else
            {
                if (_panelRect != null)
                {
                    _panelRect.DOScale(Vector3.one * 0.8f, 0.2f)
                              .SetEase(Ease.InBack)
                              .SetUpdate(true)
                              .OnComplete(() => gameObject.SetActive(false));
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
        }

        #endregion
    }
}
