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
                // Sprint 13 + new ingredients
                "Poulet" => new Color(0.961f, 0.871f, 0.702f),
                "Aubergine" => new Color(0.467f, 0.188f, 0.561f),
                "Piment" => new Color(1f, 0.271f, 0f),
                "Igname" => new Color(0.871f, 0.722f, 0.529f),
                "Riz" => new Color(0.980f, 0.980f, 0.941f),
                "GrainePalme" => new Color(0.863f, 0.439f, 0.094f),
                "Gombo" => new Color(0.361f, 0.643f, 0.243f),
                "Thon" => new Color(0.431f, 0.553f, 0.671f),
                "Placali" => new Color(0.949f, 0.929f, 0.851f),
                "FarineMais" => new Color(0.976f, 0.906f, 0.620f),
                "Sucre" => new Color(0.996f, 0.996f, 0.996f),
                "FarineMil" => new Color(0.871f, 0.784f, 0.620f),
                "PoissonFume" => new Color(0.451f, 0.349f, 0.247f),
                "Crabe" => new Color(0.902f, 0.369f, 0.282f),
                "Arachide" => new Color(0.757f, 0.604f, 0.420f),
                "Manioc" => new Color(0.824f, 0.706f, 0.549f),
                "FeuilleDah" => new Color(0.243f, 0.471f, 0.196f),
                "Djoumble" => new Color(0.467f, 0.557f, 0.322f),
                "Akpi" => new Color(0.796f, 0.690f, 0.502f),
                "Escargots" => new Color(0.514f, 0.443f, 0.365f),
                "Lait" => new Color(0.969f, 0.969f, 0.949f),
                "FeuillePatate" => new Color(0.306f, 0.616f, 0.286f),
                "PommeDeTerre" => new Color(0.847f, 0.745f, 0.455f),
                "FeuilleKplala" => new Color(0.220f, 0.502f, 0.220f),
                "Chou" => new Color(0.596f, 0.784f, 0.478f),
                "Carotte" => new Color(0.933f, 0.565f, 0.169f),
                // Fillers
                "Charbon" => new Color(0.396f, 0.263f, 0.129f),
                "Maggi" => new Color(1f, 0.843f, 0f),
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
