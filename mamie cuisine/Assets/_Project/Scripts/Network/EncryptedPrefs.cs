using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MamieCuisine.Network
{
    /// <summary>
    /// AES-256 encryption wrapper over PlayerPrefs.
    /// Keys are hashed with SHA256 to prevent key name exposure.
    /// Values are AES encrypted and Base64-encoded before storage.
    /// Key is derived from device unique identifier + hardcoded salt via PBKDF2.
    /// </summary>
    public static class EncryptedPrefs
    {
        private const string SALT = "MamieCuisine2025_CoteDIvoire_Sel";
        private const int KEY_SIZE = 32; // AES-256
        private const int IV_SIZE = 16;
        private const int PBKDF2_ITERATIONS = 10000;

        private static byte[] _derivedKey;

        #region Public API

        /// <summary>
        /// Stores an encrypted string value in PlayerPrefs.
        /// </summary>
        /// <param name="key">The key name (will be hashed).</param>
        /// <param name="value">The string value to encrypt and store.</param>
        public static void SetString(string key, string value)
        {
            string hashedKey = HashKey(key);
            string encryptedValue = Encrypt(value);
            PlayerPrefs.SetString(hashedKey, encryptedValue);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Retrieves and decrypts a string value from PlayerPrefs.
        /// </summary>
        /// <param name="key">The key name (will be hashed).</param>
        /// <param name="defaultValue">Default value if key doesn't exist or decryption fails.</param>
        /// <returns>The decrypted string value, or defaultValue on failure.</returns>
        public static string GetString(string key, string defaultValue = "")
        {
            string hashedKey = HashKey(key);
            if (!PlayerPrefs.HasKey(hashedKey))
                return defaultValue;

            string encryptedValue = PlayerPrefs.GetString(hashedKey, "");
            if (string.IsNullOrEmpty(encryptedValue))
                return defaultValue;

            try
            {
                return Decrypt(encryptedValue);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EncryptedPrefs] Failed to decrypt key '{key}': {e.Message}");
                return defaultValue;
            }
        }

        /// <summary>
        /// Stores an encrypted integer value in PlayerPrefs.
        /// </summary>
        /// <param name="key">The key name (will be hashed).</param>
        /// <param name="value">The integer value to encrypt and store.</param>
        public static void SetInt(string key, int value)
        {
            SetString(key, value.ToString());
        }

        /// <summary>
        /// Retrieves and decrypts an integer value from PlayerPrefs.
        /// </summary>
        /// <param name="key">The key name (will be hashed).</param>
        /// <param name="defaultValue">Default value if key doesn't exist or decryption fails.</param>
        /// <returns>The decrypted integer value, or defaultValue on failure.</returns>
        public static int GetInt(string key, int defaultValue = 0)
        {
            string value = GetString(key, null);
            if (value == null)
                return defaultValue;

            if (int.TryParse(value, out int result))
                return result;

            return defaultValue;
        }

        /// <summary>
        /// Deletes an encrypted key from PlayerPrefs.
        /// </summary>
        /// <param name="key">The key name (will be hashed).</param>
        public static void DeleteKey(string key)
        {
            string hashedKey = HashKey(key);
            PlayerPrefs.DeleteKey(hashedKey);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Checks if an encrypted key exists in PlayerPrefs.
        /// </summary>
        /// <param name="key">The key name (will be hashed).</param>
        /// <returns>True if the hashed key exists in PlayerPrefs.</returns>
        public static bool HasKey(string key)
        {
            string hashedKey = HashKey(key);
            return PlayerPrefs.HasKey(hashedKey);
        }

        #endregion

        #region Internal Helpers

        /// <summary>
        /// Hashes a key name with SHA256 to prevent key name exposure in PlayerPrefs.
        /// </summary>
        private static string HashKey(string key)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(key + SALT));
                return "ep_" + BitConverter.ToString(hash).Replace("-", "").Substring(0, 32).ToLowerInvariant();
            }
        }

        /// <summary>
        /// Derives the AES-256 key from the device unique identifier using PBKDF2.
        /// Cached after first derivation.
        /// </summary>
        private static byte[] GetDerivedKey()
        {
            if (_derivedKey != null)
                return _derivedKey;

            string deviceId = SystemInfo.deviceUniqueIdentifier;
            byte[] saltBytes = Encoding.UTF8.GetBytes(SALT);

            using (var pbkdf2 = new Rfc2898DeriveBytes(deviceId, saltBytes, PBKDF2_ITERATIONS, HashAlgorithmName.SHA256))
            {
                _derivedKey = pbkdf2.GetBytes(KEY_SIZE);
            }

            return _derivedKey;
        }

        /// <summary>
        /// Encrypts a plaintext string using AES-256-CBC.
        /// Returns Base64-encoded ciphertext with prepended IV.
        /// </summary>
        private static string Encrypt(string plaintext)
        {
            byte[] key = GetDerivedKey();

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.GenerateIV();

                byte[] iv = aes.IV;
                byte[] plaintextBytes = Encoding.UTF8.GetBytes(plaintext);

                using (var encryptor = aes.CreateEncryptor())
                {
                    byte[] ciphertext = encryptor.TransformFinalBlock(plaintextBytes, 0, plaintextBytes.Length);

                    // Prepend IV to ciphertext
                    byte[] result = new byte[IV_SIZE + ciphertext.Length];
                    Array.Copy(iv, 0, result, 0, IV_SIZE);
                    Array.Copy(ciphertext, 0, result, IV_SIZE, ciphertext.Length);

                    return Convert.ToBase64String(result);
                }
            }
        }

        /// <summary>
        /// Decrypts a Base64-encoded AES-256-CBC ciphertext with prepended IV.
        /// </summary>
        private static string Decrypt(string encryptedBase64)
        {
            byte[] key = GetDerivedKey();
            byte[] encryptedBytes = Convert.FromBase64String(encryptedBase64);

            if (encryptedBytes.Length < IV_SIZE)
                throw new CryptographicException("Encrypted data too short");

            // Extract IV and ciphertext
            byte[] iv = new byte[IV_SIZE];
            Array.Copy(encryptedBytes, 0, iv, 0, IV_SIZE);

            byte[] ciphertext = new byte[encryptedBytes.Length - IV_SIZE];
            Array.Copy(encryptedBytes, IV_SIZE, ciphertext, 0, ciphertext.Length);

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var decryptor = aes.CreateDecryptor())
                {
                    byte[] plaintextBytes = decryptor.TransformFinalBlock(ciphertext, 0, ciphertext.Length);
                    return Encoding.UTF8.GetString(plaintextBytes);
                }
            }
        }

        #endregion
    }
}
