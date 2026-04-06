using UnityEngine;

namespace MamieCuisine.Social
{
    /// <summary>
    /// Handles sharing to WhatsApp and Facebook.
    /// Uses Application.OpenURL for native share intents.
    /// </summary>
    public static class SharingManager
    {
        private const string APP_LINK = "https://play.google.com/store/apps/details?id=com.mamiecuisine.game";
        private const string APP_NAME = "Mamie Cuisine";
        private const string SHARE_BASE_URL = "https://api.mamiecuisine.com/share";

        /// <summary>
        /// Share a friend invitation via WhatsApp with friend code.
        /// </summary>
        public static void ShareInvitationWhatsApp(string friendCode)
        {
            string ogLink = $"{SHARE_BASE_URL}/invite?code={friendCode}";
            string message = $"Rejoins-moi sur {APP_NAME} ! \U0001F469\u200D\U0001F373\n" +
                             $"Utilise mon code ami : {friendCode}\n" +
                             $"{ogLink}";
            OpenWhatsApp(message);
        }

        /// <summary>
        /// Share a completed dish victory via WhatsApp.
        /// </summary>
        public static void ShareVictoryWhatsApp(string dishName, int score, int stars)
        {
            string starEmojis = new string('\u2B50', stars);
            string encodedDish = UnityEngine.Networking.UnityWebRequest.EscapeURL(dishName);
            string ogLink = $"{SHARE_BASE_URL}/victory?dish={encodedDish}&score={score}&stars={stars}";
            string message = $"Je viens de preparer un(e) {dishName} dans {APP_NAME} ! {starEmojis}\n" +
                             $"Score : {score} points\n" +
                             $"Tu peux faire mieux ? {ogLink}";
            OpenWhatsApp(message);
        }

        /// <summary>
        /// Share a friend invitation via Facebook.
        /// </summary>
        public static void ShareInvitationFacebook()
        {
            string url = $"https://www.facebook.com/sharer/sharer.php?u={UnityEngine.Networking.UnityWebRequest.EscapeURL(APP_LINK)}";
            Application.OpenURL(url);
        }

        /// <summary>
        /// Generic share using the native share sheet (Android/iOS).
        /// Falls back to WhatsApp if native sharing is not available.
        /// </summary>
        public static void ShareText(string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            ShareAndroid(text);
#elif UNITY_IOS && !UNITY_EDITOR
            ShareiOS(text);
#else
            OpenWhatsApp(text);
#endif
        }

        private static void OpenWhatsApp(string message)
        {
            string encoded = UnityEngine.Networking.UnityWebRequest.EscapeURL(message);
            Application.OpenURL($"https://wa.me/?text={encoded}");
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void ShareAndroid(string text)
        {
            using (var intentClass = new AndroidJavaClass("android.content.Intent"))
            using (var intent = new AndroidJavaObject("android.content.Intent"))
            {
                intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
                intent.Call<AndroidJavaObject>("setType", "text/plain");
                intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text);

                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Partager via"))
                {
                    activity.Call("startActivity", chooser);
                }
            }
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        private static void ShareiOS(string text)
        {
            // Fallback to WhatsApp on iOS — native share requires a native plugin
            OpenWhatsApp(text);
        }
#endif
    }
}
