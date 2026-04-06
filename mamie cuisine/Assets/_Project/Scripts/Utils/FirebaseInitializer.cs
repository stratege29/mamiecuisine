using System;
using UnityEngine;
using Firebase;
using Firebase.Extensions;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Initialise Firebase au démarrage de l'app.
    /// À attacher sur un GameObject dans la scène Boot/Startup.
    /// Other systems can register via OnFirebaseReady to be notified
    /// once Firebase is initialized (e.g. PushNotificationManager).
    /// </summary>
    public class FirebaseInitializer : MonoBehaviour
    {
        public static bool IsReady { get; private set; }

        /// <summary>
        /// Subscribe to be notified when Firebase is ready.
        /// If already ready, the callback fires immediately.
        /// </summary>
        public static event Action OnFirebaseReady;

        private void Start()
        {
            Debug.Log("[Firebase] Vérification des dépendances...");

            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                var status = task.Result;
                if (status == DependencyStatus.Available)
                {
                    IsReady = true;
                    Debug.Log("[Firebase] Initialisé avec succès !");
                    Debug.Log($"[Firebase] Project: {FirebaseApp.DefaultInstance.Name}");

                    OnFirebaseReady?.Invoke();
                }
                else
                {
                    Debug.LogError($"[Firebase] Erreur dépendances: {status}");
                }
            });
        }
    }
}
