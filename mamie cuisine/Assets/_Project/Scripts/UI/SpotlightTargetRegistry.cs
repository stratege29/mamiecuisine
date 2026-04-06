using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Registry that maps string IDs to RectTransforms for the tutorial spotlight system.
    /// Attach <see cref="SpotlightTarget"/> to any UI element that should be targetable,
    /// and it will self-register/unregister here.
    /// </summary>
    public static class SpotlightTargetRegistry
    {
        private static readonly Dictionary<string, RectTransform> _targets = new();

        /// <summary>
        /// Optional fallback resolver. Called by <see cref="Get"/> when no static target
        /// matches the ID. Used for dynamic targets like fillers on the kitchen grid.
        /// </summary>
        public static System.Func<string, RectTransform> DynamicResolver;

        public static void Register(string id, RectTransform rect)
        {
            if (string.IsNullOrEmpty(id) || rect == null) return;
            _targets[id] = rect;
        }

        public static void Unregister(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            _targets.Remove(id);
        }

        public static RectTransform Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_targets.TryGetValue(id, out var rect) && rect != null)
                return rect;

            // Fallback to dynamic resolver (e.g. filler tiles on the kitchen grid)
            if (DynamicResolver != null)
                return DynamicResolver(id);

            return null;
        }

        public static void Clear()
        {
            _targets.Clear();
            DynamicResolver = null;
        }
    }

    /// <summary>
    /// Attach to any UI GameObject to register it as a spotlight target.
    /// Set <see cref="targetId"/> in the Inspector to match the TutorialStep.targetId.
    /// </summary>
    public class SpotlightTarget : MonoBehaviour
    {
        [Tooltip("Unique ID used by TutorialStep.targetId to reference this element.")]
        public string targetId;

        private void OnEnable()
        {
            var rect = GetComponent<RectTransform>();
            if (rect != null)
                SpotlightTargetRegistry.Register(targetId, rect);
        }

        private void OnDisable()
        {
            SpotlightTargetRegistry.Unregister(targetId);
        }
    }
}
