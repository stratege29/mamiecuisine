using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MamieCuisine.UI
{
    /// <summary>
    /// EXEMPLE : Intégration de MamieLive2DController avec le système de dialogue
    /// À adapter selon votre DialogueManager existant
    /// </summary>
    public class Example_MamieDialogueIntegration : MonoBehaviour
    {
        [Header("Références UI")]
        [SerializeField] private MamieLive2DController _mamieController;
        [SerializeField] private TextMeshProUGUI _dialogueText;
        [SerializeField] private AudioSource _voiceAudioSource;

        [Header("Configuration")]
        [SerializeField] private float _textSpeed = 0.05f;

        private bool _isTyping;
        private string _currentDialogue;

        #region Public API

        /// <summary>
        /// Affiche un dialogue avec émotion et lip-sync
        /// </summary>
        public void ShowDialogue(string text, MamieLive2DController.Emotion emotion = MamieLive2DController.Emotion.Idle, AudioClip voiceClip = null)
        {
            StopAllCoroutines();

            // 1. Définir l'émotion de Mamie
            _mamieController.SetEmotion(emotion);

            // 2. Activer le lip-sync si voix fournie
            if (voiceClip != null)
            {
                _mamieController.SetLipSyncEnabled(true);
                _voiceAudioSource.clip = voiceClip;
                _voiceAudioSource.Play();
            }
            else
            {
                _mamieController.SetLipSyncEnabled(false);
            }

            // 3. Afficher le texte progressivement
            StartCoroutine(TypeText(text));
        }

        /// <summary>
        /// Exemples de dialogues typiques
        /// </summary>
        [ContextMenu("Test - Dialogue Accueil")]
        public void TestDialogueAccueil()
        {
            ShowDialogue(
                "Bienvenue ma petite ! Tu es prête à cuisiner de bons plats aujourd'hui ?",
                MamieLive2DController.Emotion.Happy
            );
        }

        [ContextMenu("Test - Dialogue Encouragement")]
        public void TestDialogueEncouragement()
        {
            ShowDialogue(
                "Très bien ! Continue comme ça, tu feras une grande cuisinière !",
                MamieLive2DController.Emotion.Happy
            );
        }

        [ContextMenu("Test - Dialogue Échec")]
        public void TestDialogueEchec()
        {
            ShowDialogue(
                "Oh là là... Ce n'est pas grave, essaie encore ma fille.",
                MamieLive2DController.Emotion.Sad
            );
        }

        [ContextMenu("Test - Dialogue Conseil")]
        public void TestDialogueConseil()
        {
            ShowDialogue(
                "Hmm... Pour faire un bon Attiéké, il faut 3 ingrédients bien alignés !",
                MamieLive2DController.Emotion.Thinking
            );
        }

        #endregion

        #region Text Animation

        private System.Collections.IEnumerator TypeText(string text)
        {
            _isTyping = true;
            _dialogueText.text = "";

            foreach (char letter in text)
            {
                _dialogueText.text += letter;
                yield return new WaitForSeconds(_textSpeed);
            }

            _isTyping = false;

            // Désactiver le lip-sync quand le texte est fini
            yield return new WaitForSeconds(0.5f);
            _mamieController.SetLipSyncEnabled(false);
        }

        #endregion

        #region Integration avec vos systèmes existants

        // EXEMPLE 1 : Intégration avec MamieDialogueUI.cs existant
        /*
        void Start()
        {
            // Récupérer votre MamieDialogueUI existant
            var dialogueUI = GetComponent<MamieDialogueUI>();

            // Remplacer l'affichage de texte par celui avec Live2D
            dialogueUI.OnDialogueShow += (text) => {
                var emotion = DetermineEmotionFromText(text);
                ShowDialogue(text, emotion);
            };
        }

        private MamieLive2DController.Emotion DetermineEmotionFromText(string text)
        {
            // Détection simple d'émotion par mots-clés
            if (text.Contains("Bravo") || text.Contains("Excellent"))
                return MamieLive2DController.Emotion.Happy;

            if (text.Contains("Dommage") || text.Contains("Oh là là"))
                return MamieLive2DController.Emotion.Sad;

            if (text.Contains("Attention") || text.Contains("Non"))
                return MamieLive2DController.Emotion.Angry;

            return MamieLive2DController.Emotion.Idle;
        }
        */

        // EXEMPLE 2 : Intégration avec un système de quêtes/tutoriel
        /*
        public void OnTutorialStep(int stepIndex)
        {
            switch (stepIndex)
            {
                case 0: // Introduction
                    ShowDialogue(
                        "Bienvenue dans ma cuisine ! Laisse-moi t'apprendre...",
                        MamieLive2DController.Emotion.Happy
                    );
                    break;

                case 1: // Explication match-3
                    ShowDialogue(
                        "Pour cuisiner, aligne 3 ingrédients DIFFÉRENTS !",
                        MamieLive2DController.Emotion.Thinking
                    );
                    _mamieController.PlayReaction("point_finger"); // Animation custom
                    break;

                case 2: // Encouragement
                    ShowDialogue(
                        "Essaie maintenant, je suis sûre que tu vas y arriver !",
                        MamieLive2DController.Emotion.Happy
                    );
                    break;
            }
        }
        */

        // EXEMPLE 3 : Réactions aux événements de gameplay
        /*
        void OnEnable()
        {
            // S'abonner aux événements du jeu
            GameEvents.OnRecipeCompleted += OnRecipeCompleted;
            GameEvents.OnLevelFailed += OnLevelFailed;
            GameEvents.OnComboAchieved += OnComboAchieved;
        }

        void OnDisable()
        {
            GameEvents.OnRecipeCompleted -= OnRecipeCompleted;
            GameEvents.OnLevelFailed -= OnLevelFailed;
            GameEvents.OnComboAchieved -= OnComboAchieved;
        }

        private void OnRecipeCompleted(RecipeType recipe)
        {
            string[] congratsMessages = {
                "Waouh ! Un magnifique Attiéké !",
                "Bravo ma fille, ce Foutou est parfait !",
                "Excellent ! Ce Garba va régaler tout le quartier !"
            };

            ShowDialogue(
                congratsMessages[Random.Range(0, congratsMessages.Length)],
                MamieLive2DController.Emotion.Happy
            );
        }

        private void OnLevelFailed()
        {
            ShowDialogue(
                "Ne t'inquiète pas, même les grandes cuisinières ratent parfois.",
                MamieLive2DController.Emotion.Sad
            );
        }

        private void OnComboAchieved(int comboCount)
        {
            if (comboCount >= 5)
            {
                ShowDialogue(
                    "Incroyable ! Tu as un vrai talent !",
                    MamieLive2DController.Emotion.Surprised
                );
            }
        }
        */

        #endregion
    }
}
