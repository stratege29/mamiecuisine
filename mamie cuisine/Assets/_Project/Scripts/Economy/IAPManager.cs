#if UNITY_PURCHASING
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Static IAP (In-App Purchase) manager for Mamie Cuisine.
    /// Wraps Unity IAP with a static API matching CaurisManager/InventoryManager patterns.
    /// Uses a nested StoreListener class to implement IDetailedStoreListener (required by Unity IAP).
    /// Grants rewards locally on purchase, then confirms after server receipt validation.
    /// </summary>
    public static class IAPManager
    {
        #region Product IDs

        public const string CAURIS_500 = "com.mamiecuisine.cauris_500";
        public const string CAURIS_2000 = "com.mamiecuisine.cauris_2000";
        public const string CAURIS_5000 = "com.mamiecuisine.cauris_5000";
        public const string POWER_PACK = "com.mamiecuisine.power_pack";
        public const string VIP_MONTHLY = "com.mamiecuisine.vip_monthly";

        #endregion

        #region Product Info

        public struct ProductInfo
        {
            public string Id;
            public int CaurisAmount;
            public bool IsSubscription;
            public string DisplayName;
        }

        /// <summary>
        /// Static catalog of all purchasable products.
        /// CaurisAmount is 0 for non-cauris packs (power pack, VIP).
        /// </summary>
        public static readonly ProductInfo[] Catalog = new ProductInfo[]
        {
            new ProductInfo { Id = CAURIS_500,  CaurisAmount = 500,  IsSubscription = false, DisplayName = "500 Cauris" },
            new ProductInfo { Id = CAURIS_2000, CaurisAmount = 2000, IsSubscription = false, DisplayName = "2000 Cauris" },
            new ProductInfo { Id = CAURIS_5000, CaurisAmount = 5000, IsSubscription = false, DisplayName = "5000 Cauris" },
            new ProductInfo { Id = POWER_PACK,  CaurisAmount = 200,  IsSubscription = false, DisplayName = "Pack Power-Ups" },
            new ProductInfo { Id = VIP_MONTHLY, CaurisAmount = 0,    IsSubscription = true,  DisplayName = "VIP Mensuel" },
        };

        #endregion

        #region State

        private static IStoreController _storeController;
        private static IExtensionProvider _extensionProvider;

        /// <summary>
        /// True when Unity IAP has been successfully initialized and the store is ready.
        /// </summary>
        public static bool IsInitialized => _storeController != null && _extensionProvider != null;

        #endregion

        #region Public API

        /// <summary>
        /// Initializes Unity IAP with the product catalog.
        /// Builds the configuration, adds all products, and starts the async initialization.
        /// Safe to call multiple times; no-ops if already initialized.
        /// </summary>
        public static void Initialize()
        {
            if (IsInitialized)
            {
                Debug.Log("[IAPManager] Already initialized.");
                return;
            }

            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

            // Add consumable cauris packs and power pack
            builder.AddProduct(CAURIS_500, ProductType.Consumable);
            builder.AddProduct(CAURIS_2000, ProductType.Consumable);
            builder.AddProduct(CAURIS_5000, ProductType.Consumable);
            builder.AddProduct(POWER_PACK, ProductType.Consumable);

            // Add VIP subscription
            builder.AddProduct(VIP_MONTHLY, ProductType.Subscription);

            Debug.Log("[IAPManager] Initializing Unity IAP with 5 products...");
            UnityPurchasing.Initialize(new StoreListener(), builder);
        }

        /// <summary>
        /// Initiates a purchase flow for the given product ID.
        /// The result is delivered asynchronously via StoreListener callbacks.
        /// </summary>
        /// <param name="productId">One of the product ID constants (e.g., CAURIS_500).</param>
        public static void PurchaseProduct(string productId)
        {
            if (!IsInitialized)
            {
                Debug.LogWarning("[IAPManager] Cannot purchase: IAP not initialized.");
                GameEvents.Publish(new GameEvents.IAPPurchaseFailedEvent
                {
                    ProductId = productId,
                    ErrorMessage = "IAP not initialized"
                });
                return;
            }

            Product product = _storeController.products.WithID(productId);
            if (product == null || !product.availableToPurchase)
            {
                Debug.LogWarning($"[IAPManager] Product not available: {productId}");
                GameEvents.Publish(new GameEvents.IAPPurchaseFailedEvent
                {
                    ProductId = productId,
                    ErrorMessage = "Product not available"
                });
                return;
            }

            Debug.Log($"[IAPManager] Initiating purchase: {productId}");
            _storeController.InitiatePurchase(productId);
        }

        /// <summary>
        /// Returns the localized price string for a product (e.g., "500 FCFA", "$0.99").
        /// Returns empty string if IAP is not initialized or product not found.
        /// </summary>
        /// <param name="productId">Product ID to query.</param>
        /// <returns>Localized price string or "".</returns>
        public static string GetLocalizedPrice(string productId)
        {
            if (!IsInitialized)
                return "";

            Product product = _storeController.products.WithID(productId);
            if (product == null || !product.availableToPurchase)
                return "";

            return product.metadata.localizedPriceString;
        }

        /// <summary>
        /// Returns the ProductInfo for a given product ID, or null if not found in the catalog.
        /// </summary>
        /// <param name="productId">Product ID to look up.</param>
        /// <returns>ProductInfo if found, null otherwise.</returns>
        public static ProductInfo? GetProductInfo(string productId)
        {
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].Id == productId)
                    return Catalog[i];
            }
            return null;
        }

        /// <summary>
        /// Confirms a pending purchase after server receipt validation.
        /// Called by CloudSaveManager when the backend has validated the receipt.
        /// Until this is called, the purchase remains in Pending state.
        /// </summary>
        /// <param name="productId">Product ID to confirm.</param>
        public static void ConfirmPendingPurchase(string productId)
        {
            if (!IsInitialized)
            {
                Debug.LogWarning("[IAPManager] Cannot confirm purchase: IAP not initialized.");
                return;
            }

            Product product = _storeController.products.WithID(productId);
            if (product == null)
            {
                Debug.LogWarning($"[IAPManager] Cannot confirm purchase: product not found: {productId}");
                return;
            }

            _storeController.ConfirmPendingPurchase(product);
            Debug.Log($"[IAPManager] Confirmed pending purchase: {productId}");
        }

        #endregion

        #region Store Listener (nested class)

        /// <summary>
        /// Internal listener that implements IDetailedStoreListener for Unity IAP callbacks.
        /// Processes purchases by granting rewards and publishing events via GameEvents bridge.
        /// </summary>
        private class StoreListener : IDetailedStoreListener
        {
            public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
            {
                _storeController = controller;
                _extensionProvider = extensions;
                Debug.Log("[IAPManager] Unity IAP initialized successfully.");
            }

            public void OnInitializeFailed(InitializationFailureReason error)
            {
                Debug.LogError($"[IAPManager] Initialization failed: {error}");
            }

            public void OnInitializeFailed(InitializationFailureReason error, string message)
            {
                Debug.LogError($"[IAPManager] Initialization failed: {error} - {message}");
            }

            public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
            {
                string productId = args.purchasedProduct.definition.id;
                ProductInfo? productInfo = GetProductInfo(productId);

                if (!productInfo.HasValue)
                {
                    Debug.LogWarning($"[IAPManager] Unknown product purchased: {productId}");
                    return PurchaseProcessingResult.Complete;
                }

                ProductInfo product = productInfo.Value;
                Debug.Log($"[IAPManager] Processing purchase: {productId} ({product.DisplayName})");

                // Grant rewards based on product type
                if (productId == CAURIS_500 || productId == CAURIS_2000 || productId == CAURIS_5000)
                {
                    // Cauris packs
                    CaurisManager.Earn(product.CaurisAmount, "IAP:" + productId);
                }
                else if (productId == POWER_PACK)
                {
                    // Power pack: 3x EventailDeMamie, 3x OeilDeMamie, 2x LoucheDeMamie, 200 cauris
                    InventoryManager.GrantPowerUp(PowerUpType.EventailDeMamie, 3);
                    InventoryManager.GrantPowerUp(PowerUpType.OeilDeMamie, 3);
                    InventoryManager.GrantPowerUp(PowerUpType.LoucheDeMamie, 2);
                    CaurisManager.Earn(200, "IAP:power_pack");
                }
                else if (productId == VIP_MONTHLY)
                {
                    // VIP monthly subscription
                    VIPManager.ActivateVip(30);
                }

                // Publish purchase completed event
                GameEvents.Publish(new GameEvents.IAPPurchaseCompletedEvent
                {
                    ProductId = productId,
                    CaurisGranted = product.CaurisAmount,
                    IsSubscription = product.IsSubscription
                });

                // Send receipt to server for validation via GameEvents bridge
                string receipt = args.purchasedProduct.receipt ?? "";
                string payload = $"{{\"product_id\":\"{productId}\",\"receipt\":\"{EscapeJson(receipt)}\"}}";
                GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
                {
                    ActionType = 5, // SyncActionType.IAPReceipt
                    Payload = payload
                });

                // Return Pending: the purchase is confirmed only after server validation
                // via ConfirmPendingPurchase()
                return PurchaseProcessingResult.Pending;
            }

            public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
            {
                string productId = product.definition.id;
                string errorMessage = failureDescription.message;

                Debug.LogError($"[IAPManager] Purchase failed: {productId} - {failureDescription.reason}: {errorMessage}");

                GameEvents.Publish(new GameEvents.IAPPurchaseFailedEvent
                {
                    ProductId = productId,
                    ErrorMessage = errorMessage
                });
            }

            public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
            {
                string productId = product.definition.id;

                Debug.LogError($"[IAPManager] Purchase failed: {productId} - {failureReason}");

                GameEvents.Publish(new GameEvents.IAPPurchaseFailedEvent
                {
                    ProductId = productId,
                    ErrorMessage = failureReason.ToString()
                });
            }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Escapes special characters in a string for JSON embedding.
        /// </summary>
        private static string EscapeJson(string input)
        {
            if (string.IsNullOrEmpty(input))
                return "";
            return input.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
        }

        #endregion
    }
}
#endif
