using System.Collections;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Audio
{
    /// <summary>
    /// Manages adaptive music system with layer-based kitchen music and context switching.
    /// Handles crossfades, pause/unpause, and dynamic layer mixing based on fire gauge.
    /// </summary>
    public class MusicController : MonoBehaviour
    {
        [Header("Kitchen Layer Settings")]
        [SerializeField] private float _layerTransitionSpeed = 2f;

        // Kitchen layer sources (4 layers, synchronized)
        private AudioSource[] _kitchenLayers;
        private float[] _targetLayerVolumes;
        private float[] _currentLayerVolumes;
        private bool _kitchenLayersActive;

        // Current music context
        private string _currentContext;
        private bool _isPaused;

        private void Awake()
        {
            CreateKitchenLayers();
        }

        private void Start()
        {
            // Auto-play menu music on initialization
            // Use a small delay to ensure AudioManager is fully ready
            StartCoroutine(AutoPlayMenuMusic());
        }

        private IEnumerator AutoPlayMenuMusic()
        {
            // Wait one frame for AudioManager singleton to finish initialization
            yield return null;

            // Only start menu music if no other context is already playing
            if (string.IsNullOrEmpty(_currentContext))
            {
                SwitchToMenuMusic();
                Debug.Log("[MusicController] Auto-started menu music.");
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Subscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
            GameEvents.Subscribe<GameEvents.MusicContextChangedEvent>(OnMusicContextChanged);
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivatedMusic);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Unsubscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
            GameEvents.Unsubscribe<GameEvents.MusicContextChangedEvent>(OnMusicContextChanged);
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivatedMusic);
        }

        private void Update()
        {
            // Smoothly lerp kitchen layer volumes to targets
            if (_kitchenLayersActive)
            {
                UpdateKitchenLayerVolumes();
            }
        }

        private void CreateKitchenLayers()
        {
            _kitchenLayers = new AudioSource[4];
            _targetLayerVolumes = new float[4];
            _currentLayerVolumes = new float[4];

            for (int i = 0; i < 4; i++)
            {
                GameObject layerObj = new GameObject($"KitchenLayer_{i}");
                layerObj.transform.SetParent(transform);
                _kitchenLayers[i] = layerObj.AddComponent<AudioSource>();
                _kitchenLayers[i].loop = true;
                _kitchenLayers[i].playOnAwake = false;
                _kitchenLayers[i].volume = 0f;
                _targetLayerVolumes[i] = 0f;
                _currentLayerVolumes[i] = 0f;
            }
        }

        private void OnStageStarted(GameEvents.StageStartedEvent evt)
        {
            switch (evt.StageType)
            {
                case "Market":
                    SwitchToMarketMusic();
                    break;
                case "Kitchen":
                    SwitchToKitchenMusic();
                    break;
                case "MamieChallenge":
                    SwitchToMamieChallengeMusic();
                    break;
                default:
                    SwitchToMenuMusic();
                    break;
            }
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt)
        {
            // Play victory or defeat stinger
            if (evt.IsSuccess)
            {
                PlayStinger(AudioManager.Instance.VictoryStinger);
            }
            else
            {
                PlayStinger(AudioManager.Instance.DefeatStinger);
            }
        }

        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            if (!_kitchenLayersActive) return;

            // Map fire zone to layer volumes
            switch (evt.FireZone)
            {
                case "Cold":
                case "Tepid":
                    // Layer 0 only
                    SetLayerTargets(1f, 0f, 0f, 0f);
                    break;

                case "Ok":
                    // Layers 0-1
                    SetLayerTargets(1f, 1f, 0f, 0f);
                    break;

                case "Good":
                    // Layers 0-2
                    SetLayerTargets(1f, 1f, 1f, 0f);
                    break;

                case "Hot":
                    // All layers
                    SetLayerTargets(1f, 1f, 1f, 1f);
                    break;
            }
        }

        private void OnPauseStateChanged(GameEvents.PauseStateChangedEvent evt)
        {
            _isPaused = evt.IsPaused;

            if (_kitchenLayersActive)
            {
                for (int i = 0; i < _kitchenLayers.Length; i++)
                {
                    if (_isPaused)
                    {
                        _kitchenLayers[i].Pause();
                    }
                    else
                    {
                        _kitchenLayers[i].UnPause();
                    }
                }
            }
            else
            {
                if (_isPaused)
                {
                    AudioManager.Instance.MusicSourceA.Pause();
                    AudioManager.Instance.MusicSourceB.Pause();
                }
                else
                {
                    AudioManager.Instance.MusicSourceA.UnPause();
                    AudioManager.Instance.MusicSourceB.UnPause();
                }
            }
        }

        private void OnMusicContextChanged(GameEvents.MusicContextChangedEvent evt)
        {
            switch (evt.Context)
            {
                case "Menu":
                    SwitchToMenuMusic();
                    break;
                case "Market":
                    SwitchToMarketMusic();
                    break;
                case "Kitchen":
                    SwitchToKitchenMusic();
                    break;
                case "MamieChallenge":
                    SwitchToMamieChallengeMusic();
                    break;
            }
        }

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            // Play menu music when returning to MainMenu (from Results, Boot, etc.)
            if (evt.NewState == GameState.MainMenu && _currentContext != "Menu")
            {
                SwitchToMenuMusic();
            }
        }

        private void SwitchToMenuMusic()
        {
            StopKitchenLayers();
            var clip = AudioManager.Instance != null ? AudioManager.Instance.MenuMusic : null;
            if (clip == null)
            {
                Debug.LogWarning("[MusicController] Menu music clip is NULL! Run 'Mamie Cuisine > Sprint 14 > 3. Assigner Clips'.");
                _currentContext = "Menu";
                return;
            }
            CrossfadeToClip(clip);
            _currentContext = "Menu";
        }

        private void SwitchToMarketMusic()
        {
            StopKitchenLayers();
            var clip = AudioManager.Instance != null ? AudioManager.Instance.MarketMusic : null;
            if (clip == null)
            {
                Debug.LogWarning("[MusicController] Market music clip is NULL!");
                _currentContext = "Market";
                return;
            }
            CrossfadeToClip(clip);
            _currentContext = "Market";
        }

        private void SwitchToKitchenMusic()
        {
            StopNonKitchenMusic();
            StartKitchenLayers();
            _currentContext = "Kitchen";
        }

        private void SwitchToMamieChallengeMusic()
        {
            StopKitchenLayers();
            CrossfadeToClip(AudioManager.Instance.MamieChallengeMusic);
            _currentContext = "MamieChallenge";
        }

        private void StartKitchenLayers()
        {
            if (_kitchenLayersActive) return;

            AudioClip[] layers = AudioManager.Instance.KitchenLayers;
            if (layers == null || layers.Length < 4) return;

            // Assign clips and start all layers synchronized at volume 0
            for (int i = 0; i < 4; i++)
            {
                _kitchenLayers[i].clip = layers[i];
                _kitchenLayers[i].volume = 0f;
                _currentLayerVolumes[i] = 0f;
                _kitchenLayers[i].Play();
            }

            // Start with layer 0 only (Cold/Tepid zone)
            SetLayerTargets(1f, 0f, 0f, 0f);
            _kitchenLayersActive = true;
        }

        private void StopKitchenLayers()
        {
            if (!_kitchenLayersActive) return;

            for (int i = 0; i < _kitchenLayers.Length; i++)
            {
                _kitchenLayers[i].Stop();
                _kitchenLayers[i].volume = 0f;
                _currentLayerVolumes[i] = 0f;
                _targetLayerVolumes[i] = 0f;
            }

            _kitchenLayersActive = false;
        }

        private void StopNonKitchenMusic()
        {
            AudioManager.Instance.MusicSourceA.Stop();
            AudioManager.Instance.MusicSourceB.Stop();
        }

        private void CrossfadeToClip(AudioClip clip)
        {
            if (clip == null) return;

            StartCoroutine(CrossfadeCoroutine(clip));
        }

        private IEnumerator CrossfadeCoroutine(AudioClip newClip)
        {
            AudioSource sourceA = AudioManager.Instance.MusicSourceA;
            AudioSource sourceB = AudioManager.Instance.MusicSourceB;

            // Determine which source is currently playing
            AudioSource currentSource = sourceA.isPlaying ? sourceA : sourceB;
            AudioSource nextSource = currentSource == sourceA ? sourceB : sourceA;

            // Setup next source
            nextSource.clip = newClip;
            nextSource.volume = 0f;
            nextSource.Play();

            float elapsed = 0f;
            float duration = GameConstants.MUSIC_CROSSFADE_DURATION;
            float startVolume = currentSource.volume;
            float targetVolume = AudioManager.Instance.MusicVolume;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                currentSource.volume = Mathf.Lerp(startVolume, 0f, t);
                nextSource.volume = Mathf.Lerp(0f, targetVolume, t);

                yield return null;
            }

            // Finalize
            currentSource.Stop();
            currentSource.volume = 0f;
            nextSource.volume = targetVolume;
        }

        private void PlayStinger(AudioClip stinger)
        {
            if (stinger == null) return;

            // Play stinger on a temporary source
            AudioManager.Instance.PlaySFX(stinger, 1f, 10); // High priority
        }

        private void SetLayerTargets(float v0, float v1, float v2, float v3)
        {
            _targetLayerVolumes[0] = v0;
            _targetLayerVolumes[1] = v1;
            _targetLayerVolumes[2] = v2;
            _targetLayerVolumes[3] = v3;
        }

        private void UpdateKitchenLayerVolumes()
        {
            float masterVolume = AudioManager.Instance.MusicVolume;

            for (int i = 0; i < 4; i++)
            {
                _currentLayerVolumes[i] = Mathf.Lerp(
                    _currentLayerVolumes[i],
                    _targetLayerVolumes[i],
                    Time.deltaTime * _layerTransitionSpeed
                );

                _kitchenLayers[i].volume = _currentLayerVolumes[i] * masterVolume;
            }
        }

        /// <summary>
        /// Called by AudioManager when music volume changes.
        /// </summary>
        public void OnMusicVolumeChanged()
        {
            if (_kitchenLayersActive)
            {
                UpdateKitchenLayerVolumes();
            }
        }

        private void OnPowerUpActivatedMusic(GameEvents.PowerUpActivatedEvent evt)
        {
            // Only duck for in-grid special tile activations
            if (evt.PowerUpType is "Elan" or "Explosion" or "Tornade")
            {
                StartCoroutine(BriefMusicDuck(evt.IsMegaCombo ? 0.6f : 0.3f));
            }
        }

        private IEnumerator BriefMusicDuck(float duration)
        {
            float originalVolume = AudioManager.Instance.MusicVolume;
            float duckVolume = originalVolume * 0.4f;
            float fadeTime = 0.1f;

            // Duck down
            if (_kitchenLayersActive)
            {
                for (int i = 0; i < _kitchenLayers.Length; i++)
                    _targetLayerVolumes[i] *= 0.4f;
            }
            else
            {
                var source = AudioManager.Instance.MusicSourceA;
                if (source != null && source.isPlaying)
                {
                    float startVol = source.volume;
                    float elapsed = 0f;
                    while (elapsed < fadeTime)
                    {
                        elapsed += Time.deltaTime;
                        source.volume = Mathf.Lerp(startVol, duckVolume, elapsed / fadeTime);
                        yield return null;
                    }
                }
            }

            yield return new WaitForSeconds(duration);

            // Restore
            if (_kitchenLayersActive)
            {
                // Re-trigger the fire gauge handler to restore proper layer levels
                // by forcing a full recalculation on next UpdateKitchenLayerVolumes pass.
                // Target volumes were scaled down; scaling them back up by re-applying
                // the zone mapping is handled naturally once the gauge event fires again.
                // For an immediate restore we simply undo the 0.4 scale applied above.
                for (int i = 0; i < _kitchenLayers.Length; i++)
                {
                    if (_targetLayerVolumes[i] > 0f)
                        _targetLayerVolumes[i] = Mathf.Min(_targetLayerVolumes[i] / 0.4f, 1f);
                }
            }
            else
            {
                var source = AudioManager.Instance.MusicSourceA;
                if (source != null)
                {
                    float startVol = source.volume;
                    float elapsed = 0f;
                    while (elapsed < fadeTime)
                    {
                        elapsed += Time.deltaTime;
                        source.volume = Mathf.Lerp(startVol, originalVolume, elapsed / fadeTime);
                        yield return null;
                    }
                }
            }
        }
    }
}
