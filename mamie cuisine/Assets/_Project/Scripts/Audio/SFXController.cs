using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Audio
{
    /// <summary>
    /// Maps gameplay events to SFX playback.
    /// Subscribes to GameEvents and routes appropriate audio clips via AudioManager.
    /// </summary>
    public class SFXController : MonoBehaviour
    {
        [Header("Match SFX")]
        [SerializeField] private AudioClip _sfxSwap;
        [SerializeField] private AudioClip _sfxMatchFiller;
        [SerializeField] private AudioClip _sfxMatchRecipe;
        [SerializeField] private AudioClip _sfxMatch4Elan;
        [SerializeField] private AudioClip _sfxMatch5Tornade;

        [Header("Special Activation SFX")]
        [SerializeField] private AudioClip _sfxActivationElan;
        [SerializeField] private AudioClip _sfxActivationExplosion;
        [SerializeField] private AudioClip _sfxActivationTornade;
        [SerializeField] private AudioClip _sfxTornadeMega;

        [Header("Combo SFX")]
        [SerializeField] private AudioClip _sfxCascadeX3;
        [SerializeField] private AudioClip _sfxCascadeX5Djakouadjo;

        [Header("Special Tile Creation SFX")]
        [SerializeField] private AudioClip _sfxSpecialCreated;

        [Header("Feedback SFX")]
        [SerializeField] private AudioClip _sfxCaurisCoins;
        [SerializeField] private AudioClip _sfxStarWon;
        [SerializeField] private AudioClip _sfxFireLow;
        [SerializeField] private AudioClip _sfxFireOut;

        [Header("Ambiance")]
        [SerializeField] private AudioClip _sfxMarketAmbiance;
        [SerializeField] private AudioClip _sfxKitchenAmbiance;

        private AudioSource _ambianceSource;
        private bool _isAmbiancePlaying;

        private void Awake()
        {
            // Create dedicated ambiance source
            GameObject ambianceObj = new GameObject("AmbianceSource");
            ambianceObj.transform.SetParent(transform);
            _ambianceSource = ambianceObj.AddComponent<AudioSource>();
            _ambianceSource.loop = true;
            _ambianceSource.playOnAwake = false;
            _ambianceSource.volume = 0.5f;
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Subscribe<GameEvents.FireWarningEvent>(OnFireWarning);
            GameEvents.Subscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);
            GameEvents.Subscribe<GameEvents.StageStarsCalculatedEvent>(OnStageStarsCalculated);
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Subscribe<GameEvents.DeadlockShuffleEvent>(OnDeadlockShuffle);
            GameEvents.Subscribe<GameEvents.SpecialTileCreatedEvent>(OnSpecialTileCreated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Unsubscribe<GameEvents.FireWarningEvent>(OnFireWarning);
            GameEvents.Unsubscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);
            GameEvents.Unsubscribe<GameEvents.StageStarsCalculatedEvent>(OnStageStarsCalculated);
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Unsubscribe<GameEvents.DeadlockShuffleEvent>(OnDeadlockShuffle);
            GameEvents.Unsubscribe<GameEvents.SpecialTileCreatedEvent>(OnSpecialTileCreated);
        }

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            if (evt.IsRecipeMatch)
            {
                // Recipe match - high priority
                AudioManager.Instance.PlaySFX(_sfxMatchRecipe, 1f, 3);
            }
            else
            {
                // Regular match or filler match
                switch (evt.MatchType)
                {
                    case "Match4":
                        AudioManager.Instance.PlaySFX(_sfxMatch4Elan, 1f, 2);
                        break;
                    case "Match5":
                    case "MatchL":
                    case "MatchT":
                        AudioManager.Instance.PlaySFX(_sfxMatch5Tornade, 1f, 2);
                        break;
                    default:
                        // Regular 3-match
                        AudioManager.Instance.PlaySFX(_sfxMatchFiller, 1f, 1);
                        break;
                }
            }
        }

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (evt.IsMegaCombo)
            {
                // Mega combo - Djakouadjo!
                AudioManager.Instance.PlaySFX(_sfxCascadeX5Djakouadjo, 1f, 5);
            }
            else if (evt.CascadeDepth >= 3)
            {
                // Pitch escalation: +10% per cascade depth above 2, capped at +30%
                float pitch = 1f + (evt.CascadeDepth - 2) * 0.1f;
                pitch = Mathf.Min(pitch, 1.3f);
                AudioManager.Instance.PlaySFX(_sfxCascadeX3, 1f, 3, pitch);
            }
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            if (evt.IsMegaCombo)
            {
                // Mega combo activation (e.g., Tornade + Tornade)
                AudioManager.Instance.PlaySFX(_sfxTornadeMega, 1f, 5);
            }
            else
            {
                // Regular power-up activation
                switch (evt.PowerUpType)
                {
                    case "Elan":
                        AudioManager.Instance.PlaySFX(_sfxActivationElan, 1f, 3);
                        break;
                    case "Explosion":
                        AudioManager.Instance.PlaySFX(_sfxActivationExplosion, 1f, 3);
                        break;
                    case "Tornade":
                        AudioManager.Instance.PlaySFX(_sfxActivationTornade, 1f, 3);
                        break;
                }
            }
        }

        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            // Dish produced - same as recipe match but with higher priority
            AudioManager.Instance.PlaySFX(_sfxMatchRecipe, 1f, 4);
        }

        private void OnFireWarning(GameEvents.FireWarningEvent evt)
        {
            switch (evt.WarningLevel)
            {
                case 1:
                    // Low fire warning
                    AudioManager.Instance.PlaySFX(_sfxFireLow, 1f, 2);
                    break;
                case 2:
                    // Critical fire warning
                    AudioManager.Instance.PlaySFX(_sfxFireOut, 1f, 4);
                    break;
            }
        }

        private void OnCaurisChanged(GameEvents.CaurisChangedEvent evt)
        {
            if (evt.Delta > 0)
            {
                // Gained cauris - play coin sound
                AudioManager.Instance.PlaySFX(_sfxCaurisCoins, 1f, 2);
            }
        }

        private void OnStageStarsCalculated(GameEvents.StageStarsCalculatedEvent evt)
        {
            if (evt.Stars > 0)
            {
                // Star earned
                AudioManager.Instance.PlaySFX(_sfxStarWon, 1f, 3);
            }
        }

        private void OnStageStarted(GameEvents.StageStartedEvent evt)
        {
            // Start appropriate ambiance
            switch (evt.StageType)
            {
                case "Market":
                    PlayAmbiance(_sfxMarketAmbiance);
                    break;
                case "Kitchen":
                    PlayAmbiance(_sfxKitchenAmbiance);
                    break;
                default:
                    StopAmbiance();
                    break;
            }
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt)
        {
            // Stop ambiance when stage ends
            StopAmbiance();
        }

        private void OnDeadlockShuffle(GameEvents.DeadlockShuffleEvent evt)
        {
            // Play swap sound for shuffle effect
            AudioManager.Instance.PlaySFX(_sfxSwap, 0.7f, 2);
        }

        private void PlayAmbiance(AudioClip clip)
        {
            if (clip == null) return;

            if (_ambianceSource.clip != clip || !_ambianceSource.isPlaying)
            {
                _ambianceSource.clip = clip;
                _ambianceSource.Play();
                _isAmbiancePlaying = true;
            }
        }

        private void StopAmbiance()
        {
            if (_isAmbiancePlaying)
            {
                _ambianceSource.Stop();
                _isAmbiancePlaying = false;
            }
        }

        private void OnSpecialTileCreated(GameEvents.SpecialTileCreatedEvent evt)
        {
            // Play creation chime with pitch variation per type
            float pitch = evt.SpecialType switch
            {
                "Elan" => 1.0f,
                "Explosion" => 1.1f,
                "Tornade" => 1.2f,
                _ => 1.0f
            };
            AudioManager.Instance.PlaySFX(_sfxSpecialCreated, 0.8f, 2, pitch);
        }
    }
}
