using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// ScriptableObject containing all sprite references for a composable Mamie face.
    /// Each part is layered in the hierarchy to create the full face expression system.
    /// </summary>
    [CreateAssetMenu(fileName = "FaceParts_New", menuName = "Mamie Cuisine/Data/Mamie Face Parts")]
    public class SO_MamieFaceParts : ScriptableObject
    {
        [Header("Base")]
        [Tooltip("Base face sprite (skin, ears, wrinkles)")]
        public Sprite face;

        [Tooltip("Hair sprite layered on top")]
        public Sprite hair;

        [Header("Eyes")]
        [Tooltip("White of left eye")]
        public Sprite eyeLeft;

        [Tooltip("White of right eye")]
        public Sprite eyeRight;

        [Tooltip("Left pupil (black dot)")]
        public Sprite pupilLeft;

        [Tooltip("Right pupil (black dot)")]
        public Sprite pupilRight;

        [Header("Eyebrows")]
        public Sprite eyebrowLeft;
        public Sprite eyebrowRight;

        [Header("Mouth")]
        public Sprite upperLip;
        public Sprite lowerLip;
    }
}
