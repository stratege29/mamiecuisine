using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Shows a one-time tutorial overlay the first time a player uses each power-up type.
    /// Uses PlayerPrefs to track which tutorials have been shown.
    /// Subscribes to PowerUpActivatedEvent and LegendaryActivatedEvent.
    ///
    /// Setup: Attach to a Canvas GameObject with overlay panel, title text, description text,
    /// and a "Got it!" dismiss button.
    /// </summary>
    public class PowerUpFirstUseTutorial : MonoBehaviour
    {
        [SerializeField] private GameObject _overlayPanel;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _descriptionText;
        [SerializeField] private Button _dismissButton;

        private const string PREF_PREFIX = "PowerUpTutorialSeen_";

        private void Awake()
        {
            if (_dismissButton != null)
                _dismissButton.onClick.AddListener(Dismiss);

            if (_overlayPanel != null)
                _overlayPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_dismissButton != null)
                _dismissButton.onClick.RemoveListener(Dismiss);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Subscribe<GameEvents.LegendaryActivatedEvent>(OnLegendaryActivated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Unsubscribe<GameEvents.LegendaryActivatedEvent>(OnLegendaryActivated);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            TryShowTutorial(evt.PowerUpType, GetPowerUpDescription(evt.PowerUpType));
        }

        private void OnLegendaryActivated(GameEvents.LegendaryActivatedEvent evt)
        {
            TryShowTutorial(evt.LegendaryType, GetLegendaryDescription(evt.LegendaryType));
        }

        private void TryShowTutorial(string key, string description)
        {
            if (string.IsNullOrEmpty(key)) return;

            string prefKey = PREF_PREFIX + key;
            if (PlayerPrefs.GetInt(prefKey, 0) == 1) return;

            // Mark as seen
            PlayerPrefs.SetInt(prefKey, 1);
            PlayerPrefs.Save();

            Show(key, description);
        }

        private void Show(string title, string description)
        {
            if (_titleText != null)
                _titleText.text = title;

            if (_descriptionText != null)
                _descriptionText.text = description;

            if (_overlayPanel != null)
                _overlayPanel.SetActive(true);

            // Pause game during tutorial
            Time.timeScale = 0f;
        }

        private void Dismiss()
        {
            if (_overlayPanel != null)
                _overlayPanel.SetActive(false);

            Time.timeScale = 1f;
        }

        private static string GetPowerUpDescription(string powerUpType)
        {
            return powerUpType switch
            {
                "PoussePousse" => "Ajoute 5 secondes a ton budget au marche !",
                "AllumeFeu" => "Le feu demarre dans la zone verte. Cuisiner sera plus facile !",
                "Melangeur" => "Melange toutes les tuiles de la grille. Utile quand tu es bloque !",
                "OeilDeMamie" => "Montre le meilleur coup disponible. Utilise-le quand tu hesites !",
                "PanierDAvance" => "Tu commences le marche avec des ingredients deja collectes !",
                "Pilon" => "Tape sur une tuile pour la detruire ! Choisis bien.",
                "MainDeMamie" => "Echange librement 2 tuiles de ton choix !",
                "Sablier" => "Le feu recoit un boost de +15 au debut de la cuisine !",
                "DerniereChance" => "Si le feu s'eteint, tu as une chance de continuer !",
                _ => "Un pouvoir special pour t'aider !"
            };
        }

        private static string GetLegendaryDescription(string legendaryType)
        {
            return legendaryType switch
            {
                "Adjovan" => "Ingredient joker ! Il remplace n'importe quel ingredient dans une recette.",
                "Kankankan" => "Le feu est bloque au maximum pendant 20 secondes et les plats comptent triple !",
                "SelDuVillage" => "Chaque plat produit compte double pendant 15 secondes !",
                _ => "Un ingredient legendaire avec un pouvoir unique !"
            };
        }
    }
}
