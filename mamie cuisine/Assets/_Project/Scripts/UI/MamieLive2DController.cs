using UnityEngine;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Expression;
using System.Collections;
using System.Collections.Generic;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Contrôleur centralisé pour les animations Live2D de Mamie.
    /// Utilise CubismExpressionController pour appliquer les .exp3.json.
    /// Lip-sync par cycle entre les expressions talking_*.
    /// OPTIMISÉ pour budget phones.
    /// </summary>
    public class MamieLive2DController : MonoBehaviour
    {
        #region Inspector Fields

        [Header("Références")]
        [SerializeField] private CubismModel _model;
        [SerializeField] private CubismExpressionController _expressionController;

        [Header("Clignement")]
        [SerializeField] private bool _enableBlinking = true;
        [SerializeField] private float _blinkIntervalMin = 3f;
        [SerializeField] private float _blinkIntervalMax = 5f;
        [SerializeField] private float _blinkDuration = 0.15f;

        [Header("Lip-Sync")]
        [SerializeField] private bool _enableLipSync = false;
        [SerializeField] private AudioSource _voiceSource;
        [SerializeField] private float _lipSyncSensitivity = 1.5f;
        [SerializeField] private float _talkCycleSpeed = 8f;

        [Header("Performance")]
        [SerializeField] private bool _updateWhenInvisible = false;
        [SerializeField] private int _targetFrameRate = 30;

        #endregion

        #region Expression Indices

        // Indices matching order in Mamie_NAN_Clean.model3.json Expressions array.
        // Emotion expressions (0-17)
        public const int EXPR_NEUTRAL = 0;
        public const int EXPR_HAPPY = 1;
        public const int EXPR_SAD = 2;
        public const int EXPR_ANGRY = 3;
        public const int EXPR_SURPRISED = 4;
        public const int EXPR_WORRIED = 5;
        public const int EXPR_LAUGHING = 6;
        public const int EXPR_SLEEPY = 7;
        public const int EXPR_EMBARRASSED = 8;
        public const int EXPR_WINK_LEFT = 9;
        public const int EXPR_WINK_RIGHT = 10;
        public const int EXPR_THINKING = 11;
        public const int EXPR_DISAPPOINTED = 12;
        public const int EXPR_LOVING = 13;
        public const int EXPR_DETERMINED = 14;
        public const int EXPR_PROUD = 15;
        public const int EXPR_SCARED = 16;
        public const int EXPR_CONFUSED = 17;

        // Talking expressions (18-22) — available after Unity reimport
        public const int EXPR_TALKING_OPEN = 18;
        public const int EXPR_TALKING_MID = 19;
        public const int EXPR_TALKING_CLOSED = 20;
        public const int EXPR_TALKING_SMILE = 21;
        public const int EXPR_TALKING_WIDE = 22;

        public const int EMOTION_COUNT = 18;
        public const int TOTAL_EXPRESSION_COUNT = 23;

        // Talking expression indices for lip-sync cycling
        private static readonly int[] TalkingExpressions = {
            EXPR_TALKING_CLOSED, EXPR_TALKING_MID, EXPR_TALKING_OPEN,
            EXPR_TALKING_WIDE, EXPR_TALKING_MID, EXPR_TALKING_SMILE
        };

        #endregion

        #region Emotion Enum

        public enum Emotion
        {
            Neutral,
            Happy,
            Sad,
            Angry,
            Surprised,
            Worried,
            Laughing,
            Sleepy,
            Embarrassed,
            WinkLeft,
            WinkRight,
            Thinking,
            Disappointed,
            Loving,
            Determined,
            Proud,
            Scared,
            Confused
        }

        #endregion

        #region Private Fields

        private CubismParameter[] _parameters;
        private Dictionary<string, CubismParameter> _parameterCache;

        private Emotion _currentEmotion = Emotion.Neutral;

        // Clignement
        private float _nextBlinkTime;
        private float _blinkTimer;
        private bool _isBlinking;

        // Lip-sync
        private float[] _audioSamples = new float[128];
        private bool _isTalking;
        private Coroutine _talkCoroutine;
        private int _emotionBeforeTalk = EXPR_NEUTRAL;

        // Fallback si pas d'ExpressionController/ExpressionList
        private bool _useParameterFallback;

        // Optimisation
        private bool _isVisible = true;
        private float _updateTimer;
        private float _updateInterval;

        // Noms des paramètres Live2D
        private const string PARAM_EYE_L_OPEN = "ParamEyeLOpen";
        private const string PARAM_EYE_R_OPEN = "ParamEyeROpen";
        private const string PARAM_BROW_L_Y = "ParamBrowLY";
        private const string PARAM_BROW_R_Y = "ParamBrowRY";
        private const string PARAM_MOUTH_FORM = "ParamMouthForm";
        private const string PARAM_MOUTH_OPEN_Y = "ParamMouthOpenY";
        private const string PARAM_CHEEK = "ParamCheek";

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            InitializeModel();
            _updateInterval = 1f / _targetFrameRate;
        }

        private void Start()
        {
            SetEmotion(Emotion.Neutral);
            ScheduleNextBlink();
        }

        private void Update()
        {
            if (!_isVisible && !_updateWhenInvisible)
                return;

            _updateTimer += Time.deltaTime;
            if (_updateTimer < _updateInterval)
                return;
            _updateTimer = 0f;

            // En mode fallback, réappliquer l'émotion chaque frame
            // (le framework Cubism reset les parametres)
            if (_useParameterFallback && !_isTalking)
            {
                ApplyEmotionByParameters(_currentEmotion);
            }

            // Lip-sync pendant le typing (sans audio)
            if (_isTalking && _enableLipSync)
            {
                UpdateTypingLipSync();
            }

            // Lip-sync par audio
            if (_enableLipSync && !_isTalking && _voiceSource != null && _voiceSource.isPlaying)
            {
                UpdateAudioLipSync();
            }

            UpdateBlinking();

            // Force update du modèle en une seule fois (CRITIQUE pour performance)
            _model.ForceUpdateNow();
        }

        private void OnBecameVisible() => _isVisible = true;
        private void OnBecameInvisible() => _isVisible = false;

        #endregion

        #region Initialization

        private void InitializeModel()
        {
            if (_model == null)
                _model = GetComponentInChildren<CubismModel>(true);
            if (_model == null)
                _model = GetComponentInParent<CubismModel>();

            if (_expressionController == null)
                _expressionController = GetComponentInChildren<CubismExpressionController>(true);
            if (_expressionController == null)
                _expressionController = GetComponentInParent<CubismExpressionController>();

            if (_model == null)
            {
                Debug.LogError("[MamieLive2DController] CubismModel not found!");
                enabled = false;
                return;
            }

            // Si pas de CubismExpressionController ou pas d'ExpressionsList, utiliser le fallback par paramètres
            if (_expressionController == null ||
                _expressionController.ExpressionsList == null ||
                _expressionController.ExpressionsList.CubismExpressionObjects == null ||
                _expressionController.ExpressionsList.CubismExpressionObjects.Length == 0)
            {
                _useParameterFallback = true;
                Debug.Log("[MamieLive2DController] No ExpressionController/ExpressionsList. Using parameter fallback.");
            }

            _parameters = _model.Parameters;
            _parameterCache = new Dictionary<string, CubismParameter>();
            foreach (var param in _parameters)
            {
                _parameterCache[param.Id] = param;
            }

            Debug.Log($"[MamieLive2DController] Initialized with {_parameters.Length} parameters" +
                      (_useParameterFallback ? " (parameter fallback mode)" :
                       $", {_expressionController.ExpressionsList.CubismExpressionObjects.Length} expressions"));
        }

        #endregion

        #region Public API

        /// <summary>
        /// Change l'émotion de Mamie via CubismExpressionController (transition fluide automatique).
        /// Fallback sur paramètres directs si l'ExpressionController n'a pas d'ExpressionsList.
        /// </summary>
        public void SetEmotion(Emotion emotion)
        {
            _currentEmotion = emotion;

            if (_useParameterFallback)
            {
                ApplyEmotionByParameters(emotion);
                return;
            }

            int index = EmotionToIndex(emotion);
            SetExpressionIndex(index);
        }

        /// <summary>
        /// Active le lip-sync par cycling d'expressions talking_*.
        /// Appelé par MamieHostessUI pendant le typing.
        /// </summary>
        public void SetLipSyncEnabled(bool enabled)
        {
            if (enabled && !_isTalking)
            {
                _isTalking = true;
                _emotionBeforeTalk = EmotionToIndex(_currentEmotion);

                // Vérifier que les talking expressions sont disponibles
                int exprCount = !_useParameterFallback
                    ? (_expressionController?.ExpressionsList?.CubismExpressionObjects?.Length ?? 0)
                    : 0;

                if (exprCount > EXPR_TALKING_CLOSED)
                {
                    _talkCoroutine = StartCoroutine(TalkingCycleCoroutine());
                }
                else
                {
                    // Fallback: lip-sync par paramètre direct
                    _enableLipSync = true;
                }
            }
            else if (!enabled && _isTalking)
            {
                _isTalking = false;
                _enableLipSync = false;

                if (_talkCoroutine != null)
                {
                    StopCoroutine(_talkCoroutine);
                    _talkCoroutine = null;
                }

                // Retour à l'émotion précédente
                SetEmotion(_currentEmotion);
            }
        }

        /// <summary>
        /// Force un clignement immédiat.
        /// </summary>
        public void TriggerBlink()
        {
            _isBlinking = true;
            _blinkTimer = 0f;
        }

        /// <summary>
        /// Définit une expression par index direct (pour usage avancé).
        /// </summary>
        public void SetExpressionByIndex(int index)
        {
            SetExpressionIndex(index);
        }

        #endregion

        #region Expression System

        private void SetExpressionIndex(int index)
        {
            if (_expressionController == null) return;

            int exprCount = _expressionController.ExpressionsList?.CubismExpressionObjects?.Length ?? 0;
            if (index < 0 || index >= exprCount)
            {
                #if UNITY_EDITOR
                Debug.LogWarning($"[MamieLive2DController] Expression index {index} out of range (0-{exprCount - 1})");
                #endif
                return;
            }

            _expressionController.CurrentExpressionIndex = index;
        }

        private static int EmotionToIndex(Emotion emotion)
        {
            return emotion switch
            {
                Emotion.Neutral => EXPR_NEUTRAL,
                Emotion.Happy => EXPR_HAPPY,
                Emotion.Sad => EXPR_SAD,
                Emotion.Angry => EXPR_ANGRY,
                Emotion.Surprised => EXPR_SURPRISED,
                Emotion.Worried => EXPR_WORRIED,
                Emotion.Laughing => EXPR_LAUGHING,
                Emotion.Sleepy => EXPR_SLEEPY,
                Emotion.Embarrassed => EXPR_EMBARRASSED,
                Emotion.WinkLeft => EXPR_WINK_LEFT,
                Emotion.WinkRight => EXPR_WINK_RIGHT,
                Emotion.Thinking => EXPR_THINKING,
                Emotion.Disappointed => EXPR_DISAPPOINTED,
                Emotion.Loving => EXPR_LOVING,
                Emotion.Determined => EXPR_DETERMINED,
                Emotion.Proud => EXPR_PROUD,
                Emotion.Scared => EXPR_SCARED,
                Emotion.Confused => EXPR_CONFUSED,
                _ => EXPR_NEUTRAL
            };
        }

        /// <summary>
        /// Fallback: applique l'émotion directement via les paramètres Live2D
        /// quand CubismExpressionController n'a pas d'ExpressionsList.
        /// </summary>
        private void ApplyEmotionByParameters(Emotion emotion)
        {
            switch (emotion)
            {
                case Emotion.Neutral:
                    SetParameter(PARAM_BROW_L_Y, 0f);
                    SetParameter(PARAM_BROW_R_Y, 0f);
                    SetParameter(PARAM_MOUTH_FORM, 0f);
                    SetParameter(PARAM_MOUTH_OPEN_Y, 0f);
                    SetParameter(PARAM_CHEEK, 0f);
                    break;
                case Emotion.Happy:
                    SetParameter(PARAM_BROW_L_Y, 0.3f);
                    SetParameter(PARAM_BROW_R_Y, 0.3f);
                    SetParameter(PARAM_MOUTH_FORM, 0.8f);
                    SetParameter(PARAM_CHEEK, 0.5f);
                    break;
                case Emotion.Sad:
                    SetParameter(PARAM_BROW_L_Y, -0.5f);
                    SetParameter(PARAM_BROW_R_Y, -0.5f);
                    SetParameter(PARAM_MOUTH_FORM, -0.6f);
                    break;
                case Emotion.Angry:
                    SetParameter(PARAM_BROW_L_Y, -0.8f);
                    SetParameter(PARAM_BROW_R_Y, -0.8f);
                    SetParameter(PARAM_MOUTH_FORM, -0.3f);
                    break;
                case Emotion.Surprised:
                    SetParameter(PARAM_BROW_L_Y, 0.8f);
                    SetParameter(PARAM_BROW_R_Y, 0.8f);
                    SetParameter(PARAM_MOUTH_OPEN_Y, 0.6f);
                    break;
                case Emotion.Thinking:
                    SetParameter(PARAM_BROW_L_Y, 0.2f);
                    SetParameter(PARAM_BROW_R_Y, -0.2f);
                    SetParameter(PARAM_MOUTH_FORM, -0.2f);
                    break;
                case Emotion.Laughing:
                    SetParameter(PARAM_BROW_L_Y, 0.3f);
                    SetParameter(PARAM_BROW_R_Y, 0.3f);
                    SetParameter(PARAM_MOUTH_FORM, 0.9f);
                    SetParameter(PARAM_MOUTH_OPEN_Y, 0.7f);
                    SetParameter(PARAM_CHEEK, 0.6f);
                    break;
                case Emotion.Disappointed:
                    SetParameter(PARAM_BROW_L_Y, -0.3f);
                    SetParameter(PARAM_BROW_R_Y, -0.3f);
                    SetParameter(PARAM_MOUTH_FORM, -0.5f);
                    break;
                default:
                    // Pour les autres émotions en fallback, utiliser neutral
                    SetParameter(PARAM_BROW_L_Y, 0f);
                    SetParameter(PARAM_BROW_R_Y, 0f);
                    SetParameter(PARAM_MOUTH_FORM, 0f);
                    break;
            }
        }

        #endregion

        #region Talking Cycle

        /// <summary>
        /// Cycle entre les expressions talking_* pour simuler le lip-sync.
        /// Vitesse modulée par le volume audio si une source est branchée.
        /// </summary>
        private IEnumerator TalkingCycleCoroutine()
        {
            int cycleIndex = 0;

            while (_isTalking)
            {
                SetExpressionIndex(TalkingExpressions[cycleIndex]);
                cycleIndex = (cycleIndex + 1) % TalkingExpressions.Length;

                // Interval basé sur le volume audio ou fixe
                float interval = 1f / _talkCycleSpeed;
                if (_voiceSource != null && _voiceSource.isPlaying)
                {
                    float volume = GetAudioVolume();
                    // Plus le volume est fort, plus le cycle est rapide
                    interval = Mathf.Lerp(0.2f, 0.08f, Mathf.Clamp01(volume * _lipSyncSensitivity));
                }

                yield return new WaitForSeconds(interval);
            }

            _talkCoroutine = null;
        }

        #endregion

        #region Lip-Sync

        /// <summary>
        /// Lip-sync par oscillation pendant le typing texte (pas d'audio).
        /// Simule l'ouverture/fermeture de la bouche.
        /// </summary>
        private void UpdateTypingLipSync()
        {
            float wave = Mathf.Sin(Time.time * _talkCycleSpeed * 0.8f);
            float mouthOpen = (wave * 0.5f + 0.5f); // 0 -> 1
            float mouthForm = 0.2f + mouthOpen * 0.3f; // Legere variation de forme

            SetParameter(PARAM_MOUTH_OPEN_Y, mouthOpen * 0.8f);
            SetParameter(PARAM_MOUTH_FORM, mouthForm);
        }

        /// <summary>
        /// Lip-sync par analyse audio.
        /// </summary>
        private void UpdateAudioLipSync()
        {
            float volume = GetAudioVolume();
            float mouthValue = Mathf.Clamp01(volume * _lipSyncSensitivity);
            SetParameter("ParamMouthOpenY", mouthValue);
        }

        private float GetAudioVolume()
        {
            if (_voiceSource == null || !_voiceSource.isPlaying) return 0f;

            _voiceSource.GetOutputData(_audioSamples, 0);
            float sum = 0f;
            foreach (float sample in _audioSamples)
            {
                sum += Mathf.Abs(sample);
            }
            return sum / _audioSamples.Length;
        }

        #endregion

        #region Blinking System

        private void UpdateBlinking()
        {
            if (!_enableBlinking) return;

            if (_isBlinking)
            {
                _blinkTimer += Time.deltaTime;
                float blinkProgress = Mathf.Clamp01(_blinkTimer / _blinkDuration);
                float eyeOpenValue = 1f - Mathf.Sin(blinkProgress * Mathf.PI);

                SetParameter(PARAM_EYE_L_OPEN, eyeOpenValue);
                SetParameter(PARAM_EYE_R_OPEN, eyeOpenValue);

                if (blinkProgress >= 1f)
                {
                    _isBlinking = false;
                    ScheduleNextBlink();
                }
            }
            else if (Time.time >= _nextBlinkTime)
            {
                TriggerBlink();
            }
        }

        private void ScheduleNextBlink()
        {
            _nextBlinkTime = Time.time + Random.Range(_blinkIntervalMin, _blinkIntervalMax);
        }

        #endregion

        #region Parameter Utilities

        private void SetParameter(string paramName, float value)
        {
            if (_parameterCache == null) return;
            if (_parameterCache.TryGetValue(paramName, out CubismParameter param))
            {
                param.Value = Mathf.Clamp(value, param.MinimumValue, param.MaximumValue);
            }
        }

        #endregion

        #region Editor Utilities

        #if UNITY_EDITOR
        private void OnValidate()
        {
            if (_model == null)
                _model = GetComponentInChildren<CubismModel>(true);
            if (_expressionController == null)
                _expressionController = GetComponentInChildren<CubismExpressionController>(true);
        }

        [ContextMenu("List All Parameters")]
        private void ListAllParameters()
        {
            if (_model == null || _model.Parameters == null)
            {
                Debug.LogWarning("Model not initialized");
                return;
            }

            Debug.Log($"=== Live2D Parameters ({_model.Parameters.Length}) ===");
            foreach (var param in _model.Parameters)
            {
                Debug.Log($"- {param.Id} (min: {param.MinimumValue}, max: {param.MaximumValue}, default: {param.DefaultValue})");
            }
        }

        [ContextMenu("List All Expressions")]
        private void ListAllExpressions()
        {
            if (_expressionController?.ExpressionsList?.CubismExpressionObjects == null)
            {
                Debug.LogWarning("ExpressionController not initialized");
                return;
            }

            var exprs = _expressionController.ExpressionsList.CubismExpressionObjects;
            Debug.Log($"=== Live2D Expressions ({exprs.Length}) ===");
            for (int i = 0; i < exprs.Length; i++)
            {
                Debug.Log($"- [{i}] {(exprs[i] != null ? exprs[i].name : "NULL")}");
            }
        }

        [ContextMenu("Test Happy")] private void TestHappy() => SetEmotion(Emotion.Happy);
        [ContextMenu("Test Sad")] private void TestSad() => SetEmotion(Emotion.Sad);
        [ContextMenu("Test Angry")] private void TestAngry() => SetEmotion(Emotion.Angry);
        [ContextMenu("Test Surprised")] private void TestSurprised() => SetEmotion(Emotion.Surprised);
        [ContextMenu("Test Laughing")] private void TestLaughing() => SetEmotion(Emotion.Laughing);
        [ContextMenu("Test Loving")] private void TestLoving() => SetEmotion(Emotion.Loving);
        [ContextMenu("Test Determined")] private void TestDetermined() => SetEmotion(Emotion.Determined);
        [ContextMenu("Test Scared")] private void TestScared() => SetEmotion(Emotion.Scared);

        #endif

        #endregion
    }
}
