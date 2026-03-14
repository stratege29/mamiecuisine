using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Subscribes to power-up events and plays VFX for each activation.
    /// Attach to a persistent GameObject in the gameplay scene.
    /// Uses VFXPoolManager for Elan/Explosion/Tornade (pooled particle systems).
    /// Custom power-up VFX still use Instantiate/Destroy (unique prefabs per power-up).
    /// </summary>
    public class PowerUpVFXController : MonoBehaviour
    {
        [Header("Custom Power-Up VFX Prefabs")]
        [SerializeField] private GameObject _poussePousseVFX;
        [SerializeField] private GameObject _allumeFeuVFX;
        [SerializeField] private GameObject _sablierVFX;
        [SerializeField] private GameObject _panierDAvanceVFX;
        [SerializeField] private GameObject _melangeurVFX;
        [SerializeField] private GameObject _oeilDeMamieVFX;
        [SerializeField] private GameObject _pilonVFX;
        [SerializeField] private GameObject _mainDeMamieVFX;
        [SerializeField] private GameObject _derniereChanceVFX;
        [SerializeField] private GameObject _adjovanVFX;
        [SerializeField] private GameObject _kankankanVFX;
        [SerializeField] private GameObject _selDuVillageVFX;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Subscribe<GameEvents.LegendaryActivatedEvent>(OnLegendaryActivated);
            GameEvents.Subscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Unsubscribe<GameEvents.LegendaryActivatedEvent>(OnLegendaryActivated);
            GameEvents.Unsubscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            // Elan, Explosion, Tornade are handled by their dedicated VFX controllers
            // via VFXPoolManager. Skip them here.
            if (evt.PowerUpType is "Elan" or "Explosion" or "Tornade")
                return;

            GameObject prefab = evt.PowerUpType switch
            {
                "PoussePousse" => _poussePousseVFX,
                "AllumeFeu" => _allumeFeuVFX,
                "Sablier" => _sablierVFX,
                "PanierDAvance" => _panierDAvanceVFX,
                "Melangeur" => _melangeurVFX,
                "OeilDeMamie" => _oeilDeMamieVFX,
                "Pilon" => _pilonVFX,
                "MainDeMamie" => _mainDeMamieVFX,
                _ => null
            };

            if (prefab != null)
            {
                var worldPos = GridPositionToWorld(evt.Position);
                var instance = Instantiate(prefab, worldPos, Quaternion.identity);
                Destroy(instance, 2f);
            }
        }

        private void OnLegendaryActivated(GameEvents.LegendaryActivatedEvent evt)
        {
            GameObject prefab = evt.LegendaryType switch
            {
                "Adjovan" => _adjovanVFX,
                "Kankankan" => _kankankanVFX,
                "SelDuVillage" => _selDuVillageVFX,
                _ => null
            };

            if (prefab != null)
            {
                var instance = Instantiate(prefab, Vector3.zero, Quaternion.identity);
                float duration = evt.Duration > 0 ? evt.Duration : 2f;
                Destroy(instance, duration);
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
