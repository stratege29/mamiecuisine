using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Animated splash screen played once at application launch, before the main menu.
    ///
    /// Three sequential phases:
    ///
    ///   Phase 1 — Studio Logo (~2 s total)
    ///     Fade-in logo (0.5 s) → hold (1 s) → fade-out (0.5 s)
    ///
    ///   Phase 2 — Game Title (~3 s)
    ///     Terracotta background revealed; "MAMIE CUISINE" title punches in with
    ///     OutBack scale; subtitle fades in and slides up from below; Mamie portrait
    ///     and decorative icons pop in with stagger; title enters an ambient pulse loop.
    ///
    ///   Phase 3 — Touch to continue (up to 4 s auto-timeout)
    ///     "Touchez pour continuer" blinks; first tap OR auto-timeout triggers a
    ///     master fade-out and invokes the onComplete callback.
    ///
    /// Expected prefab hierarchy:
    ///   SplashScreenRoot                 (this MB, CanvasGroup = _masterCG)
    ///   |- PhaseStudio                   (GameObject = _phaseStudioRoot)
    ///   |   |- StudioLogo                (Image = _studioLogoImage, CanvasGroup = _studioLogoCG)
    ///   |- PhaseTitle                    (GameObject = _phaseTitleRoot)
    ///   |   |- TitleText                 (Component = _titleLabel, RectTransform = _titleRT)
    ///   |   |- SubtitleText              (Component = _subtitleLabel, RectTransform = _subtitleRT,
    ///   |   |                             CanvasGroup = _subtitleCG)
    ///   |   |- MamiePortrait             (Image = _mamiePortraitImage)
    ///   |   |- DecoLeft                  (Image = _decoLeftImage)
    ///   |   |- DecoRight                 (Image = _decoRightImage)
    ///   |- PhaseContinue                 (GameObject = _phaseContinueRoot)
    ///       |- ContinueText              (Component = _continueLabel, CanvasGroup = _continueCG)
    /// </summary>
    public class SplashScreenUI : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        // Serialized Fields
        // -----------------------------------------------------------------------

        [Header("Master Control")]
        [SerializeField] [Tooltip("CanvasGroup on the root object — drives the global alpha fade")]
        private CanvasGroup _masterCG;

        // ---- Phase 1 ----

        [Header("Phase 1 — Studio Logo")]
        [SerializeField] [Tooltip("Root GameObject for the studio logo phase")]
        private GameObject _phaseStudioRoot;

        [SerializeField] [Tooltip("Studio logo Image (placeholder)")]
        private Image _studioLogoImage;

        [SerializeField] [Tooltip("CanvasGroup on the studio logo Image for alpha control")]
        private CanvasGroup _studioLogoCG;

        [Header("Phase 1 — Timing")]
        [SerializeField] [Tooltip("Duration of studio logo fade-in (s)")]
        private float _logoFadeInDuration = 0.5f;

        [SerializeField] [Tooltip("Hold duration after the logo is fully visible (s)")]
        private float _logoHoldDuration = 1.0f;

        [SerializeField] [Tooltip("Duration of studio logo fade-out (s)")]
        private float _logoFadeOutDuration = 0.5f;

        // ---- Phase 2 ----

        [Header("Phase 2 — Title Screen")]
        [SerializeField] [Tooltip("Root GameObject for all title-phase elements")]
        private GameObject _phaseTitleRoot;

        [SerializeField] [Tooltip("'MAMIE CUISINE' title label (TMP or Text — not used at runtime, inspector only)")]
        private Component _titleLabel;

        [SerializeField] [Tooltip("RectTransform of the title label for scale-punch animation")]
        private RectTransform _titleRT;

        [SerializeField] [Tooltip("Subtitle label (TMP or Text — not used at runtime, inspector only)")]
        private Component _subtitleLabel;

        [SerializeField] [Tooltip("RectTransform of the subtitle Text for slide-up entrance")]
        private RectTransform _subtitleRT;

        [SerializeField] [Tooltip("CanvasGroup on the subtitle for alpha fade-in")]
        private CanvasGroup _subtitleCG;

        [SerializeField] [Tooltip("Circular Mamie portrait Image (placeholder, rounded sprite)")]
        private Image _mamiePortraitImage;

        [SerializeField] [Tooltip("Left decorative icon Image (spoon/fork placeholder)")]
        private Image _decoLeftImage;

        [SerializeField] [Tooltip("Right decorative icon Image (spoon/fork placeholder)")]
        private Image _decoRightImage;

        [SerializeField] [Tooltip("Ingredient icons scattered around the title (assigned by editor tool)")]
        private Image[] _ingredientImages;

        [Header("Phase 2 — Timing")]
        [SerializeField] [Tooltip("Duration of the title scale-punch entrance (s)")]
        private float _titlePunchDuration = 0.45f;

        [SerializeField] [Tooltip("Punch overshoot strength added on top of scale 1.0")]
        private float _titlePunchStrength = 0.25f;

        [SerializeField] [Tooltip("Duration of the subtitle fade + slide-up (s)")]
        private float _subtitleFadeDuration = 0.35f;

        [SerializeField] [Tooltip("Upward slide offset in pixels for the subtitle entrance")]
        private float _subtitleSlideOffset = 30f;

        [SerializeField] [Tooltip("Duration of the Mamie portrait pop-in (s)")]
        private float _portraitPopDuration = 0.40f;

        [SerializeField] [Tooltip("Duration of each decorative icon pop-in (s)")]
        private float _decoPopDuration = 0.35f;

        [SerializeField] [Tooltip("Stagger delay between left and right deco icon pop-ins (s)")]
        private float _decoStaggerDelay = 0.08f;

        [SerializeField] [Tooltip("Duration of each ingredient icon pop-in (s)")]
        private float _ingredientPopDuration = 0.35f;

        [SerializeField] [Tooltip("Stagger delay between ingredient icon pop-ins (s)")]
        private float _ingredientStaggerDelay = 0.06f;

        [SerializeField] [Tooltip("Amplitude of the ambient floating animation on ingredients (px)")]
        private float _ingredientFloatAmount = 12f;

        [SerializeField] [Tooltip("Duration of one float cycle per ingredient (s)")]
        private float _ingredientFloatDuration = 2.0f;

        [SerializeField] [Tooltip("Scale amount added on top of 1.0 for the ambient title pulse")]
        private float _titlePulseAmount = 0.04f;

        [SerializeField] [Tooltip("Duration of one half-cycle of the ambient title pulse (s)")]
        private float _titlePulseDuration = 1.2f;

        [SerializeField] [Tooltip("Hold time on the title screen before the continue prompt appears (s)")]
        private float _titleHoldDuration = 0.8f;

        // ---- Phase 3 ----

        [Header("Phase 3 — Continue Prompt")]
        [SerializeField] [Tooltip("Root GameObject for the 'touch to continue' prompt")]
        private GameObject _phaseContinueRoot;

        [SerializeField] [Tooltip("'Touchez pour continuer' label (TMP or Text — not used at runtime, inspector only)")]
        private Component _continueLabel;

        [SerializeField] [Tooltip("CanvasGroup on the continue Text for alpha blink")]
        private CanvasGroup _continueCG;

        [Header("Phase 3 — Timing")]
        [SerializeField] [Tooltip("Duration of one blink half-cycle on the continue prompt (s)")]
        private float _blinkDuration = 0.7f;

        [SerializeField] [Tooltip("Seconds to wait for a tap before auto-advancing to MainMenu")]
        private float _autoTimeoutDuration = 4.0f;

        [SerializeField] [Tooltip("Duration of the final master fade-out before handing over (s)")]
        private float _exitFadeDuration = 0.5f;

        // ---- Debug ----

        [Header("Callback")]
        [SerializeField] [Tooltip("Target GameObject to receive the completion message (e.g. LevelFlowManager)")]
        private GameObject _callbackTarget;

        [SerializeField] [Tooltip("SendMessage method name invoked on _callbackTarget when splash finishes")]
        private string _callbackMessage = "OnSplashComplete";

        [Header("Audio")]
        [SerializeField] [Tooltip("Sound played during Phase 1 (studio logo reveal)")]
        private AudioClip _studioLogoSFX;

        [SerializeField] [Tooltip("Sound played during Phase 2 (title screen reveal)")]
        private AudioClip _titleRevealSFX;

        [SerializeField] [Range(0f, 1f)] [Tooltip("Volume for splash SFX")]
        private float _sfxVolume = 0.85f;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable verbose console logging for this component")]
        private bool _enableDebugLogs = true;

        // -----------------------------------------------------------------------
        // Private State
        // -----------------------------------------------------------------------

        // Callback invoked after the exit fade completes.
        private Action _onCompleteCallback;

        // Guards against processing the exit transition twice.
        private bool _isExiting;

        // Handle to stop the main coroutine from Hide().
        private Coroutine _splashCoroutine;

        // Resting anchoredPosition of the subtitle cached before any animation.
        private Vector2 _subtitleRestPos;

        // Stable DOTween IDs — avoids per-frame string allocation.
        private const string ID_INTRO = "splash_intro";
        private const string ID_BLINK = "splash_blink";
        private const string ID_PULSE = "splash_pulse";
        private const string ID_INGREDIENT_FLOAT = "splash_ingredient_float";

        // Cached rest positions for ingredient ambient float.
        private Vector2[] _ingredientRestPositions;

        // Local AudioSource for splash SFX (independent of AudioManager singleton).
        private AudioSource _splashAudioSource;

        // -----------------------------------------------------------------------
        // Unity Lifecycle
        // -----------------------------------------------------------------------

        private void Awake()
        {
            // Cache subtitle baseline before any animation can displace it.
            if (_subtitleRT != null)
            {
                _subtitleRestPos = _subtitleRT.anchoredPosition;
            }

            // Cache ingredient rest positions for floating animation.
            if (_ingredientImages != null && _ingredientImages.Length > 0)
            {
                _ingredientRestPositions = new Vector2[_ingredientImages.Length];
                for (int i = 0; i < _ingredientImages.Length; i++)
                {
                    if (_ingredientImages[i] != null)
                    {
                        var rt = _ingredientImages[i].GetComponent<RectTransform>();
                        if (rt != null) _ingredientRestPositions[i] = rt.anchoredPosition;
                    }
                }
            }

            // Create a local AudioSource so splash sounds don't depend on AudioManager.
            _splashAudioSource = gameObject.AddComponent<AudioSource>();
            _splashAudioSource.playOnAwake = false;
            _splashAudioSource.loop = false;
            _splashAudioSource.volume = _sfxVolume;

            // Master canvas group starts OPAQUE to cover the scene from the very
            // first frame — prevents the map/other canvases from flashing before
            // the splash sequence begins its animations.
            if (_masterCG != null)
            {
                _masterCG.alpha          = 1f;
                _masterCG.blocksRaycasts = true;
                _masterCG.interactable   = false;
            }

            // Deactivate all phase roots so only what is needed is rendered.
            SetPhaseActive(false, false, false);

            if (_enableDebugLogs)
            {
                Debug.Log("[SplashScreenUI] Awake complete");
            }
        }

        private void OnDisable()
        {
            KillAllTweens();

            if (_splashCoroutine != null)
            {
                StopCoroutine(_splashCoroutine);
                _splashCoroutine = null;
            }
        }

        // -----------------------------------------------------------------------
        // Public API
        // -----------------------------------------------------------------------

        /// <summary>
        /// Parameterless overload for SendMessage compatibility.
        /// Uses the serialized _callbackTarget + _callbackMessage to notify when done.
        /// </summary>
        public void Show()
        {
            Show(null);
        }

        /// <summary>
        /// Activates and plays the full three-phase splash sequence.
        /// <paramref name="onComplete"/> is called once the exit transition finishes,
        /// signalling the caller (e.g. UIManager/GameManager) that the main menu can appear.
        /// Passing null is valid — the splash still plays correctly.
        /// </summary>
        public void Show(Action onComplete)
        {
            _onCompleteCallback = onComplete;
            _isExiting          = false;

            gameObject.SetActive(true);

            if (_masterCG != null)
            {
                _masterCG.alpha = 1f;
            }

            if (_splashCoroutine != null)
            {
                StopCoroutine(_splashCoroutine);
            }

            _splashCoroutine = StartCoroutine(RunSplashSequence());

            if (_enableDebugLogs)
            {
                Debug.Log("[SplashScreenUI] Show() — splash sequence started");
            }
        }

        /// <summary>
        /// Immediately hides the splash screen and kills all animations.
        /// Intended for external interruption only (e.g. QA skip shortcut).
        /// </summary>
        public void Hide()
        {
            KillAllTweens();

            if (_splashCoroutine != null)
            {
                StopCoroutine(_splashCoroutine);
                _splashCoroutine = null;
            }

            SetPhaseActive(false, false, false);

            if (_masterCG != null)
            {
                _masterCG.alpha = 0f;
            }

            gameObject.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[SplashScreenUI] Hide() — force-hidden");
            }
        }

        // -----------------------------------------------------------------------
        // Main Coroutine
        // -----------------------------------------------------------------------

        /// <summary>
        /// Drives the three phases sequentially.  Each phase activates only its own
        /// root so the canvas batch footprint stays minimal on budget devices.
        /// </summary>
        private IEnumerator RunSplashSequence()
        {
            // Master CG is already at alpha 1 from Awake/Show — no fade-in needed.
            // This ensures the splash covers the scene from the very first frame.
            if (_masterCG != null)
            {
                _masterCG.alpha          = 1f;
                _masterCG.blocksRaycasts = false;
            }

            // ------------------------------------------------------------------
            // Phase 1 — Studio Logo
            // ------------------------------------------------------------------
            if (_enableDebugLogs) Debug.Log("[SplashScreenUI] Phase 1 — Studio Logo");

            SetPhaseActive(true, false, false);
            ResetPhase1();
            PlaySplashClip(_studioLogoSFX);

            // The LoadingOverlay has been covering the screen since boot.
            // Now that Phase 1 is set up, fade the overlay out — the logo
            // will fade in simultaneously, creating a smooth crossfade.
            if (LoadingOverlay.Instance != null)
                LoadingOverlay.Instance.HideAfterFrames();

            if (_studioLogoCG != null)
            {
                yield return _studioLogoCG
                    .DOFade(1f, _logoFadeInDuration)
                    .SetEase(Ease.Linear)
                    .SetAutoKill(true)
                    .WaitForCompletion();
            }
            else
            {
                yield return new WaitForSeconds(_logoFadeInDuration);
            }

            yield return new WaitForSeconds(_logoHoldDuration);

            if (_studioLogoCG != null)
            {
                yield return _studioLogoCG
                    .DOFade(0f, _logoFadeOutDuration)
                    .SetEase(Ease.Linear)
                    .SetAutoKill(true)
                    .WaitForCompletion();
            }
            else
            {
                yield return new WaitForSeconds(_logoFadeOutDuration);
            }

            SetPhaseActive(false, false, false);

            // ------------------------------------------------------------------
            // Phase 2 — Game Title
            // ------------------------------------------------------------------
            if (_enableDebugLogs) Debug.Log("[SplashScreenUI] Phase 2 — Game Title");

            SetPhaseActive(false, true, false);
            ResetPhase2();
            PlaySplashClip(_titleRevealSFX);

            yield return BuildTitleSequence().WaitForCompletion();

            // Begin looping ambient animations (killed on exit).
            StartTitlePulse();
            StartIngredientFloat();

            yield return new WaitForSeconds(_titleHoldDuration);

            // ------------------------------------------------------------------
            // Skip Phase 3 (touch to continue) — go directly to map.
            // ------------------------------------------------------------------
            if (_enableDebugLogs) Debug.Log("[SplashScreenUI] Skipping Phase 3 — exiting to Map");

            yield return ExitSplash();
        }

        // -----------------------------------------------------------------------
        // Phase Resets
        // -----------------------------------------------------------------------

        private void ResetPhase1()
        {
            if (_studioLogoCG != null)
            {
                _studioLogoCG.alpha = 0f;
            }
        }

        private void ResetPhase2()
        {
            // Title starts at zero scale; the punch sequence will bring it to 1.
            if (_titleRT != null)
            {
                _titleRT.localScale = Vector3.zero;
            }

            // Subtitle starts transparent and shifted down.
            if (_subtitleCG != null)
            {
                _subtitleCG.alpha = 0f;
            }

            if (_subtitleRT != null)
            {
                _subtitleRT.anchoredPosition = _subtitleRestPos - new Vector2(0f, _subtitleSlideOffset);
            }

            // Portrait and deco icons start at zero scale.
            if (_mamiePortraitImage != null)
            {
                _mamiePortraitImage.transform.localScale = Vector3.zero;
            }

            if (_decoLeftImage != null)
            {
                _decoLeftImage.transform.localScale = Vector3.zero;
            }

            if (_decoRightImage != null)
            {
                _decoRightImage.transform.localScale = Vector3.zero;
            }

            // Ingredients start at zero scale.
            if (_ingredientImages != null)
            {
                for (int i = 0; i < _ingredientImages.Length; i++)
                {
                    if (_ingredientImages[i] != null)
                    {
                        _ingredientImages[i].transform.localScale = Vector3.zero;
                        if (_ingredientRestPositions != null && i < _ingredientRestPositions.Length)
                        {
                            var rt = _ingredientImages[i].GetComponent<RectTransform>();
                            if (rt != null) rt.anchoredPosition = _ingredientRestPositions[i];
                        }
                    }
                }
            }
        }

        private void ResetPhase3()
        {
            if (_continueCG != null)
            {
                _continueCG.alpha = 0f;
            }
        }

        // -----------------------------------------------------------------------
        // Phase 2 — DOTween Intro Sequence
        // -----------------------------------------------------------------------

        /// <summary>
        /// Builds and returns the Phase 2 title intro DOTween Sequence.
        /// The caller yields WaitForCompletion() on the returned sequence.
        ///
        /// Approximate timeline:
        ///   t=0.00  Title scales 0 → 1 OutBack overshoot             (0.45 s)
        ///   t=0.10  Haptic Light pulse on impact
        ///   t=0.30  Mamie portrait pops in OutElastic                 (0.40 s)
        ///   t=0.40  Subtitle fades in + slides up OutCubic            (0.35 s)
        ///   t=0.40  Left deco icon pops in OutBack                    (0.35 s)
        ///   t=0.48  Right deco icon pops in OutBack (staggered)       (0.35 s)
        ///   t=0.45  Title punch overshoot flourish                    (0.36 s)
        /// </summary>
        private Sequence BuildTitleSequence()
        {
            DOTween.Kill(ID_INTRO);

            Sequence seq = DOTween.Sequence()
                .SetId(ID_INTRO)
                .SetAutoKill(true);

            // Title: scale 0 → 1 with pronounced OutBack overshoot.
            if (_titleRT != null)
            {
                seq.Insert(0f, _titleRT
                    .DOScale(1f, _titlePunchDuration)
                    .SetEase(Ease.OutBack, 2.5f));
            }

            // Haptic feedback at the moment the title lands.
            seq.InsertCallback(0.10f, () => HapticManager.Light());

            // Mamie portrait: OutElastic pop-in, starts after title impact.
            if (_mamiePortraitImage != null)
            {
                seq.Insert(0.30f, _mamiePortraitImage.transform
                    .DOScale(1f, _portraitPopDuration)
                    .SetEase(Ease.OutElastic));
            }

            // Subtitle: fade in + slide up from below.
            if (_subtitleCG != null)
            {
                seq.Insert(0.40f, _subtitleCG
                    .DOFade(1f, _subtitleFadeDuration)
                    .SetEase(Ease.Linear));
            }

            if (_subtitleRT != null)
            {
                seq.Insert(0.40f, _subtitleRT
                    .DOAnchorPos(_subtitleRestPos, _subtitleFadeDuration)
                    .SetEase(Ease.OutCubic));
            }

            // Left deco icon: OutBack pop-in.
            if (_decoLeftImage != null)
            {
                seq.Insert(0.40f, _decoLeftImage.transform
                    .DOScale(1f, _decoPopDuration)
                    .SetEase(Ease.OutBack));
            }

            // Right deco icon: staggered behind the left.
            if (_decoRightImage != null)
            {
                seq.Insert(0.40f + _decoStaggerDelay, _decoRightImage.transform
                    .DOScale(1f, _decoPopDuration)
                    .SetEase(Ease.OutBack));
            }

            // Ingredient icons: staggered OutBack pop-in scattered around the title.
            if (_ingredientImages != null)
            {
                for (int i = 0; i < _ingredientImages.Length; i++)
                {
                    if (_ingredientImages[i] != null)
                    {
                        float startTime = 0.35f + i * _ingredientStaggerDelay;
                        seq.Insert(startTime, _ingredientImages[i].transform
                            .DOScale(1f, _ingredientPopDuration)
                            .SetEase(Ease.OutBack, 1.8f));
                    }
                }
            }

            // Secondary flourish punch on the title after the initial scale settles.
            if (_titleRT != null)
            {
                seq.Insert(0.45f, _titleRT
                    .DOPunchScale(Vector3.one * _titlePunchStrength,
                                  _titlePunchDuration * 0.8f,
                                  vibrato: 1,
                                  elasticity: 0.4f)
                    .SetAutoKill(true));
            }

            return seq;
        }

        // -----------------------------------------------------------------------
        // Looping Animations
        // -----------------------------------------------------------------------

        /// <summary>
        /// Starts an infinite yoyo scale pulse on the title, giving it a warm
        /// ambient "breathing" feel.  Must be killed before ExitSplash runs.
        /// </summary>
        private void StartTitlePulse()
        {
            if (_titleRT == null) return;

            DOTween.Kill(ID_PULSE);

            _titleRT.DOScale(1f + _titlePulseAmount, _titlePulseDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetId(ID_PULSE)
                .SetAutoKill(false);
        }

        /// <summary>
        /// Starts infinite ambient floating animations on ingredient icons.
        /// Each icon floats vertically with a staggered phase offset.
        /// </summary>
        private void StartIngredientFloat()
        {
            if (_ingredientImages == null || _ingredientRestPositions == null) return;

            DOTween.Kill(ID_INGREDIENT_FLOAT);

            for (int i = 0; i < _ingredientImages.Length; i++)
            {
                if (_ingredientImages[i] == null) continue;
                var rt = _ingredientImages[i].GetComponent<RectTransform>();
                if (rt == null) continue;

                // Alternate float direction for visual variety.
                float direction = (i % 2 == 0) ? 1f : -1f;
                Vector2 target = _ingredientRestPositions[i] +
                    new Vector2(0f, _ingredientFloatAmount * direction);

                // Stagger the start so they don't all bob in sync.
                float delay = i * 0.15f;

                rt.DOAnchorPos(target, _ingredientFloatDuration)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetId(ID_INGREDIENT_FLOAT)
                    .SetDelay(delay)
                    .SetAutoKill(false);
            }
        }

        /// <summary>
        /// Starts an infinite alpha yoyo blink on the continue prompt.
        /// Must be killed before ExitSplash runs.
        /// </summary>
        private void StartContinueBlink()
        {
            if (_continueCG == null) return;

            DOTween.Kill(ID_BLINK);

            _continueCG.alpha = 0f;

            _continueCG
                .DOFade(1f, _blinkDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetId(ID_BLINK)
                .SetAutoKill(false);
        }

        // -----------------------------------------------------------------------
        // Exit
        // -----------------------------------------------------------------------

        /// <summary>
        /// Stops all looping tweens, fades the master canvas group to zero,
        /// deactivates the splash, then invokes the completion callback so the
        /// caller can transition to the main menu.
        /// </summary>
        private IEnumerator ExitSplash()
        {
            if (_isExiting) yield break;
            _isExiting = true;

            // Stop looping animations.
            DOTween.Kill(ID_BLINK);
            DOTween.Kill(ID_PULSE);
            DOTween.Kill(ID_INGREDIENT_FLOAT);

            // Disable input.
            if (_masterCG != null)
            {
                _masterCG.blocksRaycasts = false;
                _masterCG.interactable   = false;
            }

            // Do NOT fade masterCG to transparent here. The splash stays visible
            // while the LoadingOverlay fades in during the Map scene load.
            // When SceneLoader activates the Map scene (Single mode), MainMenu
            // unloads and the splash is destroyed naturally — always behind
            // the fully-opaque overlay, so the player never sees a flash.

            if (_enableDebugLogs)
            {
                Debug.Log("[SplashScreenUI] Exit complete — invoking callback");
            }

            // Notify via Action callback (programmatic callers).
            Action cb = _onCompleteCallback;
            _onCompleteCallback = null;
            cb?.Invoke();

            // Notify via SendMessage (inspector-wired callback target).
            if (_callbackTarget != null && !string.IsNullOrEmpty(_callbackMessage))
            {
                _callbackTarget.SendMessage(_callbackMessage,
                    SendMessageOptions.DontRequireReceiver);
            }

            // Don't deactivate or hide — scene unload handles cleanup.
            yield break;
        }

        // -----------------------------------------------------------------------
        // Helpers
        // -----------------------------------------------------------------------

        /// <summary>
        /// Activates or deactivates each phase root independently.
        /// Keeping inactive phases disabled avoids unnecessary canvas draw calls.
        /// </summary>
        private void SetPhaseActive(bool studio, bool title, bool continuePrompt)
        {
            if (_phaseStudioRoot   != null) _phaseStudioRoot.SetActive(studio);
            if (_phaseTitleRoot    != null) _phaseTitleRoot.SetActive(title);
            if (_phaseContinueRoot != null) _phaseContinueRoot.SetActive(continuePrompt);
        }

        /// <summary>
        /// Plays a splash SFX clip on the local AudioSource.
        /// Null-safe — silently skips if clip or source is missing.
        /// </summary>
        private void PlaySplashClip(AudioClip clip)
        {
            if (clip == null || _splashAudioSource == null) return;
            _splashAudioSource.PlayOneShot(clip, _sfxVolume);
        }

        /// <summary>
        /// Kills every tween this component may have created.
        /// Called from OnDisable() and Hide() to prevent leaked animations.
        /// </summary>
        private void KillAllTweens()
        {
            DOTween.Kill(ID_INTRO);
            DOTween.Kill(ID_BLINK);
            DOTween.Kill(ID_PULSE);
            DOTween.Kill(ID_INGREDIENT_FLOAT);
            DOTween.Kill("splash_exit");

            if (_titleRT            != null) _titleRT.DOKill();
            if (_subtitleRT         != null) _subtitleRT.DOKill();
            if (_studioLogoCG       != null) DOTween.Kill(_studioLogoCG);
            if (_subtitleCG         != null) DOTween.Kill(_subtitleCG);
            if (_continueCG         != null) DOTween.Kill(_continueCG);
            if (_masterCG           != null) DOTween.Kill(_masterCG);
            if (_mamiePortraitImage != null) _mamiePortraitImage.transform.DOKill();
            if (_decoLeftImage      != null) _decoLeftImage.transform.DOKill();
            if (_decoRightImage     != null) _decoRightImage.transform.DOKill();

            if (_ingredientImages != null)
            {
                foreach (var img in _ingredientImages)
                {
                    if (img != null) img.transform.DOKill();
                }
            }
        }
    }
}
