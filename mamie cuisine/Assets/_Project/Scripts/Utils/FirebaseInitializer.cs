using UnityEngine;
using Firebase;
using Firebase.Extensions;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Initialise Firebase au démarrage de l'app.
    /// À attacher sur un GameObject dans la scène Boot/Startup.
    /// </summary>
    public class FirebaseInitializer : MonoBehaviour
    {
        private void Start()
        {
            Debug.Log("[Firebase] Vérification des dépendances...");

            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                var status = task.Result;
                if (status == DependencyStatus.Available)
                {
                    Debug.Log("✅ [Firebase] Initialisé avec succès !");
                    Debug.Log($"[Firebase] Project: {FirebaseApp.DefaultInstance.Name}");
                }
                else
                {
                    Debug.LogError($"❌ [Firebase] Erreur dépendances: {status}");
                }
            });
        }
    }
}
