using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace MamieCuisine.Network
{
    /// <summary>
    /// Singleton NetworkManager for HTTP communication with backend API
    /// Handles GET, POST, PUT requests with retry logic and error handling
    /// </summary>
    public class NetworkManager : MonoBehaviour
    {
        private static NetworkManager _instance;
        public static NetworkManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("NetworkManager");
                    _instance = go.AddComponent<NetworkManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        [Header("Configuration")]
        [SerializeField] private string baseUrl = "http://localhost:3000/api/v1";
        [SerializeField] private int maxRetries = 3;
        [SerializeField] private float retryDelay = 1f;
        [SerializeField] private float requestTimeout = 10f;

        private string _authToken;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Set the JWT authentication token for subsequent requests
        /// </summary>
        public void SetAuthToken(string token)
        {
            _authToken = token;
            Debug.Log("[NetworkManager] Auth token set");
        }

        /// <summary>
        /// Clear the authentication token
        /// </summary>
        public void ClearAuthToken()
        {
            _authToken = null;
            Debug.Log("[NetworkManager] Auth token cleared");
        }

        /// <summary>
        /// GET request
        /// </summary>
        public void Get(string endpoint, Action<bool, string> callback, bool useAuth = false)
        {
            StartCoroutine(SendRequest("GET", endpoint, null, callback, useAuth));
        }

        /// <summary>
        /// POST request
        /// </summary>
        public void Post(string endpoint, object data, Action<bool, string> callback, bool useAuth = false)
        {
            StartCoroutine(SendRequest("POST", endpoint, data, callback, useAuth));
        }

        /// <summary>
        /// PUT request
        /// </summary>
        public void Put(string endpoint, object data, Action<bool, string> callback, bool useAuth = false)
        {
            StartCoroutine(SendRequest("PUT", endpoint, data, callback, useAuth));
        }

        /// <summary>
        /// PATCH request
        /// </summary>
        public void Patch(string endpoint, object data, Action<bool, string> callback, bool useAuth = false)
        {
            StartCoroutine(SendRequest("PATCH", endpoint, data, callback, useAuth));
        }

        /// <summary>
        /// Core request method with retry logic
        /// </summary>
        private IEnumerator SendRequest(string method, string endpoint, object data, Action<bool, string> callback, bool useAuth, int retryCount = 0)
        {
            string url = $"{baseUrl}{endpoint}";
            Debug.Log($"[NetworkManager] {method} {url} (Attempt {retryCount + 1}/{maxRetries + 1})");

            UnityWebRequest request;

            // Create request based on method
            if (method == "GET")
            {
                request = UnityWebRequest.Get(url);
            }
            else
            {
                string json = data != null ? JsonUtility.ToJson(data) : "{}";
                byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

                request = new UnityWebRequest(url, method);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
            }

            // Set headers
            request.SetRequestHeader("Content-Type", "application/json");

            // Add auth token if required
            if (useAuth && !string.IsNullOrEmpty(_authToken))
            {
                request.SetRequestHeader("Authorization", $"Bearer {_authToken}");
            }

            request.timeout = (int)requestTimeout;

            // Send request
            yield return request.SendWebRequest();

            // Handle response
            if (request.result == UnityWebRequest.Result.Success)
            {
                // Guard: reject non-JSON responses (e.g. HTML from a frontend or 404 page)
                string contentType = request.GetResponseHeader("Content-Type") ?? "";
                string body = request.downloadHandler.text;
                if (!contentType.Contains("application/json") && body.TrimStart().StartsWith("<"))
                {
                    Debug.LogWarning($"[NetworkManager] {method} {endpoint} returned HTML instead of JSON (Content-Type: {contentType}). Backend may be unreachable.");
                    callback?.Invoke(false, "Server returned HTML, not JSON. Is the backend running?");
                }
                else
                {
                    Debug.Log($"[NetworkManager] {method} {endpoint} Success: {request.responseCode}");
                    callback?.Invoke(true, body);
                }
            }
            else
            {
                Debug.LogWarning($"[NetworkManager] {method} {endpoint} Error: {request.error} (Code: {request.responseCode})");

                // Retry logic for network errors
                if (retryCount < maxRetries && IsRetryableError(request.result))
                {
                    Debug.Log($"[NetworkManager] Retrying in {retryDelay}s...");
                    yield return new WaitForSeconds(retryDelay);
                    yield return SendRequest(method, endpoint, data, callback, useAuth, retryCount + 1);
                }
                else
                {
                    string errorMessage = $"Error: {request.error}\nCode: {request.responseCode}";
                    if (!string.IsNullOrEmpty(request.downloadHandler?.text))
                    {
                        errorMessage += $"\nResponse: {request.downloadHandler.text}";
                    }
                    callback?.Invoke(false, errorMessage);
                }
            }

            request.Dispose();
        }

        /// <summary>
        /// Determine if an error is retryable (network issues, timeouts)
        /// </summary>
        private bool IsRetryableError(UnityWebRequest.Result result)
        {
            return result == UnityWebRequest.Result.ConnectionError ||
                   result == UnityWebRequest.Result.DataProcessingError;
        }

        /// <summary>
        /// Check if the backend is reachable.
        /// Uses a short timeout and no retries to avoid blocking gameplay.
        /// </summary>
        public void HealthCheck(Action<bool> callback)
        {
            StartCoroutine(HealthCheckCoroutine(callback));
        }

        private IEnumerator HealthCheckCoroutine(Action<bool> callback)
        {
            string url = $"{baseUrl}/health";
            var request = UnityWebRequest.Get(url);
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 3; // Short timeout, no retries

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[NetworkManager] Health check OK");
                callback?.Invoke(true);
            }
            else
            {
                Debug.LogWarning($"[NetworkManager] Health check failed (backend offline). Game continues in offline mode.");
                callback?.Invoke(false);
            }

            request.Dispose();
        }

        /// <summary>
        /// Set custom base URL (useful for staging/prod)
        /// </summary>
        public void SetBaseUrl(string url)
        {
            baseUrl = url;
            Debug.Log($"[NetworkManager] Base URL set to: {baseUrl}");
        }
    }
}
