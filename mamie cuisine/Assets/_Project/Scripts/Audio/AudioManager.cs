using System.Collections;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Audio
{
    /// <summary>
    /// Central audio management singleton for Mamie Cuisine.
    /// Manages music sources (A/B for crossfade), voice source, and SFX pool.
    /// Handles volume control, ducking, and provides access to child controllers.
    /// </summary>
    public class AudioManager : Singleton<AudioManager>
    {
        [Header("Music Clips")]
        [SerializeField] private AudioClip _menuMusic;
        [SerializeField] private AudioClip _marketMusic;
        [SerializeField] private AudioClip[] _kitchenLayers; // 4 layers for adaptive music
        [SerializeField] private AudioClip _mamieChallengeMusic;
        [SerializeField] private AudioClip _victoryStinger;
        [SerializeField] private AudioClip _defeatStinger;

        // Music sources for crossfading
        private AudioSource _musicSourceA;
        private AudioSource _musicSourceB;
        private AudioSource _activeMusicSource;

        // Voice and SFX
        private AudioSource _voiceSource;
        private AudioSource[] _sfxPool;
        private int[] _sfxPriorities;

        // Volume settings
        private float _musicVolume;
        private float _sfxVolume;
        private float _voiceVolume;
        private float _musicDuckTarget;
        private bool _isMusicDucked;
        private Coroutine _duckCoroutine;

        // Child controllers
        private MusicController _musicController;
        private SFXController _sfxController;
        private HapticFeedbackController _hapticController;
        private FeedbackOrchestrator _feedbackOrchestrator;

        // Public accessors
        public MusicController Music => _musicController;
        public AudioSource MusicSourceA => _musicSourceA;
        public AudioSource MusicSourceB => _musicSourceB;
        public float MusicVolume => _musicVolume;
        public AudioClip MenuMusic => _menuMusic;
        public AudioClip MarketMusic => _marketMusic;
        public AudioClip[] KitchenLayers => _kitchenLayers;
        public AudioClip MamieChallengeMusic => _mamieChallengeMusic;
        public AudioClip VictoryStinger => _victoryStinger;
        public AudioClip DefeatStinger => _defeatStinger;

        protected override void OnSingletonInitialized()
        {
            // Load saved volume settings
            _musicVolume = PlayerPrefs.GetFloat("MusicVolume", GameConstants.DEFAULT_MUSIC_VOLUME);
            _sfxVolume = PlayerPrefs.GetFloat("SFXVolume", GameConstants.DEFAULT_SFX_VOLUME);
            _voiceVolume = PlayerPrefs.GetFloat("VoiceVolume", GameConstants.DEFAULT_VOICE_VOLUME);

            HapticsManager.Initialize();

            CreateAudioSources();
            CreateChildControllers();

            Debug.Log($"[AudioManager] Initialized. Music vol={_musicVolume:F2}, SFX vol={_sfxVolume:F2}");
            Debug.Log($"[AudioManager] Clips: Menu={(_menuMusic != null ? _menuMusic.name : "NULL")}, " +
                $"Market={(_marketMusic != null ? _marketMusic.name : "NULL")}, " +
                $"Kitchen layers={(_kitchenLayers != null ? _kitchenLayers.Length.ToString() : "NULL")}, " +
                $"Victory={(_victoryStinger != null ? _victoryStinger.name : "NULL")}, " +
                $"Defeat={(_defeatStinger != null ? _defeatStinger.name : "NULL")}");
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.AudioVolumeChangedEvent>(OnAudioVolumeChanged);
            GameEvents.Subscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.AudioVolumeChangedEvent>(OnAudioVolumeChanged);
            GameEvents.Unsubscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        private void CreateAudioSources()
        {
            // Create music sources A and B for crossfading
            GameObject musicAObj = new GameObject("MusicSource_A");
            musicAObj.transform.SetParent(transform);
            _musicSourceA = musicAObj.AddComponent<AudioSource>();
            _musicSourceA.loop = true;
            _musicSourceA.playOnAwake = false;
            _musicSourceA.volume = _musicVolume;

            GameObject musicBObj = new GameObject("MusicSource_B");
            musicBObj.transform.SetParent(transform);
            _musicSourceB = musicBObj.AddComponent<AudioSource>();
            _musicSourceB.loop = true;
            _musicSourceB.playOnAwake = false;
            _musicSourceB.volume = _musicVolume;

            _activeMusicSource = _musicSourceA;

            // Create voice source
            GameObject voiceObj = new GameObject("VoiceSource");
            voiceObj.transform.SetParent(transform);
            _voiceSource = voiceObj.AddComponent<AudioSource>();
            _voiceSource.loop = false;
            _voiceSource.playOnAwake = false;
            _voiceSource.volume = _voiceVolume;

            // Create SFX pool
            _sfxPool = new AudioSource[GameConstants.SFX_POOL_SIZE];
            _sfxPriorities = new int[GameConstants.SFX_POOL_SIZE];

            for (int i = 0; i < GameConstants.SFX_POOL_SIZE; i++)
            {
                GameObject sfxObj = new GameObject($"SFXSource_{i}");
                sfxObj.transform.SetParent(transform);
                _sfxPool[i] = sfxObj.AddComponent<AudioSource>();
                _sfxPool[i].loop = false;
                _sfxPool[i].playOnAwake = false;
                _sfxPool[i].volume = _sfxVolume;
                _sfxPriorities[i] = 0;
            }
        }

        private void CreateChildControllers()
        {
            // Find or create child controllers
            _musicController = GetComponentInChildren<MusicController>();
            if (_musicController == null)
            {
                GameObject musicCtrlObj = new GameObject("MusicController");
                musicCtrlObj.transform.SetParent(transform);
                _musicController = musicCtrlObj.AddComponent<MusicController>();
            }

            _sfxController = GetComponentInChildren<SFXController>();
            if (_sfxController == null)
            {
                GameObject sfxCtrlObj = new GameObject("SFXController");
                sfxCtrlObj.transform.SetParent(transform);
                _sfxController = sfxCtrlObj.AddComponent<SFXController>();
            }

            _hapticController = GetComponentInChildren<HapticFeedbackController>();
            if (_hapticController == null)
            {
                GameObject hapticCtrlObj = new GameObject("HapticFeedbackController");
                hapticCtrlObj.transform.SetParent(transform);
                _hapticController = hapticCtrlObj.AddComponent<HapticFeedbackController>();
            }

            _feedbackOrchestrator = GetComponentInChildren<FeedbackOrchestrator>();
            if (_feedbackOrchestrator == null)
            {
                GameObject orchestratorObj = new GameObject("FeedbackOrchestrator");
                orchestratorObj.transform.SetParent(transform);
                _feedbackOrchestrator = orchestratorObj.AddComponent<FeedbackOrchestrator>();
            }
        }

        /// <summary>
        /// Play a one-shot SFX from the pool with priority support.
        /// Higher priority sounds can steal from lower priority sources.
        /// </summary>
        public void PlaySFX(AudioClip clip, float volumeScale = 1f, int priority = 1, float pitch = 1f)
        {
            if (clip == null) return;

            // Find first idle source
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                if (!_sfxPool[i].isPlaying)
                {
                    PlaySFXOnSource(i, clip, volumeScale, priority, pitch);
                    return;
                }
            }

            // All sources busy - steal from lowest priority
            int lowestPriorityIndex = 0;
            int lowestPriority = _sfxPriorities[0];

            for (int i = 1; i < _sfxPool.Length; i++)
            {
                if (_sfxPriorities[i] < lowestPriority)
                {
                    lowestPriority = _sfxPriorities[i];
                    lowestPriorityIndex = i;
                }
            }

            // Only steal if our priority is higher
            if (priority > lowestPriority)
            {
                PlaySFXOnSource(lowestPriorityIndex, clip, volumeScale, priority, pitch);
            }
        }

        private void PlaySFXOnSource(int index, AudioClip clip, float volumeScale, int priority, float pitch = 1f)
        {
            _sfxPool[index].clip = clip;
            _sfxPool[index].volume = _sfxVolume * volumeScale;
            _sfxPool[index].pitch = pitch;
            _sfxPool[index].Play();
            _sfxPriorities[index] = priority;
        }

        /// <summary>
        /// Play a voice clip and duck the music.
        /// </summary>
        public void PlayVoiceClip(AudioClip clip)
        {
            if (clip == null) return;

            _voiceSource.clip = clip;
            _voiceSource.volume = _voiceVolume;
            _voiceSource.Play();

            // Start ducking
            if (_duckCoroutine != null)
            {
                StopCoroutine(_duckCoroutine);
            }
            _duckCoroutine = StartCoroutine(DuckMusicCoroutine());
        }

        private IEnumerator DuckMusicCoroutine()
        {
            _isMusicDucked = true;
            float targetVolume = _musicVolume * GameConstants.MUSIC_DUCK_VOLUME;
            float elapsed = 0f;

            // Duck down
            float startVolumeA = _musicSourceA.volume;
            float startVolumeB = _musicSourceB.volume;

            while (elapsed < GameConstants.MUSIC_DUCK_FADE_DURATION)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / GameConstants.MUSIC_DUCK_FADE_DURATION;
                _musicSourceA.volume = Mathf.Lerp(startVolumeA, targetVolume, t);
                _musicSourceB.volume = Mathf.Lerp(startVolumeB, targetVolume * (_musicSourceB.volume / _musicVolume), t);
                yield return null;
            }

            // Wait for voice to finish
            while (_voiceSource.isPlaying)
            {
                yield return null;
            }

            // Restore music
            elapsed = 0f;
            startVolumeA = _musicSourceA.volume;
            startVolumeB = _musicSourceB.volume;

            while (elapsed < GameConstants.MUSIC_RESTORE_FADE_DURATION)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / GameConstants.MUSIC_RESTORE_FADE_DURATION;
                _musicSourceA.volume = Mathf.Lerp(startVolumeA, _musicVolume, t);
                _musicSourceB.volume = Mathf.Lerp(startVolumeB, _musicVolume * (_musicSourceB.volume / targetVolume), t);
                yield return null;
            }

            _isMusicDucked = false;
            _duckCoroutine = null;
        }

        public void SetMusicVolume(float volume)
        {
            _musicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat("MusicVolume", _musicVolume);
            PlayerPrefs.Save();

            if (!_isMusicDucked)
            {
                _musicSourceA.volume = _musicVolume;
                _musicSourceB.volume = _musicVolume;
            }

            // Notify MusicController to update layer volumes
            if (_musicController != null)
            {
                _musicController.OnMusicVolumeChanged();
            }
        }

        public void SetSFXVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat("SFXVolume", _sfxVolume);
            PlayerPrefs.Save();

            // Update all SFX sources
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                if (_sfxPool[i].isPlaying)
                {
                    _sfxPool[i].volume = _sfxVolume;
                }
            }
        }

        public void SetVoiceVolume(float volume)
        {
            _voiceVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat("VoiceVolume", _voiceVolume);
            PlayerPrefs.Save();

            _voiceSource.volume = _voiceVolume;
        }

        private void OnAudioVolumeChanged(GameEvents.AudioVolumeChangedEvent evt)
        {
            switch (evt.Category)
            {
                case "Music":
                    SetMusicVolume(evt.Volume);
                    break;
                case "SFX":
                    SetSFXVolume(evt.Volume);
                    break;
                case "Voice":
                    SetVoiceVolume(evt.Volume);
                    break;
            }
        }

        private void OnVoiceComment(GameEvents.VoiceCommentEvent evt)
        {
            // Voice clip loading would happen here if we had audio clip keys
            // For now, this is a hook for future implementation
            // PlayVoiceClip(loadedClip);
        }
    }
}
