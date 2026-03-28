using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Audio
{
    /// <summary>
    /// Subscribes to power-up events and plays SFX for each activation.
    /// </summary>
    public class PowerUpSFXController : MonoBehaviour
    {
        [Header("Activation SFX")]
        [SerializeField] private AudioClip _eventailDeMamieClip;
        [SerializeField] private AudioClip _oeilDeMamieClip;
        [SerializeField] private AudioClip _charbonArdentClip;
        [SerializeField] private AudioClip _loucheDeMamieClip;
        [SerializeField] private AudioClip _pilonDestructeurClip;
        [SerializeField] private AudioClip _pimentAtomiqueClip;
        [SerializeField] private AudioClip _coupDePouceDeMamieClip;
        [SerializeField] private AudioClip _maggiSecretClip;
        [SerializeField] private AudioClip _canariDeGrandMereClip;
        [SerializeField] private AudioClip _mamieAdjouaClip;
        [SerializeField] private AudioClip _derniereChanceClip;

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
            GameEvents.Subscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
            GameEvents.Subscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Unsubscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
            GameEvents.Unsubscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            AudioClip clip = evt.PowerUpType switch
            {
                "EventailDeMamie" => _eventailDeMamieClip,
                "OeilDeMamie" => _oeilDeMamieClip,
                "CharbonArdent" => _charbonArdentClip,
                "LoucheDeMamie" => _loucheDeMamieClip,
                "PilonDestructeur" => _pilonDestructeurClip,
                "PimentAtomique" => _pimentAtomiqueClip,
                "CoupDePouceDeMamie" => _coupDePouceDeMamieClip,
                "MaggiSecret" => _maggiSecretClip,
                "CanariDeGrandMere" => _canariDeGrandMereClip,
                "MamieAdjoua" => _mamieAdjouaClip,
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
