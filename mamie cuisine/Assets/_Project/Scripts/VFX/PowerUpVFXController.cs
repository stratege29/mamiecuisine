using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Subscribes to power-up events and plays VFX for each activation.
    /// Uses VFXPoolManager for Elan/Explosion/Tornade (pooled particle systems).
    /// </summary>
    public class PowerUpVFXController : MonoBehaviour
    {
        [Header("Power-Up VFX Prefabs")]
        [SerializeField] private GameObject _eventailDeMamieVFX;
        [SerializeField] private GameObject _oeilDeMamieVFX;
        [SerializeField] private GameObject _charbonArdentVFX;
        [SerializeField] private GameObject _loucheDeMamieVFX;
        [SerializeField] private GameObject _pilonDestructeurVFX;
        [SerializeField] private GameObject _pimentAtomiqueVFX;
        [SerializeField] private GameObject _coupDePouceDeMamieVFX;
        [SerializeField] private GameObject _maggiSecretVFX;
        [SerializeField] private GameObject _canariDeGrandMereVFX;
        [SerializeField] private GameObject _mamieAdjouaVFX;
        [SerializeField] private GameObject _derniereChanceVFX;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Subscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Unsubscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            if (evt.PowerUpType is "Elan" or "Explosion" or "Tornade")
                return;

            GameObject prefab = evt.PowerUpType switch
            {
                "EventailDeMamie" => _eventailDeMamieVFX,
                "OeilDeMamie" => _oeilDeMamieVFX,
                "CharbonArdent" => _charbonArdentVFX,
                "LoucheDeMamie" => _loucheDeMamieVFX,
                "PilonDestructeur" => _pilonDestructeurVFX,
                "PimentAtomique" => _pimentAtomiqueVFX,
                "CoupDePouceDeMamie" => _coupDePouceDeMamieVFX,
                "MaggiSecret" => _maggiSecretVFX,
                "CanariDeGrandMere" => _canariDeGrandMereVFX,
                "MamieAdjoua" => _mamieAdjouaVFX,
                _ => null
            };

            if (prefab != null)
            {
                var worldPos = GridPositionToWorld(evt.Position);
                var instance = Instantiate(prefab, worldPos, Quaternion.identity);
                Destroy(instance, 2f);
            }
        }

        private void OnDerniereChanceUsed(GameEvents.DerniereChanceUsedEvent evt)
        {
            if (_derniereChanceVFX != null)
            {
                var instance = Instantiate(_derniereChanceVFX, Vector3.zero, Quaternion.identity);
                Destroy(instance, 1.5f);
            }
        }

        private static Vector3 GridPositionToWorld(Vector2Int gridPos)
        {
            return new Vector3(gridPos.x * 0.85f, gridPos.y * 0.85f, 0f);
        }
    }
}
