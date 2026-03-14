using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    public class LiquidFillUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpriteRenderer _liquidSprite;
        [SerializeField] private SpriteMask _containerMask;
        [SerializeField] private Transform _liquidTransform;

        [Header("Settings")]
        [SerializeField] private float _minY = -2f;
        [SerializeField] private float _maxY = 2f;
        [SerializeField] private float _lerpSpeed = 5f;
        [SerializeField] private Color _liquidColor = Color.red;

        [Header("Overflow")]
        [SerializeField] private ParticleSystem _overflowParticles;

        private float _targetFill;
        private float _currentFill;
        private bool _isActive;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.LiquidLevelChangedEvent>(OnLiquidLevelChanged);
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.LiquidLevelChangedEvent>(OnLiquidLevelChanged);
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
        }

        private void OnStageStarted(GameEvents.StageStartedEvent evt)
        {
            if (evt.StageType != "Beverage") return;
            _isActive = true;
            _targetFill = 0f;
            _currentFill = 0f;
            UpdateVisual();
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt)
        {
            if (evt.StageType != "Beverage") return;
            _isActive = false;
        }

        private void Update()
        {
            if (!_isActive) return;
            _currentFill = Mathf.Lerp(_currentFill, _targetFill, Time.deltaTime * _lerpSpeed);
            UpdateVisual();
        }

        private void OnLiquidLevelChanged(GameEvents.LiquidLevelChangedEvent evt)
        {
            _targetFill = evt.CurrentLevel;
            if (evt.CurrentLevel >= 1.0f && _overflowParticles != null)
                _overflowParticles.Play();
        }

        private void UpdateVisual()
        {
            if (_liquidTransform != null)
            {
                var pos = _liquidTransform.localPosition;
                pos.y = Mathf.Lerp(_minY, _maxY, _currentFill);
                _liquidTransform.localPosition = pos;
            }
            if (_liquidSprite != null)
                _liquidSprite.color = _liquidColor;
        }

        public void SetLiquidColor(Color color)
        {
            _liquidColor = color;
            if (_liquidSprite != null)
                _liquidSprite.color = color;
        }
    }
}
