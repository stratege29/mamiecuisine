using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Composes and animates Mamie's face from sprite parts.
    /// Handles expressions, idle animations (blink, breath, pupil drift), and reactions.
    /// </summary>
    public class MamieFaceController : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Face Parts")]
        [SerializeField] private Image _faceImage;
        [SerializeField] private Image _hairImage;
        [SerializeField] private Image _eyeLeftImage;
        [SerializeField] private Image _eyeRightImage;
        [SerializeField] private Image _pupilLeftImage;
        [SerializeField] private Image _pupilRightImage;
        [SerializeField] private Image _eyebrowLeftImage;
        [SerializeField] private Image _eyebrowRightImage;
        [SerializeField] private Image _upperLipImage;
        [SerializeField] private Image _lowerLipImage;

        [Header("Settings")]
        [SerializeField] private bool _enableIdleAnimations = true;
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        // RectTransform caches
        private RectTransform _faceRect;
        private RectTransform _hairRect;
        private RectTransform _eyeLeftRect;
        private RectTransform _eyeRightRect;
        private RectTransform _pupilLeftRect;
        private RectTransform _pupilRightRect;
        private RectTransform _eyebrowLeftRect;
        private RectTransform _eyebrowRightRect;
        private RectTransform _upperLipRect;
        private RectTransform _lowerLipRect;
        private RectTransform _containerRect;

        // Default transforms (captured on Setup)
        private Vector2 _defaultEyeLeftPos;
        private Vector2 _defaultEyeRightPos;
        private Vector2 _defaultPupilLeftPos;
        private Vector2 _defaultPupilRightPos;
        private Vector2 _defaultEyebrowLeftPos;
        private Vector2 _defaultEyebrowRightPos;
        private Vector2 _defaultUpperLipPos;
        private Vector2 _defaultLowerLipPos;

        private float _defaultEyeLeftRot;
        private float _defaultEyeRightRot;
        private float _defaultPupilLeftRot;
        private float _defaultPupilRightRot;
        private float _defaultEyebrowLeftRot;
        private float _defaultEyebrowRightRot;
        private float _defaultUpperLipRot;
        private float _defaultLowerLipRot;

        private Vector2 _defaultEyeLeftScale;
        private Vector2 _defaultEyeRightScale;
        private Vector2 _defaultPupilLeftScale;
        private Vector2 _defaultPupilRightScale;
        private Vector2 _defaultEyebrowLeftScale;
        private Vector2 _defaultEyebrowRightScale;
        private Vector2 _defaultUpperLipScale;
        private Vector2 _defaultLowerLipScale;

        // Current state
        private MamieExpression _currentExpression = MamieExpression.Neutral;
        private bool _isSetup;
        private bool _isTalking;

        // Coroutine references
        private Coroutine _blinkCoroutine;
        private Coroutine _breathCoroutine;
        private Coroutine _pupilDriftCoroutine;
        private Coroutine _talkCoroutine;
        private Coroutine _danceSwayCoroutine;
        private Coroutine _transitionCoroutine;

        // Cached WaitForSeconds to avoid GC allocations
        private WaitForSeconds _blinkWait;
        private WaitForSeconds _pupilDriftWait;

        // Current pupil drift offset
        private Vector2 _currentPupilOffset;

        #endregion

        #region Properties

        public bool IsSetup => _isSetup;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _containerRect = GetComponent<RectTransform>();

            // Pre-allocate WaitForSeconds objects
            _blinkWait = new WaitForSeconds(GameConstants.BLINK_DURATION);
            _pupilDriftWait = new WaitForSeconds(0.3f);
        }

        private void OnDisable()
        {
            StopAllIdleAnimations();
        }

        private void OnDestroy()
        {
            StopAllIdleAnimations();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Setup with face part sprites. Call when showing a new Mamie.
        /// </summary>
        public void Setup(SO_MamieFaceParts parts)
        {
            if (parts == null)
            {
                Debug.LogError("[MamieFaceController] Setup called with null parts!");
                return;
            }

            // Assign sprites
            _faceImage.sprite = parts.face;
            _hairImage.sprite = parts.hair;
            _eyeLeftImage.sprite = parts.eyeLeft;
            _eyeRightImage.sprite = parts.eyeRight;
            _pupilLeftImage.sprite = parts.pupilLeft;
            _pupilRightImage.sprite = parts.pupilRight;
            _eyebrowLeftImage.sprite = parts.eyebrowLeft;
            _eyebrowRightImage.sprite = parts.eyebrowRight;
            _upperLipImage.sprite = parts.upperLip;
            _lowerLipImage.sprite = parts.lowerLip;

            // Cache RectTransforms
            CacheRectTransforms();

            // Capture default transforms
            CaptureDefaultTransforms();

            // Reset to neutral expression
            _currentExpression = MamieExpression.Neutral;
            ApplyExpressionImmediate(MamieExpressionLibrary.GetExpression(MamieExpression.Neutral));

            _isSetup = true;

            // Start idle animations
            if (_enableIdleAnimations)
            {
                StartIdleAnimations();
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MamieFaceController] Setup complete for {parts.name}");
            }
        }

        /// <summary>
        /// Set expression with smooth transition.
        /// </summary>
        public void SetExpression(MamieExpression expression)
        {
            if (!_isSetup)
            {
                Debug.LogWarning("[MamieFaceController] SetExpression called before Setup!");
                return;
            }

            if (_currentExpression == expression)
            {
                return;
            }

            _currentExpression = expression;

            MamieExpressionData targetData = MamieExpressionLibrary.GetExpression(expression);

            // Stop any ongoing transition
            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
            }

            _transitionCoroutine = StartCoroutine(TransitionToExpression(targetData));

            // Handle dance-specific animation
            if (expression == MamieExpression.Dance)
            {
                if (_danceSwayCoroutine == null)
                {
                    _danceSwayCoroutine = StartCoroutine(DanceSwayLoop());
                }
            }
            else
            {
                if (_danceSwayCoroutine != null)
                {
                    StopCoroutine(_danceSwayCoroutine);
                    _danceSwayCoroutine = null;
                    // Reset container rotation
                    _containerRect.localRotation = Quaternion.identity;
                }
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MamieFaceController] Transitioning to expression: {expression}");
            }
        }

        /// <summary>
        /// Enable/disable talking mouth animation (sync with typing).
        /// </summary>
        public void SetTalking(bool talking)
        {
            if (!_isSetup)
            {
                return;
            }

            if (_isTalking == talking)
            {
                return;
            }

            _isTalking = talking;

            if (talking)
            {
                if (_talkCoroutine == null)
                {
                    _talkCoroutine = StartCoroutine(TalkLoop());
                }
            }
            else
            {
                if (_talkCoroutine != null)
                {
                    StopCoroutine(_talkCoroutine);
                    _talkCoroutine = null;
                    // Return lips to current expression
                    MamieExpressionData currentData = MamieExpressionLibrary.GetExpression(_currentExpression);
                    ApplyPartPose(_lowerLipRect, currentData.lowerLip, _defaultLowerLipPos, _defaultLowerLipRot, _defaultLowerLipScale);
                    ApplyPartPose(_upperLipRect, currentData.upperLip, _defaultUpperLipPos, _defaultUpperLipRot, _defaultUpperLipScale);
                }
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MamieFaceController] Talking: {talking}");
            }
        }

        /// <summary>
        /// Hide all face parts (for fallback to static portrait).
        /// </summary>
        public void Hide()
        {
            _faceImage.enabled = false;
            _hairImage.enabled = false;
            _eyeLeftImage.enabled = false;
            _eyeRightImage.enabled = false;
            _pupilLeftImage.enabled = false;
            _pupilRightImage.enabled = false;
            _eyebrowLeftImage.enabled = false;
            _eyebrowRightImage.enabled = false;
            _upperLipImage.enabled = false;
            _lowerLipImage.enabled = false;
        }

        /// <summary>
        /// Show all face parts.
        /// </summary>
        public void Show()
        {
            _faceImage.enabled = true;
            _hairImage.enabled = true;
            _eyeLeftImage.enabled = true;
            _eyeRightImage.enabled = true;
            _pupilLeftImage.enabled = true;
            _pupilRightImage.enabled = true;
            _eyebrowLeftImage.enabled = true;
            _eyebrowRightImage.enabled = true;
            _upperLipImage.enabled = true;
            _lowerLipImage.enabled = true;
        }

        #endregion

        #region Private Methods - Setup

        private void CacheRectTransforms()
        {
            _faceRect = _faceImage.GetComponent<RectTransform>();
            _hairRect = _hairImage.GetComponent<RectTransform>();
            _eyeLeftRect = _eyeLeftImage.GetComponent<RectTransform>();
            _eyeRightRect = _eyeRightImage.GetComponent<RectTransform>();
            _pupilLeftRect = _pupilLeftImage.GetComponent<RectTransform>();
            _pupilRightRect = _pupilRightImage.GetComponent<RectTransform>();
            _eyebrowLeftRect = _eyebrowLeftImage.GetComponent<RectTransform>();
            _eyebrowRightRect = _eyebrowRightImage.GetComponent<RectTransform>();
            _upperLipRect = _upperLipImage.GetComponent<RectTransform>();
            _lowerLipRect = _lowerLipImage.GetComponent<RectTransform>();
        }

        private void CaptureDefaultTransforms()
        {
            // All parts should be at Vector2.zero since they're pre-positioned in the sprites
            _defaultEyeLeftPos = _eyeLeftRect.anchoredPosition;
            _defaultEyeRightPos = _eyeRightRect.anchoredPosition;
            _defaultPupilLeftPos = _pupilLeftRect.anchoredPosition;
            _defaultPupilRightPos = _pupilRightRect.anchoredPosition;
            _defaultEyebrowLeftPos = _eyebrowLeftRect.anchoredPosition;
            _defaultEyebrowRightPos = _eyebrowRightRect.anchoredPosition;
            _defaultUpperLipPos = _upperLipRect.anchoredPosition;
            _defaultLowerLipPos = _lowerLipRect.anchoredPosition;

            _defaultEyeLeftRot = _eyeLeftRect.localRotation.eulerAngles.z;
            _defaultEyeRightRot = _eyeRightRect.localRotation.eulerAngles.z;
            _defaultPupilLeftRot = _pupilLeftRect.localRotation.eulerAngles.z;
            _defaultPupilRightRot = _pupilRightRect.localRotation.eulerAngles.z;
            _defaultEyebrowLeftRot = _eyebrowLeftRect.localRotation.eulerAngles.z;
            _defaultEyebrowRightRot = _eyebrowRightRect.localRotation.eulerAngles.z;
            _defaultUpperLipRot = _upperLipRect.localRotation.eulerAngles.z;
            _defaultLowerLipRot = _lowerLipRect.localRotation.eulerAngles.z;

            _defaultEyeLeftScale = _eyeLeftRect.localScale;
            _defaultEyeRightScale = _eyeRightRect.localScale;
            _defaultPupilLeftScale = _pupilLeftRect.localScale;
            _defaultPupilRightScale = _pupilRightRect.localScale;
            _defaultEyebrowLeftScale = _eyebrowLeftRect.localScale;
            _defaultEyebrowRightScale = _eyebrowRightRect.localScale;
            _defaultUpperLipScale = _upperLipRect.localScale;
            _defaultLowerLipScale = _lowerLipRect.localScale;
        }

        #endregion

        #region Private Methods - Expression Application

        private void ApplyExpressionImmediate(MamieExpressionData data)
        {
            ApplyPartPose(_eyeLeftRect, data.eyeLeft, _defaultEyeLeftPos, _defaultEyeLeftRot, _defaultEyeLeftScale);
            ApplyPartPose(_eyeRightRect, data.eyeRight, _defaultEyeRightPos, _defaultEyeRightRot, _defaultEyeRightScale);
            ApplyPartPose(_pupilLeftRect, data.pupilLeft, _defaultPupilLeftPos, _defaultPupilLeftRot, _defaultPupilLeftScale);
            ApplyPartPose(_pupilRightRect, data.pupilRight, _defaultPupilRightPos, _defaultPupilRightRot, _defaultPupilRightScale);
            ApplyPartPose(_eyebrowLeftRect, data.eyebrowLeft, _defaultEyebrowLeftPos, _defaultEyebrowLeftRot, _defaultEyebrowLeftScale);
            ApplyPartPose(_eyebrowRightRect, data.eyebrowRight, _defaultEyebrowRightPos, _defaultEyebrowRightRot, _defaultEyebrowRightScale);
            ApplyPartPose(_upperLipRect, data.upperLip, _defaultUpperLipPos, _defaultUpperLipRot, _defaultUpperLipScale);
            ApplyPartPose(_lowerLipRect, data.lowerLip, _defaultLowerLipPos, _defaultLowerLipRot, _defaultLowerLipScale);
        }

        private void ApplyPartPose(RectTransform rect, FacePartPose pose, Vector2 defaultPos, float defaultRot, Vector2 defaultScale)
        {
            rect.anchoredPosition = defaultPos + pose.positionOffset;
            rect.localRotation = Quaternion.Euler(0f, 0f, defaultRot + pose.rotation);
            rect.localScale = Vector2.Scale(defaultScale, pose.scale);
        }

        private IEnumerator TransitionToExpression(MamieExpressionData targetData)
        {
            float elapsed = 0f;
            float duration = GameConstants.EXPRESSION_TRANSITION;

            // Capture starting poses
            Vector2 startEyeLeftPos = _eyeLeftRect.anchoredPosition;
            Vector2 startEyeRightPos = _eyeRightRect.anchoredPosition;
            Vector2 startPupilLeftPos = _pupilLeftRect.anchoredPosition;
            Vector2 startPupilRightPos = _pupilRightRect.anchoredPosition;
            Vector2 startEyebrowLeftPos = _eyebrowLeftRect.anchoredPosition;
            Vector2 startEyebrowRightPos = _eyebrowRightRect.anchoredPosition;
            Vector2 startUpperLipPos = _upperLipRect.anchoredPosition;
            Vector2 startLowerLipPos = _lowerLipRect.anchoredPosition;

            float startEyeLeftRot = _eyeLeftRect.localRotation.eulerAngles.z;
            float startEyeRightRot = _eyeRightRect.localRotation.eulerAngles.z;
            float startPupilLeftRot = _pupilLeftRect.localRotation.eulerAngles.z;
            float startPupilRightRot = _pupilRightRect.localRotation.eulerAngles.z;
            float startEyebrowLeftRot = _eyebrowLeftRect.localRotation.eulerAngles.z;
            float startEyebrowRightRot = _eyebrowRightRect.localRotation.eulerAngles.z;
            float startUpperLipRot = _upperLipRect.localRotation.eulerAngles.z;
            float startLowerLipRot = _lowerLipRect.localRotation.eulerAngles.z;

            Vector2 startEyeLeftScale = _eyeLeftRect.localScale;
            Vector2 startEyeRightScale = _eyeRightRect.localScale;
            Vector2 startPupilLeftScale = _pupilLeftRect.localScale;
            Vector2 startPupilRightScale = _pupilRightRect.localScale;
            Vector2 startEyebrowLeftScale = _eyebrowLeftRect.localScale;
            Vector2 startEyebrowRightScale = _eyebrowRightRect.localScale;
            Vector2 startUpperLipScale = _upperLipRect.localScale;
            Vector2 startLowerLipScale = _lowerLipRect.localScale;

            // Target poses
            Vector2 targetEyeLeftPos = _defaultEyeLeftPos + targetData.eyeLeft.positionOffset;
            Vector2 targetEyeRightPos = _defaultEyeRightPos + targetData.eyeRight.positionOffset;
            Vector2 targetPupilLeftPos = _defaultPupilLeftPos + targetData.pupilLeft.positionOffset;
            Vector2 targetPupilRightPos = _defaultPupilRightPos + targetData.pupilRight.positionOffset;
            Vector2 targetEyebrowLeftPos = _defaultEyebrowLeftPos + targetData.eyebrowLeft.positionOffset;
            Vector2 targetEyebrowRightPos = _defaultEyebrowRightPos + targetData.eyebrowRight.positionOffset;
            Vector2 targetUpperLipPos = _defaultUpperLipPos + targetData.upperLip.positionOffset;
            Vector2 targetLowerLipPos = _defaultLowerLipPos + targetData.lowerLip.positionOffset;

            float targetEyeLeftRot = _defaultEyeLeftRot + targetData.eyeLeft.rotation;
            float targetEyeRightRot = _defaultEyeRightRot + targetData.eyeRight.rotation;
            float targetPupilLeftRot = _defaultPupilLeftRot + targetData.pupilLeft.rotation;
            float targetPupilRightRot = _defaultPupilRightRot + targetData.pupilRight.rotation;
            float targetEyebrowLeftRot = _defaultEyebrowLeftRot + targetData.eyebrowLeft.rotation;
            float targetEyebrowRightRot = _defaultEyebrowRightRot + targetData.eyebrowRight.rotation;
            float targetUpperLipRot = _defaultUpperLipRot + targetData.upperLip.rotation;
            float targetLowerLipRot = _defaultLowerLipRot + targetData.lowerLip.rotation;

            Vector2 targetEyeLeftScale = Vector2.Scale(_defaultEyeLeftScale, targetData.eyeLeft.scale);
            Vector2 targetEyeRightScale = Vector2.Scale(_defaultEyeRightScale, targetData.eyeRight.scale);
            Vector2 targetPupilLeftScale = Vector2.Scale(_defaultPupilLeftScale, targetData.pupilLeft.scale);
            Vector2 targetPupilRightScale = Vector2.Scale(_defaultPupilRightScale, targetData.pupilRight.scale);
            Vector2 targetEyebrowLeftScale = Vector2.Scale(_defaultEyebrowLeftScale, targetData.eyebrowLeft.scale);
            Vector2 targetEyebrowRightScale = Vector2.Scale(_defaultEyebrowRightScale, targetData.eyebrowRight.scale);
            Vector2 targetUpperLipScale = Vector2.Scale(_defaultUpperLipScale, targetData.upperLip.scale);
            Vector2 targetLowerLipScale = Vector2.Scale(_defaultLowerLipScale, targetData.lowerLip.scale);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Lerp all parts
                _eyeLeftRect.anchoredPosition = Vector2.Lerp(startEyeLeftPos, targetEyeLeftPos, t);
                _eyeRightRect.anchoredPosition = Vector2.Lerp(startEyeRightPos, targetEyeRightPos, t);
                _pupilLeftRect.anchoredPosition = Vector2.Lerp(startPupilLeftPos, targetPupilLeftPos, t);
                _pupilRightRect.anchoredPosition = Vector2.Lerp(startPupilRightPos, targetPupilRightPos, t);
                _eyebrowLeftRect.anchoredPosition = Vector2.Lerp(startEyebrowLeftPos, targetEyebrowLeftPos, t);
                _eyebrowRightRect.anchoredPosition = Vector2.Lerp(startEyebrowRightPos, targetEyebrowRightPos, t);
                _upperLipRect.anchoredPosition = Vector2.Lerp(startUpperLipPos, targetUpperLipPos, t);
                _lowerLipRect.anchoredPosition = Vector2.Lerp(startLowerLipPos, targetLowerLipPos, t);

                _eyeLeftRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startEyeLeftRot, targetEyeLeftRot, t));
                _eyeRightRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startEyeRightRot, targetEyeRightRot, t));
                _pupilLeftRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startPupilLeftRot, targetPupilLeftRot, t));
                _pupilRightRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startPupilRightRot, targetPupilRightRot, t));
                _eyebrowLeftRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startEyebrowLeftRot, targetEyebrowLeftRot, t));
                _eyebrowRightRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startEyebrowRightRot, targetEyebrowRightRot, t));
                _upperLipRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startUpperLipRot, targetUpperLipRot, t));
                _lowerLipRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startLowerLipRot, targetLowerLipRot, t));

                _eyeLeftRect.localScale = Vector2.Lerp(startEyeLeftScale, targetEyeLeftScale, t);
                _eyeRightRect.localScale = Vector2.Lerp(startEyeRightScale, targetEyeRightScale, t);
                _pupilLeftRect.localScale = Vector2.Lerp(startPupilLeftScale, targetPupilLeftScale, t);
                _pupilRightRect.localScale = Vector2.Lerp(startPupilRightScale, targetPupilRightScale, t);
                _eyebrowLeftRect.localScale = Vector2.Lerp(startEyebrowLeftScale, targetEyebrowLeftScale, t);
                _eyebrowRightRect.localScale = Vector2.Lerp(startEyebrowRightScale, targetEyebrowRightScale, t);
                _upperLipRect.localScale = Vector2.Lerp(startUpperLipScale, targetUpperLipScale, t);
                _lowerLipRect.localScale = Vector2.Lerp(startLowerLipScale, targetLowerLipScale, t);

                yield return null;
            }

            // Ensure final values are exact
            ApplyExpressionImmediate(targetData);

            _transitionCoroutine = null;
        }

        #endregion

        #region Private Methods - Idle Animations

        private void StartIdleAnimations()
        {
            StopAllIdleAnimations();

            _blinkCoroutine = StartCoroutine(BlinkLoop());
            _breathCoroutine = StartCoroutine(BreathLoop());
            _pupilDriftCoroutine = StartCoroutine(PupilDriftLoop());
        }

        private void StopAllIdleAnimations()
        {
            if (_blinkCoroutine != null)
            {
                StopCoroutine(_blinkCoroutine);
                _blinkCoroutine = null;
            }

            if (_breathCoroutine != null)
            {
                StopCoroutine(_breathCoroutine);
                _breathCoroutine = null;
            }

            if (_pupilDriftCoroutine != null)
            {
                StopCoroutine(_pupilDriftCoroutine);
                _pupilDriftCoroutine = null;
            }

            if (_talkCoroutine != null)
            {
                StopCoroutine(_talkCoroutine);
                _talkCoroutine = null;
            }

            if (_danceSwayCoroutine != null)
            {
                StopCoroutine(_danceSwayCoroutine);
                _danceSwayCoroutine = null;
            }

            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
        }

        private IEnumerator BlinkLoop()
        {
            while (true)
            {
                // Wait random interval
                float interval = Random.Range(GameConstants.BLINK_INTERVAL_MIN, GameConstants.BLINK_INTERVAL_MAX);
                yield return new WaitForSeconds(interval);

                // Blink animation
                float blinkDuration = GameConstants.BLINK_DURATION;
                float halfDuration = blinkDuration * 0.5f;

                Vector2 eyeLeftScale = _eyeLeftRect.localScale;
                Vector2 eyeRightScale = _eyeRightRect.localScale;
                Vector2 pupilLeftScale = _pupilLeftRect.localScale;
                Vector2 pupilRightScale = _pupilRightRect.localScale;

                // Close eyes
                float elapsed = 0f;
                while (elapsed < halfDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / halfDuration;

                    _eyeLeftRect.localScale = new Vector2(eyeLeftScale.x, Mathf.Lerp(eyeLeftScale.y, 0f, t));
                    _eyeRightRect.localScale = new Vector2(eyeRightScale.x, Mathf.Lerp(eyeRightScale.y, 0f, t));
                    _pupilLeftRect.localScale = new Vector2(pupilLeftScale.x, Mathf.Lerp(pupilLeftScale.y, 0f, t));
                    _pupilRightRect.localScale = new Vector2(pupilRightScale.x, Mathf.Lerp(pupilRightScale.y, 0f, t));

                    yield return null;
                }

                // Open eyes
                elapsed = 0f;
                while (elapsed < halfDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / halfDuration;

                    _eyeLeftRect.localScale = new Vector2(eyeLeftScale.x, Mathf.Lerp(0f, eyeLeftScale.y, t));
                    _eyeRightRect.localScale = new Vector2(eyeRightScale.x, Mathf.Lerp(0f, eyeRightScale.y, t));
                    _pupilLeftRect.localScale = new Vector2(pupilLeftScale.x, Mathf.Lerp(0f, pupilLeftScale.y, t));
                    _pupilRightRect.localScale = new Vector2(pupilRightScale.x, Mathf.Lerp(0f, pupilRightScale.y, t));

                    yield return null;
                }

                // Restore original scale
                _eyeLeftRect.localScale = eyeLeftScale;
                _eyeRightRect.localScale = eyeRightScale;
                _pupilLeftRect.localScale = pupilLeftScale;
                _pupilRightRect.localScale = pupilRightScale;
            }
        }

        private IEnumerator BreathLoop()
        {
            Vector2 originalPos = _containerRect.anchoredPosition;

            while (true)
            {
                float breathOffset = Mathf.Sin(Time.time * 2f * Mathf.PI / GameConstants.BREATH_PERIOD) * GameConstants.BREATH_AMPLITUDE;
                _containerRect.anchoredPosition = new Vector2(originalPos.x, originalPos.y + breathOffset);

                yield return null;
            }
        }

        private IEnumerator PupilDriftLoop()
        {
            while (true)
            {
                // Wait random interval
                float interval = Random.Range(2f, 4f);
                yield return new WaitForSeconds(interval);

                // Generate random target offset
                Vector2 targetOffset = new Vector2(
                    Random.Range(-GameConstants.PUPIL_DRIFT_RANGE, GameConstants.PUPIL_DRIFT_RANGE),
                    Random.Range(-GameConstants.PUPIL_DRIFT_RANGE, GameConstants.PUPIL_DRIFT_RANGE)
                );

                // Smooth transition to new offset
                Vector2 startOffset = _currentPupilOffset;
                float elapsed = 0f;
                float duration = 0.3f;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / duration;

                    _currentPupilOffset = Vector2.Lerp(startOffset, targetOffset, t);

                    // Apply offset to pupils
                    _pupilLeftRect.anchoredPosition = _defaultPupilLeftPos + _currentPupilOffset;
                    _pupilRightRect.anchoredPosition = _defaultPupilRightPos + _currentPupilOffset;

                    yield return null;
                }

                _currentPupilOffset = targetOffset;
            }
        }

        private IEnumerator TalkLoop()
        {
            MamieExpressionData currentData = MamieExpressionLibrary.GetExpression(_currentExpression);
            Vector2 baseLowerLipPos = _defaultLowerLipPos + currentData.lowerLip.positionOffset;
            Vector2 baseLowerLipScale = Vector2.Scale(_defaultLowerLipScale, currentData.lowerLip.scale);

            while (true)
            {
                float cycle = Time.time * GameConstants.MOUTH_ANIM_SPEED;
                float wave = Mathf.Sin(cycle * 2f * Mathf.PI);

                // Oscillate lower lip scale Y: 1 -> 1.3 -> 1
                float scaleMultiplier = 1f + (wave * 0.5f + 0.5f) * 0.3f; // Maps -1,1 to 1,1.3
                _lowerLipRect.localScale = new Vector2(baseLowerLipScale.x, baseLowerLipScale.y * scaleMultiplier);

                // Oscillate lower lip position Y: 0 -> 5 -> 0
                float yOffset = (wave * 0.5f + 0.5f) * 5f; // Maps -1,1 to 0,5
                _lowerLipRect.anchoredPosition = new Vector2(baseLowerLipPos.x, baseLowerLipPos.y + yOffset);

                yield return null;
            }
        }

        private IEnumerator DanceSwayLoop()
        {
            Vector2 originalPos = _containerRect.anchoredPosition;

            while (true)
            {
                float time = Time.time;

                // Gentle rotation: sin(time * 3) * 5 degrees
                float rotation = Mathf.Sin(time * 3f) * 5f;
                _containerRect.localRotation = Quaternion.Euler(0f, 0f, rotation);

                // Y bounce: sin(time * 6) * 4 pixels
                float yBounce = Mathf.Sin(time * 6f) * 4f;
                _containerRect.anchoredPosition = new Vector2(originalPos.x, originalPos.y + yBounce);

                yield return null;
            }
        }

        #endregion
    }
}
