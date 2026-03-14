using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Subscribes to FireGaugeChangedEvent and plays/stops FireEmber VFX
    /// at the top of the fire gauge. Intensity scales with gauge level.
    /// When gauge is full, triggers an eruption burst.
    ///
    /// Attach to a persistent gameplay GameObject.
    ///
    /// Inspector wiring:
    ///   _gaugeTopWorldPos  World position of the fire gauge top (where embers spawn).
    ///                      If unset, defaults to Vector3(3.5, 6, 0).
    /// </summary>
    public class FireEmberVFXController : MonoBehaviour
    {
        [Header("Gauge Position")]
        [Tooltip("World position where ember particles spawn (top of fire gauge).")]
        [SerializeField] private Vector3 _gaugeTopWorldPos = new Vector3(3.5f, 6f, 0f);

        [Header("Thresholds")]
        [SerializeField] private float _minIntensityThreshold = 0.3f;
        [SerializeField] private float _fullThreshold = 0.95f;

        private ParticleSystem _activeEmberPS;
        private bool _isPlaying;
        private bool _hasErupted;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            StopEmbers();
        }

        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            float ratio = evt.MaxValue > 0f ? evt.CurrentValue / evt.MaxValue : 0f;

            if (ratio < _minIntensityThreshold)
            {
                StopEmbers();
                _hasErupted = false;
                return;
            }

            // Start or update embers
            if (!_isPlaying)
            {
                StartEmbers();
            }

            // Scale emission rate based on gauge level
            if (_activeEmberPS != null)
            {
                var emission = _activeEmberPS.emission;
                // Remap ratio from [threshold..1] to [2..15] particles/sec
                float t = Mathf.InverseLerp(_minIntensityThreshold, 1f, ratio);
                emission.rateOverTime = Mathf.Lerp(2f, 15f, t);
            }

            // Eruption burst when gauge is full (fire once per fill)
            if (ratio >= _fullThreshold && !_hasErupted)
            {
                _hasErupted = true;
                if (_activeEmberPS != null)
                {
                    _activeEmberPS.Emit(20);
                }
            }
            else if (ratio < _fullThreshold)
            {
                _hasErupted = false;
            }
        }

        private void StartEmbers()
        {
            if (!VFXPoolManager.HasInstance) return;

            _activeEmberPS = VFXPoolManager.Instance.Play(VFXType.FireEmber, _gaugeTopWorldPos);
            if (_activeEmberPS != null)
            {
                // Override to looping mode so it stays active while gauge is hot
                var main = _activeEmberPS.main;
                main.loop = true;
                _isPlaying = true;
            }
        }

        private void StopEmbers()
        {
            if (_activeEmberPS != null && _isPlaying)
            {
                _activeEmberPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                // VFXPoolManager will recycle it once IsAlive returns false
                _activeEmberPS = null;
            }
            _isPlaying = false;
        }
    }
}
