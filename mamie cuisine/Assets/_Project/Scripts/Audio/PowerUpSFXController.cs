using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Audio
{
    /// <summary>
    /// Subscribes to power-up events and plays SFX for each activation.
    /// Attach to a persistent GameObject in the gameplay scene.
    /// Audio clips assigned via Inspector or loaded from Resources/Audio/SFX/PowerUps/.
    /// </summary>
    public class PowerUpSFXController : MonoBehaviour
    {
        [Header("Activation SFX")]
        [SerializeField] private AudioClip _poussePousseClip;
        [SerializeField] private AudioClip _allumeFeuClip;
        [SerializeField] private AudioClip _sablierClip;
        [SerializeField] private AudioClip _panierDAvanceClip;
        [SerializeField] private AudioClip _melangeurClip;
        [SerializeField] private AudioClip _oeilDeMamieClip;
        [SerializeField] private AudioClip _pilonClip;
        [SerializeField] private AudioClip _mainDeMamieClip;
        [SerializeField] private AudioClip _derniereChanceClip;

        [Header("Legendary SFX")]
        [SerializeField] private AudioClip _adjovanClip;
        [SerializeField] private AudioClip _kankankanClip;
        [SerializeField] private AudioClip _selDuVillageClip;

        [Header("Failure SFX")]
        [SerializeField] private AudioClip _activationFailedClip;

        [Header("Settings")]
        [SerializeField] [Range(0f, 1f)] private float _volume = 0.8f;

        private AudioSource _audioSource;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
                _audioSource = gameObject.AddComponent<AudioSource>();

            _audioSource.playOnAwake = false;
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Subscribe<GameEvents.LegendaryActivatedEvent>(OnLegendaryActivated);
            GameEvents.Subscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
            GameEvents.Subscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Unsubscribe<GameEvents.LegendaryActivatedEvent>(OnLegendaryActivated);
            GameEvents.Unsubscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
            GameEvents.Unsubscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            AudioClip clip = evt.PowerUpType switch
            {
                "PoussePousse" => _poussePousseClip,
                "AllumeFeu" => _allumeFeuClip,
                "Sablier" => _sablierClip,
                "PanierDAvance" => _panierDAvanceClip,
                "Melangeur" => _melangeurClip,
                "OeilDeMamie" => _oeilDeMamieClip,
                "Pilon" => _pilonClip,
                "MainDeMamie" => _mainDeMamieClip,
                _ => null
            };

            PlayClip(clip);
        }

        private void OnLegendaryActivated(GameEvents.LegendaryActivatedEvent evt)
        {
            AudioClip clip = evt.LegendaryType switch
            {
                "Adjovan" => _adjovanClip,
                "Kankankan" => _kankankanClip,
                "SelDuVillage" => _selDuVillageClip,
                _ => null
            };

            PlayClip(clip);
        }

        private void OnDerniereChanceUsed(GameEvents.DerniereChanceUsedEvent evt)
        {
            PlayClip(_derniereChanceClip);
        }

        private void OnActivationFailed(GameEvents.PowerUpActivationFailedEvent evt)
        {
            PlayClip(_activationFailedClip);
        }

        private void PlayClip(AudioClip clip)
        {
            if (clip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(clip, _volume);
            }
        }
    }
}
