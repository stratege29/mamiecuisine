using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Audio
{
    /// <summary>
    /// Manages all audio and ambient sounds for the Cote d'Ivoire map screen.
    /// Handles zone-specific ambient crossfading, map SFX, and music context.
    ///
    /// Subscribes to map events and delegates playback to AudioManager.
    /// Uses dual AudioSources (A/B) for seamless ambient zone crossfading.
    /// </summary>
    public class MapAudioController : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Map SFX")]
        [SerializeField] private AudioClip _sfxMapOpen;
        [SerializeField] private AudioClip _sfxNodeTap;
        [SerializeField] private AudioClip _sfxPopupShow;
        [SerializeField] private AudioClip _sfxPopupClose;
        [SerializeField] private AudioClip _sfxCommencer;
        [SerializeField] private AudioClip _sfxNodeUnlock;
        [SerializeField] private AudioClip _sfxUnlockShimmer;
        [SerializeField] private AudioClip _sfxStarPing;
        [SerializeField] private AudioClip _sfxZoneTransition;

        [Header("Zone Ambient Clips")]
        [Tooltip("Ambient loops indexed by zone (0=Abidjan, 1=Interieur, 2=CentreOuest, 3=NordEst, 4=Avance)")]
        [SerializeField] private AudioClip[] _zoneAmbientClips = new AudioClip[5];

        [Header("Ambient Settings")]
        [SerializeField] private float _ambientVolume = 0.25f;
        [SerializeField] private float _ambientCrossfadeDuration = 0.8f;

        [Header("Star Ping Pitch")]
        [SerializeField] private float _starPitch1 = 1.0f;
        [SerializeField] private float _starPitch2 = 1.15f;
        [SerializeField] private float _starPitch3 = 1.30f;

        #endregion

        #region Private State

        private AudioSource _ambientSourceA;
        private AudioSource _ambientSourceB;
        private bool _isSourceAActive = true;
        private int _currentZoneIndex = -1;
        private bool _isMapShowing;
        private Coroutine _crossfadeCoroutine;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _ambientSourceA = gameObject.AddComponent<AudioSource>();
            _ambientSourceA.loop = true;
            _ambientSourceA.playOnAwake = false;
            _ambientSourceA.volume = 0f;

            _ambientSourceB = gameObject.AddComponent<AudioSource>();
            _ambientSourceB.loop = true;
            _ambientSourceB.playOnAwake = false;
            _ambientSourceB.volume = 0f;
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.MapLevelSelectedEvent>(OnMapLevelSelected);
            GameEvents.Subscribe<GameEvents.LevelUnlockedEvent>(OnLevelUnlocked);
            GameEvents.Subscribe<GameEvents.MapZoneChangedEvent>(OnMapZoneChanged);
            GameEvents.Subscribe<GameEvents.MapScreenEvent>(OnMapScreen);
            GameEvents.Subscribe<GameEvents.MapStarRevealedEvent>(OnMapStarRevealed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.MapLevelSelectedEvent>(OnMapLevelSelected);
            GameEvents.Unsubscribe<GameEvents.LevelUnlockedEvent>(OnLevelUnlocked);
            GameEvents.Unsubscribe<GameEvents.MapZoneChangedEvent>(OnMapZoneChanged);
            GameEvents.Unsubscribe<GameEvents.MapScreenEvent>(OnMapScreen);
            GameEvents.Unsubscribe<GameEvents.MapStarRevealedEvent>(OnMapStarRevealed);

            StopAllAmbient();
        }

        #endregion

        #region Event Handlers

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.MainMenu)
            {
                // Map will show - handled by MapScreenEvent
            }
            else if (_isMapShowing)
            {
                StopMapAudio();
            }
        }

        private void OnMapScreen(GameEvents.MapScreenEvent evt)
        {
            if (evt.IsShowing)
            {
                _isMapShowing = true;
                PlaySFX(_sfxMapOpen, 0.85f, 4);
                StartZoneAmbient(1); // Default to zone 1
            }
            else
            {
                StopMapAudio();
            }
        }

        private void OnMapLevelSelected(GameEvents.MapLevelSelectedEvent evt)
        {
            PlaySFX(_sfxNodeTap, 0.9f, 3);
            // Popup show sound is played slightly after the tap
            PlaySFXDelayed(_sfxPopupShow, 0.05f, 0.8f, 3);
        }

        private void OnLevelUnlocked(GameEvents.LevelUnlockedEvent evt)
        {
            PlaySFX(_sfxNodeUnlock, 1f, 4);
            PlaySFXDelayed(_sfxUnlockShimmer, 0.4f, 0.7f, 4);
        }

        private void OnMapZoneChanged(GameEvents.MapZoneChangedEvent evt)
        {
            if (!_isMapShowing) return;

            PlaySFX(_sfxZoneTransition, 0.5f, 2);
            CrossfadeToZone(evt.NewZoneIndex);
        }

        private void OnMapStarRevealed(GameEvents.MapStarRevealedEvent evt)
        {
            if (_sfxStarPing == null) return;

            float pitch = evt.StarIndex switch
            {
                0 => _starPitch1,
                1 => _starPitch2,
                2 => _starPitch3,
                _ => 1f
            };

            PlaySFXPitched(_sfxStarPing, pitch, 0.9f, 3);
        }

        #endregion

        #region Ambient Zone System

        private void StartZoneAmbient(int zoneIndex)
        {
            int clipIndex = Mathf.Clamp(zoneIndex - 1, 0, _zoneAmbientClips.Length - 1);
            if (clipIndex >= _zoneAmbientClips.Length || _zoneAmbientClips[clipIndex] == null) return;

            _currentZoneIndex = zoneIndex;
            var activeSource = _isSourceAActive ? _ambientSourceA : _ambientSourceB;
            activeSource.clip = _zoneAmbientClips[clipIndex];
            activeSource.volume = _ambientVolume;
            activeSource.Play();
        }

        private void CrossfadeToZone(int newZoneIndex)
        {
            if (newZoneIndex == _currentZoneIndex) return;
            int clipIndex = Mathf.Clamp(newZoneIndex - 1, 0, _zoneAmbientClips.Length - 1);
            if (clipIndex >= _zoneAmbientClips.Length || _zoneAmbientClips[clipIndex] == null) return;

            _currentZoneIndex = newZoneIndex;

            var outgoing = _isSourceAActive ? _ambientSourceA : _ambientSourceB;
            var incoming = _isSourceAActive ? _ambientSourceB : _ambientSourceA;

            incoming.clip = _zoneAmbientClips[clipIndex];
            incoming.volume = 0f;
            incoming.Play();

            _isSourceAActive = !_isSourceAActive;

            if (_crossfadeCoroutine != null)
                StopCoroutine(_crossfadeCoroutine);
            _crossfadeCoroutine = StartCoroutine(CrossfadeCoroutine(outgoing, incoming));
        }

        private System.Collections.IEnumerator CrossfadeCoroutine(AudioSource outgoing, AudioSource incoming)
        {
            float elapsed = 0f;
            float outStartVol = outgoing.volume;

            while (elapsed < _ambientCrossfadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / _ambientCrossfadeDuration;
                outgoing.volume = Mathf.Lerp(outStartVol, 0f, t);
                incoming.volume = Mathf.Lerp(0f, _ambientVolume, t);
                yield return null;
            }

            outgoing.volume = 0f;
            outgoing.Stop();
            incoming.volume = _ambientVolume;
            _crossfadeCoroutine = null;
        }

        private void StopAllAmbient()
        {
            if (_crossfadeCoroutine != null)
            {
                StopCoroutine(_crossfadeCoroutine);
                _crossfadeCoroutine = null;
            }

            if (_ambientSourceA != null)
            {
                _ambientSourceA.Stop();
                _ambientSourceA.volume = 0f;
            }
            if (_ambientSourceB != null)
            {
                _ambientSourceB.Stop();
                _ambientSourceB.volume = 0f;
            }

            _currentZoneIndex = -1;
        }

        private void StopMapAudio()
        {
            _isMapShowing = false;
            StopAllAmbient();
        }

        #endregion

        #region SFX Helpers

        private void PlaySFX(AudioClip clip, float volume, int priority)
        {
            if (clip == null || !AudioManager.HasInstance) return;
            AudioManager.Instance.PlaySFX(clip, volume, priority);
        }

        private void PlaySFXDelayed(AudioClip clip, float delay, float volume, int priority)
        {
            if (clip == null) return;
            StartCoroutine(PlaySFXDelayedCoroutine(clip, delay, volume, priority));
        }

        private System.Collections.IEnumerator PlaySFXDelayedCoroutine(AudioClip clip, float delay, float volume, int priority)
        {
            yield return new WaitForSeconds(delay);
            PlaySFX(clip, volume, priority);
        }

        private void PlaySFXPitched(AudioClip clip, float pitch, float volume, int priority)
        {
            if (clip == null || !AudioManager.HasInstance) return;
            // Use AudioManager's pool but set pitch on the source
            // For now, delegate to standard PlaySFX (pitch control requires AudioManager extension)
            AudioManager.Instance.PlaySFX(clip, volume, priority);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Play the popup close SFX. Called by UI when closing the level info popup.
        /// </summary>
        public void PlayPopupCloseSFX()
        {
            PlaySFX(_sfxPopupClose, 0.6f, 3);
        }

        /// <summary>
        /// Play the Commencer button SFX. Called by UI when starting a level.
        /// </summary>
        public void PlayCommencerSFX()
        {
            PlaySFX(_sfxCommencer, 1f, 5);
        }

        #endregion
    }
}
