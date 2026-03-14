using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    public class FaucetUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _faucetTransform;
        [SerializeField] private ParticleSystem _pourParticles;
        [SerializeField] private ParticleSystem _freezeParticles;
        [SerializeField] private SpriteRenderer _faucetSprite;

        [Header("Settings")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _frozenColor = new Color(0.5f, 0.8f, 1f);

        private bool _isFrozen;
        private bool _isActive;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.FaucetFrozenEvent>(OnFaucetFrozen);
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.FaucetFrozenEvent>(OnFaucetFrozen);
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
        }

        private void OnStageStarted(GameEvents.StageStartedEvent evt)
        {
            if (evt.StageType != "Beverage") return;
            _isActive = true;
            _isFrozen = false;
            if (_pourParticles != null) _pourParticles.Play();
            if (_faucetSprite != null) _faucetSprite.color = _normalColor;
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt)
        {
            if (evt.StageType != "Beverage") return;
            _isActive = false;
            if (_pourParticles != null) _pourParticles.Stop();
        }

        private void OnFaucetFrozen(GameEvents.FaucetFrozenEvent evt)
        {
            _isFrozen = evt.IsFrozen;
            if (_isFrozen)
            {
                if (_pourParticles != null) _pourParticles.Pause();
                if (_freezeParticles != null) _freezeParticles.Play();
                if (_faucetSprite != null) _faucetSprite.color = _frozenColor;
            }
            else
            {
                if (_pourParticles != null && _isActive) _pourParticles.Play();
                if (_freezeParticles != null) _freezeParticles.Stop();
                if (_faucetSprite != null) _faucetSprite.color = _normalColor;
            }
        }
    }
}
