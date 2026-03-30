using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Subscribes to DishProducedEvent and plays a DishComplete celebration VFX
    /// at a configurable screen-space world position (defaults to Vector3.zero).
    ///
    /// Also publishes a gold ScreenFlashEvent for extra visual impact:
    ///   Color : (1, 0.85, 0.2) - warm gold
    ///   Alpha : 0.2 (subtle so the dish celebration remains visible)
    ///   Duration : 0.15 s
    ///
    /// Inspector wiring:
    ///   _celebrationWorldPos  Override the play position if the kitchen dish slot
    ///                         has a known world position (e.g. linked from scene).
    ///                         Leave at (0,0,0) to center on screen.
    ///
    /// Attach to a persistent gameplay GameObject in the kitchen scene.
    /// </summary>
    public class DishCompleteVFX : MonoBehaviour
    {
        [Header("Position")]
        [Tooltip("World position for the celebration VFX. (0,0,0) = screen center.")]
        [SerializeField] private Vector3 _celebrationWorldPos = Vector3.zero;

        // Gold color constant used for the dish-complete flash.
        private static readonly Color GoldFlashColor = new Color(1f, 0.85f, 0.2f, 1f);

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
        }

        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            // Use the position carried by the event when set; fall back to the
            // inspector-configured position so the component works without a publisher change.
            Vector3 vfxPos = evt.WorldPosition != Vector3.zero ? evt.WorldPosition : _celebrationWorldPos;
            VFXPoolManager.Instance.Play(VFXType.DishComplete, vfxPos);

            GameEvents.Publish(new GameEvents.ScreenFlashEvent
            {
                FlashColor = GoldFlashColor,
                Alpha      = 0.2f,
                Duration   = 0.15f
            });
        }
    }
}
