using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Attaches to the main Camera and applies a Perlin-noise screen shake whenever
    /// a ScreenShakeEvent is published on the GameEvents bus.
    ///
    /// Hierarchy setup:
    ///   Main Camera (GameObject)
    ///     └─ CameraShake (this component)
    ///
    /// Overlapping shakes are handled by keeping whichever intensity is stronger:
    /// the current decay-adjusted intensity is compared against the incoming one,
    /// and the new shake only takes over when it would produce a larger displacement.
    /// The camera always returns to _originalPosition when the shake finishes.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        // ─── Inspector ────────────────────────────────────────────────────────────

        [Header("Shake Settings")]
        [Tooltip("Oscillation frequency in Hz. 25 Hz gives a tight, punchy feel.")]
        [SerializeField] private float _frequency = 25f;

        // ─── Private state ────────────────────────────────────────────────────────

        private Vector3 _originalPosition;

        // Current shake parameters
        private float _currentIntensity;
        private float _currentDuration;
        private float _elapsed;
        private bool _isShaking;

        // Per-shake Perlin seed so different shakes look different.
        // Offset by 100 on the Y sample axis to decorrelate X and Y motion.
        private float _seed;

        // ─── Unity lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            _originalPosition = transform.localPosition;
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.ScreenShakeEvent>(OnScreenShake);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.ScreenShakeEvent>(OnScreenShake);
            StopShake();
        }

        private void Update()
        {
            if (!_isShaking) return;

            _elapsed += Time.deltaTime;

            if (_elapsed >= _currentDuration)
            {
                StopShake();
                return;
            }

            // Linear decay from 1 → 0 over the full duration.
            float decay = 1f - (_elapsed / _currentDuration);

            // Perlin noise centred at 0: (sample - 0.5) * 2 maps [0,1] → [-1,1].
            float x = (Mathf.PerlinNoise(_seed, _elapsed * _frequency) - 0.5f)
                      * 2f * _currentIntensity * decay;
            float y = (Mathf.PerlinNoise(_seed + 100f, _elapsed * _frequency) - 0.5f)
                      * 2f * _currentIntensity * decay;

            transform.localPosition = _originalPosition + new Vector3(x, y, 0f);
        }

        // ─── Event handler ────────────────────────────────────────────────────────

        private void OnScreenShake(GameEvents.ScreenShakeEvent evt)
        {
            // Calculate what displacement the incoming shake would produce right now
            // (full intensity, no decay yet) and compare against the remaining
            // displacement of the active shake at its current decay stage.
            float incomingPeak = evt.Intensity;
            float activePeak   = _isShaking
                ? _currentIntensity * (1f - (_elapsed / _currentDuration))
                : 0f;

            // Only start a new shake if it is stronger than what is currently running.
            if (incomingPeak >= activePeak)
            {
                StartShake(evt.Intensity, evt.Duration);
            }
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private void StartShake(float intensity, float duration)
        {
            // Capture the camera's resting position at the moment the shake begins
            // so that a shake starting mid-way through another one stays anchored.
            _originalPosition  = transform.localPosition;
            _currentIntensity  = intensity;
            _currentDuration   = duration;
            _elapsed           = 0f;
            _isShaking         = true;

            // Randomise the seed so every shake has a unique Perlin profile.
            _seed = Random.Range(0f, 1000f);
        }

        private void StopShake()
        {
            _isShaking = false;
            transform.localPosition = _originalPosition;
        }
    }
}
