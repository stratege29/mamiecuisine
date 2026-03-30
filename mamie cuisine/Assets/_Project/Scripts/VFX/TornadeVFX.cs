using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Subscribes to PowerUpActivatedEvent and plays the Tornade VFX when
    /// PowerUpType == "Tornade" (full-color clear).
    ///
    /// Visual-only spiral animation: each affected tile position has a temporary
    /// sprite GameObject instantiated at its world position. DOTween moves each
    /// sprite toward the center (activation position) over VFX_TORNADE_DURATION,
    /// then the sprite is destroyed. The actual tile data is NOT modified here.
    ///
    /// Inspector wiring:
    ///   _tornadeTileSpritePrefab  A simple SpriteRenderer GO used as the
    ///                             moving sprite (assign a neutral or colored quad).
    ///
    /// Attach to a persistent gameplay GameObject in the kitchen scene.
    /// </summary>
    public class TornadeVFX : MonoBehaviour
    {
        [Header("Tornade Visual")]
        [Tooltip("Prefab used as the moving tile visual that spirals toward the center.")]
        [SerializeField] private GameObject _tornadeTileSpritePrefab;

        [Tooltip("Duration override. 0 = use GameConstants.VFX_TORNADE_DURATION.")]
        [SerializeField] private float _animDuration = 0f;

        private float AnimDuration =>
            _animDuration > 0f ? _animDuration : GameConstants.VFX_TORNADE_DURATION;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            if (evt.PowerUpType != GameConstants.TORNADE_COLOR_CLEAR)
                return;

            var centerWorld = GridPositionToWorld(evt.Position);

            // Play the main particle burst at the activation origin.
            VFXPoolManager.Instance.Play(VFXType.Tornade, centerWorld);

            // Animate affected tile sprites toward the center.
            if (_tornadeTileSpritePrefab == null || evt.AffectedPositions == null)
                return;

            for (int i = 0; i < evt.AffectedPositions.Length; i++)
            {
                var tileWorld = GridPositionToWorld(evt.AffectedPositions[i]);
                if (tileWorld == centerWorld)
                    continue;

                SpawnAndAnimateTileSprite(tileWorld, centerWorld, i);
            }
        }

        private void SpawnAndAnimateTileSprite(Vector3 startPos, Vector3 endPos, int index)
        {
            var instance = Instantiate(_tornadeTileSpritePrefab, startPos, Quaternion.identity);

            // Stagger start times slightly so tiles do not all arrive simultaneously.
            float delay = index * 0.02f;

            // Move toward center with an ease that matches a spiral-convergence feel.
            instance.transform
                .DOMove(endPos, AnimDuration)
                .SetEase(Ease.InCubic)
                .SetDelay(delay)
                .OnComplete(() =>
                {
                    if (instance != null)
                        Destroy(instance);
                });

            // Two full counter-clockwise rotations as the tile converges — the spiral effect.
            instance.transform
                .DORotate(new Vector3(0f, 0f, -720f), AnimDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.InCubic)
                .SetDelay(delay);

            // Shrink the sprite as it converges.
            instance.transform
                .DOScale(Vector3.zero, AnimDuration * 0.8f)
                .SetEase(Ease.InQuad)
                .SetDelay(delay);
        }

        private static Vector3 GridPositionToWorld(Vector2Int gridPos)
        {
            return new Vector3(gridPos.x * 0.85f, gridPos.y * 0.85f, 0f);
        }
    }
}
