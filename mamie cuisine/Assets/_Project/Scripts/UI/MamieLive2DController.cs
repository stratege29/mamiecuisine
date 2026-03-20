using UnityEngine;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Motion;
using System.Collections.Generic;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Contrôleur centralisé pour les animations Live2D de Mamie.
    /// OPTIMISÉ pour budget phones - UN SEUL Update() au lieu de multiples LateUpdate().
    /// </summary>
    public class MamieLive2DController : MonoBehaviour
    {
        #region Inspector Fields

        [Header("Références")]
        [SerializeField] private CubismModel _model;
        [SerializeField] private Animator _animator; // Optionnel si vous utilisez Animator

        [Header("Émotions")]
        [SerializeField] private bool _autoPlayIdle = true;
        #pragma warning disable CS0414
        [SerializeField] private float _emotionTransitionSpeed = 2f;
        #pragma warning restore CS0414

        [Header("Clignement")]
        [SerializeField] private bool _enableBlinking = true;
        [SerializeField] private float _blinkIntervalMin = 3f;
        [SerializeField] private float _blinkIntervalMax = 5f;
        [SerializeField] private float _blinkDuration = 0.15f;

        [Header("Lip-Sync")]
        [SerializeField] private bool _enableLipSync = false;
        [SerializeField] private AudioSource _voiceSource;
        [SerializeField] private float _lipSyncSensitivity = 1.5f;

        [Header("Performance")]
        [SerializeField] private bool _updateWhenInvisible = false;
        [SerializeField] private int _targetFrameRate = 30;

        #endregion

        #region Private Fields

        private CubismParameter[] _parameters;
        private Dictionary<string, CubismParameter> _parameterCache;

        // États émotionnels
        public enum Emotion
        {
            Idle,
            Happy,
            Sad,
            Angry,
            Surprised,
            Thinking
        }

        private Emotion _currentEmotion = Emotion.Idle;
        private Emotion _targetEmotion = Emotion.Idle;

        // Clignement
        private float _nextBlinkTime;
        private float _blinkTimer;
        private bool _isBlinking;

        // Lip-sync
        private float[] _audioSamples = new float[128];
        private float _currentMouthValue;

        // Optimisation
        private bool _isVisible = true;
        private float _updateTimer;
        private float _updateInterval;

        // Noms des paramètres Live2D (from Mamie_NAN_Clean.cdi3.json)
        private const string PARAM_EYE_L_OPEN = "ParamEyeLOpen";
        private const string PARAM_EYE_R_OPEN = "ParamEyeROpen";
        private const string PARAM_MOUTH_OPEN_Y = "ParamMouthForm"; // Model has no MouthOpen, use MouthForm
        private const string PARAM_MOUTH_FORM = "ParamMouthForm";
        private const string PARAM_BROW_L_Y = "ParamBrowLY";
        private const string PARAM_BROW_R_Y = "ParamBrowRY";
        private const string PARAM_EYE_BALL_X = "ParamEyeBallX";
        private const string PARAM_EYE_BALL_Y = "ParamEyeBallY";

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            InitializeModel();
            _updateInterval = 1f / _targetFrameRate;
        }

        private void Start()
        {
            if (_autoPlayIdle)
            {
                SetEmotion(Emotion.Idle);
            }

            ScheduleNextBlink();
        }

        private void Update()
        {
            if (!_isVisible && !_updateWhenInvisible)
            {
                return;
            }

            // Limiter le framerate pour économiser les ressources
            _updateTimer += Time.deltaTime;
            if (_updateTimer < _updateInterval)
            {
                return;
            }
            _updateTimer = 0f;

            // Batch update de tous les paramètres
            UpdateEmotionTransition();
            UpdateBlinking();
            UpdateLipSync();

            // Force update du modèle en une seule fois (CRITIQUE pour performance)
            _model.ForceUpdateNow();
        }

        private void OnBecameVisible()
        {
            _isVisible = true;
        }

        private void OnBecameInvisible()
        {
            _isVisible = false;
        }

        #endregion

        #region Initialization

        private void InitializeModel()
        {
            if (_model == null)
            {
                _model = GetComponent<CubismModel>();
            }

            if (_model == null)
            {
                Debug.LogError("[MamieLive2DController] CubismModel not found!");
                enabled = false;
                return;
            }

            // Cache tous les paramètres pour éviter les lookups répétés
            _parameters = _model.Parameters;
            _parameterCache = new Dictionary<string, CubismParameter>();

            foreach (var param in _parameters)
            {
                _parameterCache[param.Id] = param;
            }

            Debug.Log($"[MamieLive2DController] Initialized with {_parameters.Length} parameters");
        }

        #endregion

        #region Public API

        /// <summary>
        /// Change l'émotion de Mamie avec transition fluide
        /// </summary>
        public void SetEmotion(Emotion emotion, bool immediate = false)
        {
            _targetEmotion = emotion;

            if (immediate)
            {
                _currentEmotion = emotion;
                ApplyEmotionParameters(emotion);
            }
        }

        /// <summary>
        /// Active/désactive le lip-sync
        /// </summary>
        public void SetLipSyncEnabled(bool enabled)
        {
            _enableLipSync = enabled;

            if (!enabled)
            {
                SetParameter(PARAM_MOUTH_OPEN_Y, 0f);
            }
        }

        /// <summary>
        /// Joue une animation de réaction rapide (ex: surprise, clin d'œil)
        /// </summary>
        public void PlayReaction(string reactionName, float duration = 1f)
        {
            // TODO: Charger et jouer le .motion3.json correspondant
            Debug.Log($"[MamieLive2DController] Playing reaction: {reactionName}");
        }

        /// <summary>
        /// Force un clignement immédiat
        /// </summary>
        public void TriggerBlink()
        {
            _isBlinking = true;
            _blinkTimer = 0f;
        }

        #endregion

        #region Emotion System

        private void UpdateEmotionTransition()
        {
            if (_currentEmotion == _targetEmotion)
            {
                return;
            }

            // Transition progressive vers l'émotion cible
            _currentEmotion = _targetEmotion; // Simplifié pour l'instant
            ApplyEmotionParameters(_currentEmotion);
        }

        private void ApplyEmotionParameters(Emotion emotion)
        {
            switch (emotion)
            {
                case Emotion.Idle:
                    SetParameter(PARAM_BROW_L_Y, 0f);
                    SetParameter(PARAM_BROW_R_Y, 0f);
                    SetParameter(PARAM_MOUTH_FORM, 0f);
                    break;

                case Emotion.Happy:
                    SetParameter(PARAM_BROW_L_Y, 0.3f);
                    SetParameter(PARAM_BROW_R_Y, 0.3f);
                    SetParameter(PARAM_MOUTH_FORM, 0.8f); // Sourire
                    break;

                case Emotion.Sad:
                    SetParameter(PARAM_BROW_L_Y, -0.5f);
                    SetParameter(PARAM_BROW_R_Y, -0.5f);
                    SetParameter(PARAM_MOUTH_FORM, -0.6f); // Bouche vers le bas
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
                    SetParameter(PARAM_BROW_R_Y, -0.2f); // Sourcil asymétrique
                    SetParameter(PARAM_MOUTH_FORM, -0.2f);
                    break;
            }
        }

        #endregion

        #region Blinking System

        private void UpdateBlinking()
        {
            if (!_enableBlinking)
            {
                return;
            }

            if (_isBlinking)
            {
                // Animation de clignement
                _blinkTimer += Time.deltaTime;
                float blinkProgress = Mathf.Clamp01(_blinkTimer / _blinkDuration);

                // Courbe de clignement (rapide fermeture, rapide ouverture)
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

        #region Lip-Sync System

        private void UpdateLipSync()
        {
            if (!_enableLipSync || _voiceSource == null || !_voiceSource.isPlaying)
            {
                // Fermer progressivement la bouche
                _currentMouthValue = Mathf.Lerp(_currentMouthValue, 0f, Time.deltaTime * 5f);
                SetParameter(PARAM_MOUTH_OPEN_Y, _currentMouthValue);
                return;
            }

            // Analyse du volume audio pour moduler l'ouverture de la bouche
            _voiceSource.GetOutputData(_audioSamples, 0);

            float sum = 0f;
            foreach (float sample in _audioSamples)
            {
                sum += Mathf.Abs(sample);
            }

            float averageVolume = sum / _audioSamples.Length;
            float targetMouth = Mathf.Clamp01(averageVolume * _lipSyncSensitivity);

            // Smooth transition
            _currentMouthValue = Mathf.Lerp(_currentMouthValue, targetMouth, Time.deltaTime * 15f);
            SetParameter(PARAM_MOUTH_OPEN_Y, _currentMouthValue);
        }

        #endregion

        #region Parameter Utilities

        /// <summary>
        /// Définit la valeur d'un paramètre Live2D (avec cache pour performance)
        /// </summary>
        private void SetParameter(string paramName, float value)
        {
            if (_parameterCache == null) return;
            if (_parameterCache.TryGetValue(paramName, out CubismParameter param))
            {
                param.Value = Mathf.Clamp(value, param.MinimumValue, param.MaximumValue);
            }
            else
            {
                // Fallback si le paramètre n'existe pas (silencieux en production)
                #if UNITY_EDITOR
                Debug.LogWarning($"[MamieLive2DController] Parameter not found: {paramName}");
                #endif
            }
        }

        /// <summary>
        /// Récupère la valeur actuelle d'un paramètre
        /// </summary>
        private float GetParameter(string paramName)
        {
            if (_parameterCache == null) return 0f;
            if (_parameterCache.TryGetValue(paramName, out CubismParameter param))
            {
                return param.Value;
            }
            return 0f;
        }

        #endregion

        #region Editor Utilities

        #if UNITY_EDITOR
        private void OnValidate()
        {
            if (_model == null)
            {
                _model = GetComponent<CubismModel>();
            }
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

        [ContextMenu("Test Happy Emotion")]
        private void TestHappy() => SetEmotion(Emotion.Happy, true);

        [ContextMenu("Test Sad Emotion")]
        private void TestSad() => SetEmotion(Emotion.Sad, true);

        [ContextMenu("Test Angry Emotion")]
        private void TestAngry() => SetEmotion(Emotion.Angry, true);

        #endif

        #endregion
    }
}
