using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// Color palette for the "Wax Moderne" art direction.
    /// Contains all primary, background, text, and accent colors from the GDD.
    /// </summary>
    [CreateAssetMenu(fileName = "ColorPalette", menuName = "MamieCuisine/Color Palette")]
    public class SO_ColorPalette : ScriptableObject
    {
        [Header("Primary Wax Colors")]
        [SerializeField] private Color _waxOrange = new Color(0.902f, 0.494f, 0.133f);
        [SerializeField] private Color _waxRed = new Color(0.906f, 0.298f, 0.235f);
        [SerializeField] private Color _waxYellow = new Color(0.945f, 0.769f, 0.059f);
        [SerializeField] private Color _waxGreen = new Color(0.153f, 0.682f, 0.376f);
        [SerializeField] private Color _waxBlue = new Color(0.204f, 0.596f, 0.859f);
        [SerializeField] private Color _waxPurple = new Color(0.608f, 0.349f, 0.714f);
        [SerializeField] private Color _waxBrown = new Color(0.545f, 0.271f, 0.075f);
        [SerializeField] private Color _waxCream = new Color(0.961f, 0.961f, 0.863f);

        [Header("Background Colors")]
        [SerializeField] private Color _backgroundWarm = new Color(1f, 0.973f, 0.906f);
        [SerializeField] private Color _backgroundCool = new Color(0.941f, 0.957f, 0.973f);

        [Header("Text Colors")]
        [SerializeField] private Color _textDark = new Color(0.173f, 0.243f, 0.314f);
        [SerializeField] private Color _textLight = new Color(0.925f, 0.941f, 0.945f);

        [Header("Accent")]
        [SerializeField] private Color _accentGold = new Color(0.953f, 0.612f, 0.071f);

        public Color WaxOrange => _waxOrange;
        public Color WaxRed => _waxRed;
        public Color WaxYellow => _waxYellow;
        public Color WaxGreen => _waxGreen;
        public Color WaxBlue => _waxBlue;
        public Color WaxPurple => _waxPurple;
        public Color WaxBrown => _waxBrown;
        public Color WaxCream => _waxCream;
        public Color BackgroundWarm => _backgroundWarm;
        public Color BackgroundCool => _backgroundCool;
        public Color TextDark => _textDark;
        public Color TextLight => _textLight;
        public Color AccentGold => _accentGold;

        /// <summary>
        /// Returns the palette color mapped to an ingredient or tile name.
        /// </summary>
        public Color GetIngredientColor(string ingredientName)
        {
            return ingredientName switch
            {
                "Tomate" => _waxRed,
                "Oignon" => _waxPurple,
                "Ail" => _waxCream,
                "Poisson" => _waxBlue,
                "Viande" => _waxBrown,
                "BananePlantain" => _waxYellow,
                "Attieke" => _waxOrange,
                "Charbon" => new Color(0.396f, 0.263f, 0.129f),
                "Maggi" => new Color(1f, 0.843f, 0f),
                "Piment" => new Color(1f, 0.271f, 0f),
                "Eau" => new Color(0.529f, 0.808f, 0.922f),
                "Ustensile" => new Color(0.753f, 0.753f, 0.753f),
                "Elan" => new Color(0f, 0.808f, 0.820f),
                "Tornade" => new Color(0.541f, 0.169f, 0.886f),
                "Explosion" => new Color(1f, 0.388f, 0.278f),
                _ => Color.white
            };
        }
    }
}
